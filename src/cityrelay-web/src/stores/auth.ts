import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import {
  getCurrentDriverApi,
  getProfileApi,
  loginApi,
  logoutApi,
  registerApi
} from '@/api'
import { ApiError } from '@/api/http'
import type {
  AuthTokenResponse,
  DriverDto,
  LoginRequest,
  RegisterRequest,
  UserProfileDto
} from '@/types/models'
import {
  clearStoredUser,
  clearTokens,
  getAccessToken,
  getRefreshToken,
  getStoredUser,
  setStoredUser,
  setTokens,
  type StoredUser
} from '@/utils/token'

/**
 * 认证与当前用户状态。
 * 登录态以本地令牌为准，页面刷新后从本地恢复。
 */
export const useAuthStore = defineStore('auth', () => {
  const user = ref<StoredUser | null>(getStoredUser())
  const hasToken = ref<boolean>(!!getAccessToken())
  const profile = ref<UserProfileDto | null>(null)
  const driver = ref<DriverDto | null>(null)
  const driverChecked = ref(false)

  const isAuthenticated = computed(() => hasToken.value)
  const isDriver = computed(() => driver.value !== null)

  function applyTokenResponse(response: AuthTokenResponse): void {
    setTokens(response.accessToken, response.refreshToken)
    const stored: StoredUser = {
      userId: response.userId,
      userNo: response.userNo,
      nickname: response.nickname
    }
    setStoredUser(stored)
    user.value = stored
    hasToken.value = true
    // 身份切换后重新加载司机档案与资料。
    driverChecked.value = false
    driver.value = null
    profile.value = null
  }

  function resetState(): void {
    clearTokens()
    clearStoredUser()
    user.value = null
    hasToken.value = false
    profile.value = null
    driver.value = null
    driverChecked.value = false
  }

  async function login(payload: LoginRequest): Promise<void> {
    const response = await loginApi(payload)
    applyTokenResponse(response)
  }

  async function register(payload: RegisterRequest): Promise<void> {
    const response = await registerApi(payload)
    applyTokenResponse(response)
  }

  async function logout(): Promise<void> {
    try {
      await logoutApi(getRefreshToken())
    } catch {
      // 退出接口失败不影响本地登出。
    } finally {
      resetState()
    }
  }

  async function loadProfile(): Promise<UserProfileDto> {
    const result = await getProfileApi()
    profile.value = result
    return result
  }

  async function loadDriver(force = false): Promise<DriverDto | null> {
    if (driverChecked.value && !force) {
      return driver.value
    }
    try {
      driver.value = await getCurrentDriverApi()
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        driver.value = null
      } else {
        throw error
      }
    } finally {
      driverChecked.value = true
    }
    return driver.value
  }

  function setDriver(value: DriverDto | null): void {
    driver.value = value
    driverChecked.value = true
  }

  function updateNickname(nickname: string): void {
    if (user.value) {
      user.value = { ...user.value, nickname }
      setStoredUser(user.value)
    }
  }

  return {
    user,
    profile,
    driver,
    driverChecked,
    isAuthenticated,
    isDriver,
    login,
    register,
    logout,
    resetState,
    loadProfile,
    loadDriver,
    setDriver,
    updateNickname
  }
})
