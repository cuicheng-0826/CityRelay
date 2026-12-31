import axios, {
  AxiosError,
  type AxiosInstance,
  type AxiosRequestConfig,
  type AxiosResponse,
  type InternalAxiosRequestConfig
} from 'axios'
import { ElMessage } from 'element-plus'
import {
  clearStoredUser,
  clearTokens,
  getAccessToken,
  getRefreshToken,
  setTokens
} from '@/utils/token'
import type { AuthTokenResponse } from '@/types/models'

/**
 * 统一接口错误对象：页面捕获后只需关注业务处理，提示已由拦截器统一给出。
 */
export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

interface RetriableConfig extends InternalAxiosRequestConfig {
  _retry?: boolean
  skipAuthRefresh?: boolean
  /** 为 true 时拦截器不弹出错误提示，由调用方自行处理（如「未建档」这类正常业务态）。 */
  silent?: boolean
}

const client: AxiosInstance = axios.create({
  baseURL: '',
  timeout: 30000
})

// 刷新令牌单飞：并发 401 只发起一次刷新，其余请求等待同一结果后重放。
let refreshPromise: Promise<string> | null = null

function isAuthEndpoint(url: string | undefined): boolean {
  if (!url) {
    return false
  }
  return (
    url.includes('/api/auth/login') ||
    url.includes('/api/auth/admin/login') ||
    url.includes('/api/auth/register') ||
    url.includes('/api/auth/refresh')
  )
}

async function refreshAccessToken(): Promise<string> {
  const currentRefreshToken = getRefreshToken()
  if (!currentRefreshToken) {
    throw new Error('缺少刷新令牌。')
  }

  // 使用裸 axios，避免进入本实例的拦截器造成递归。
  const response = await axios.post<AuthTokenResponse>('/api/auth/refresh', {
    refreshToken: currentRefreshToken
  })
  const data = response.data
  setTokens(data.accessToken, data.refreshToken)
  return data.accessToken
}

function redirectToLogin(): void {
  clearTokens()
  clearStoredUser()
  const pathname = window.location.pathname
  const current = pathname + window.location.search

  // 后台页面登录失效回到后台独立登录页，不跳转普通登录页。
  if (pathname.startsWith('/admin')) {
    if (!pathname.startsWith('/admin/login')) {
      const redirect = encodeURIComponent(current)
      window.location.href = `/admin/login?redirect=${redirect}`
    }
    return
  }

  if (!pathname.startsWith('/login')) {
    const redirect = encodeURIComponent(current)
    window.location.href = `/login?redirect=${redirect}`
  }
}

async function extractErrorMessage(error: AxiosError): Promise<string> {
  const status = error.response?.status
  const data = error.response?.data as unknown

  if (data instanceof Blob) {
    try {
      const text = await data.text()
      const parsed = JSON.parse(text) as { message?: string }
      if (parsed?.message) {
        return parsed.message
      }
    } catch {
      // 无法解析时回退到通用文案。
    }
  } else if (data && typeof data === 'object') {
    const payload = data as { message?: string; title?: string }
    if (payload.message) {
      return payload.message
    }
    if (payload.title) {
      return payload.title
    }
  }

  if (status === 401) {
    return '登录状态无效或已过期，请重新登录。'
  }
  if (status === 403) {
    return '无权执行该操作。'
  }
  if (status === 404) {
    return '请求的资源不存在。'
  }
  if (status === 409) {
    return '数据已被其他操作修改，请刷新后重试。'
  }
  if (status === 400) {
    return '请求参数有误，请检查后重试。'
  }
  if (error.code === 'ECONNABORTED') {
    return '请求超时，请稍后重试。'
  }
  if (!error.response) {
    return '无法连接服务端，请检查网络或后端服务是否已启动。'
  }
  return '请求失败，请稍后重试。'
}

client.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

client.interceptors.response.use(
  (response: AxiosResponse) => response,
  async (error: AxiosError) => {
    const config = error.config as RetriableConfig | undefined
    const status = error.response?.status

    // 401：尝试用刷新令牌续期并重放原请求。
    if (
      status === 401 &&
      config &&
      !config._retry &&
      !config.skipAuthRefresh &&
      !isAuthEndpoint(config.url)
    ) {
      config._retry = true

      try {
        if (!refreshPromise) {
          refreshPromise = refreshAccessToken().finally(() => {
            refreshPromise = null
          })
        }
        const newToken = await refreshPromise
        config.headers.Authorization = `Bearer ${newToken}`
        return client(config)
      } catch {
        redirectToLogin()
        ElMessage.error('登录已过期，请重新登录。')
        return Promise.reject(new ApiError('登录已过期，请重新登录。', 401))
      }
    }

    const message = await extractErrorMessage(error)
    // 登录接口的 401 由登录页自行提示；silent 请求由调用方自行处理；其余错误统一提示。
    if (!config?.silent && !isAuthEndpoint(config?.url)) {
      ElMessage.error(message)
    }
    return Promise.reject(new ApiError(message, status ?? 0))
  }
)

export interface RequestConfig extends AxiosRequestConfig {
  silent?: boolean
}

export async function get<T>(
  url: string,
  params?: Record<string, unknown>,
  config?: RequestConfig
): Promise<T> {
  const response = await client.get<T>(url, { ...config, params })
  return response.data
}

export async function post<T>(url: string, data?: unknown, config?: AxiosRequestConfig): Promise<T> {
  const response = await client.post<T>(url, data, config)
  return response.data
}

export async function put<T>(url: string, data?: unknown, params?: Record<string, unknown>): Promise<T> {
  const response = await client.put<T>(url, data, { params })
  return response.data
}

export async function del<T>(url: string, data?: unknown): Promise<T> {
  const response = await client.delete<T>(url, { data })
  return response.data
}

/**
 * 下载文件内容（需携带 Bearer 令牌，不能直接使用 window.open）。
 */
export async function downloadBlob(url: string): Promise<{ blob: Blob; fileName: string | null }> {
  const response = await client.get<Blob>(url, { responseType: 'blob' })
  const disposition = response.headers['content-disposition'] as string | undefined
  let fileName: string | null = null
  if (disposition) {
    const utf8Match = /filename\*=UTF-8''([^;]+)/i.exec(disposition)
    if (utf8Match) {
      fileName = decodeURIComponent(utf8Match[1])
    } else {
      const plainMatch = /filename="?([^";]+)"?/i.exec(disposition)
      if (plainMatch) {
        fileName = plainMatch[1]
      }
    }
  }
  return { blob: response.data, fileName }
}

export default client
