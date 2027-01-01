// wx.request 统一封装：自动携带 Bearer 令牌、401 刷新重放、统一错误提示。
// 所有接口调用都经过 request，页面不直接使用 wx.request。

const { BASE_URL } = require('../config')
const token = require('./token')

let refreshingPromise = null

function rawRequest(options) {
  return new Promise((resolve, reject) => {
    wx.request({
      url: BASE_URL + options.path,
      method: options.method || 'GET',
      data: options.data,
      header: Object.assign(
        { 'Content-Type': 'application/json' },
        options.header || {}
      ),
      timeout: 15000,
      success(res) {
        resolve(res)
      },
      fail(err) {
        reject({
          status: 0,
          message: '网络请求失败，请检查网络后重试。'
        })
      }
    })
  })
}

// 刷新令牌并重放原请求；刷新失败时清除登录态并返回 401。
async function refreshAndRetry(options) {
  const refreshToken = token.getRefreshToken()
  if (!refreshToken) {
    return { status: 401, data: { message: '登录已过期，请重新登录。' } }
  }

  if (!refreshingPromise) {
    refreshingPromise = rawRequest({
      path: '/api/auth/refresh',
      method: 'POST',
      data: { refreshToken }
    })
      .then((res) => {
        refreshingPromise = null
        if (res.statusCode === 200 && res.data && res.data.accessToken) {
          token.applyTokenResponse(res.data)
          return { ok: true, response: res }
        }
        token.clearLoginState()
        return { ok: false }
      })
      .catch(() => {
        refreshingPromise = null
        token.clearLoginState()
        return { ok: false }
      })
  }

  const result = await refreshingPromise
  if (!result.ok) {
    return { status: 401, data: { message: '登录已过期，请重新登录。' } }
  }

  // 以新令牌重放原请求（只重放一次）。
  return rawRequest({
    path: options.path,
    method: options.method,
    data: options.data,
    header: buildHeader(options.auth !== false)
  })
}

function buildHeader(withAuth) {
  const header = { 'Content-Type': 'application/json' }
  if (withAuth) {
    const accessToken = token.getAccessToken()
    if (accessToken) {
      header.Authorization = 'Bearer ' + accessToken
    }
  }
  return header
}

/**
 * 发起业务请求。
 * options: { path, method, data, auth(默认 true), silent(失败不 toast) }
 * 成功（2xx）返回 data；失败抛 { status, message }。
 */
async function request(options) {
  const res = await rawRequest({
    path: options.path,
    method: options.method,
    data: options.data,
    header: buildHeader(options.auth !== false)
  })

  let finalRes = res

  // 访问令牌过期：刷新后重放一次。
  if (res.statusCode === 401 && options.auth !== false && token.getRefreshToken()) {
    finalRes = await refreshAndRetry(options)
  }

  if (finalRes.statusCode >= 200 && finalRes.statusCode < 300) {
    return finalRes.data
  }

  const message = (finalRes.data && finalRes.data.message) || '请求失败，请稍后重试。'

  if (!options.silent) {
    wx.showToast({ title: message, icon: 'none', duration: 2500 })
  }

  throw {
    status: finalRes.statusCode,
    message
  }
}

module.exports = {
  request
}
