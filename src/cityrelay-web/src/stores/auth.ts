import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import {
  adminLoginApi,
  getCurrentDriverApi,
  getMyPermissionsApi,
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
import { PermissionCodes } from '@/types/enums'

// 后台管理入口所需的权限码集合（与后端有效权限码一致）。
const ADMIN_ACCESS_CODES: readonly string[] = Object.values(PermissionCodes)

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
  // 当前用户的有效后台权限码与角色码。仅用于控制菜单与操作入口的可见性/可用性，真实授权由后端接口判定。
  const permissions = ref<string[]>([])
  const roles = ref<string[]>([])
  const permissionsLoaded = ref(false)
  let permissionsPromise: Promise<void> | null = null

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
    // 身份切换后重新加载司机档案、资料与权限码。
    driverChecked.value = false
    driver.value = null
    profile.value = null
    permissions.value = []
    roles.value = []
    permissionsLoaded.value = false
    permissionsPromise = null
  }

  function resetState(): void {
    clearTokens()
    clearStoredUser()
    user.value = null
    hasToken.value = false
    profile.value = null
    driver.value = null
    driverChecked.value = false
    permissions.value = []
    roles.value = []
    permissionsLoaded.value = false
    permissionsPromise = null
  }

  async function login(payload: LoginRequest): Promise<void> {
    const response = await loginApi(payload)
    applyTokenResponse(response)
  }

  /**
   * 后台管理专用登录：调用后台登录接口，后端校验账号具备后台权限后签发令牌。
   */
  async function adminLogin(payload: LoginRequest): Promise<void> {
    const response = await adminLoginApi(payload)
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

  async function loadPermissions(force = false): Promise<void> {
    if (permissionsLoaded.value && !force) {
      return
    }
    if (permissionsPromise && !force) {
      return permissionsPromise
    }
    permissionsPromise = getMyPermissionsApi()
      .then((result) => {
        permissions.value = result.permissionCodes
        roles.value = result.roleCodes ?? []
        permissionsLoaded.value = true
      })
      .catch(() => {
        // 权限码仅影响入口可见性，加载失败按无后台权限处理，不阻断页面浏览。
        permissions.value = []
        roles.value = []
        permissionsLoaded.value = true
      })
      .finally(() => {
        permissionsPromise = null
      })
    return permissionsPromise
  }

  function hasPermission(code: string): boolean {
    return permissions.value.includes(code)
  }

  function hasAnyPermission(codes: readonly string[]): boolean {
    return codes.some((code) => permissions.value.includes(code))
  }

  function hasRole(code: string): boolean {
    return roles.value.includes(code)
  }

  // 是否可进入后台管理（持有任一后台权限码）。仅控制前端入口，真实授权由后端接口判定。
  const hasAdminAccess = computed(() => hasAnyPermission(ADMIN_ACCESS_CODES))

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
    permissions,
    roles,
    permissionsLoaded,
    isAuthenticated,
    isDriver,
    hasAdminAccess,
    login,
    adminLogin,
    register,
    logout,
    resetState,
    loadProfile,
    loadDriver,
    setDriver,
    loadPermissions,
    hasPermission,
    hasAnyPermission,
    hasRole,
    updateNickname
  }
})
