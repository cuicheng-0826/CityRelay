// 认证令牌与用户摘要的本地存储封装。
// 统一由本模块读写，避免各页面直接操作 storage。

const ACCESS_TOKEN_KEY = 'cityrelay.accessToken'
const REFRESH_TOKEN_KEY = 'cityrelay.refreshToken'
const USER_KEY = 'cityrelay.user'

function getUser() {
  try {
    return wx.getStorageSync(USER_KEY) || null
  } catch (e) {
    return null
  }
}

function setUser(user) {
  try {
    wx.setStorageSync(USER_KEY, user)
  } catch (e) {
    // 存储失败不影响主流程。
  }
}

function clearUser() {
  try {
    wx.removeStorageSync(USER_KEY)
  } catch (e) {
    // 忽略。
  }
}

function getAccessToken() {
  try {
    return wx.getStorageSync(ACCESS_TOKEN_KEY) || null
  } catch (e) {
    return null
  }
}

function getRefreshToken() {
  try {
    return wx.getStorageSync(REFRESH_TOKEN_KEY) || null
  } catch (e) {
    return null
  }
}

function setTokens(accessToken, refreshToken) {
  try {
    wx.setStorageSync(ACCESS_TOKEN_KEY, accessToken)
    wx.setStorageSync(REFRESH_TOKEN_KEY, refreshToken)
  } catch (e) {
    // 存储失败不影响主流程。
  }
}

function clearTokens() {
  try {
    wx.removeStorageSync(ACCESS_TOKEN_KEY)
    wx.removeStorageSync(REFRESH_TOKEN_KEY)
  } catch (e) {
    // 忽略。
  }
}

// 登录态是否有效（本地判断，真实校验以后端为准）。
function isLoggedIn() {
  return !!getAccessToken()
}

function applyTokenResponse(response) {
  setTokens(response.accessToken, response.refreshToken)
  setUser({
    userId: response.userId,
    userNo: response.userNo,
    nickname: response.nickname
  })
}

function clearLoginState() {
  clearTokens()
  clearUser()
}

module.exports = {
  getUser,
  setUser,
  clearUser,
  getAccessToken,
  getRefreshToken,
  setTokens,
  clearTokens,
  isLoggedIn,
  applyTokenResponse,
  clearLoginState
}
