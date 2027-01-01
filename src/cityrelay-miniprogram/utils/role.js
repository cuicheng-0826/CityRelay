// 双端身份态管理（纯前端展示态，不产生后端角色或授权影响）。
// currentRole：shipper（个人货主端）/ driver（个人司机端）；
// guest 态不单独存储，由登录态推断（见 components/custom-tabbar）。
// 司机身份可用性：以存在未注销司机档案为准，档案确认后回落货主端。

const ROLE_KEY = 'cityrelay.currentRole'
const DRIVER_AVAILABLE_KEY = 'cityrelay.driverAvailable'
const PREFERRED_ROLE_KEY = 'cityrelay.preferredRole'

function normalizeRole(role) {
  return role === 'driver' ? 'driver' : 'shipper'
}

function getRole() {
  try {
    return normalizeRole(wx.getStorageSync(ROLE_KEY))
  } catch (e) {
    return 'shipper'
  }
}

function setRole(role) {
  try {
    wx.setStorageSync(ROLE_KEY, normalizeRole(role))
  } catch (e) {
    // 存储失败不影响主流程。
  }
}

// 司机档案可用性：null（未确认）/ true / false。
function getDriverAvailable() {
  try {
    const v = wx.getStorageSync(DRIVER_AVAILABLE_KEY)
    if (v === '' || v === null || v === undefined) {
      return null
    }
    return v === '1'
  } catch (e) {
    return null
  }
}

function setDriverAvailable(v) {
  try {
    wx.setStorageSync(DRIVER_AVAILABLE_KEY, v ? '1' : '0')
  } catch (e) {
    // 忽略。
  }
}

// 登录页身份偏好。
function getPreferredRole() {
  try {
    return normalizeRole(wx.getStorageSync(PREFERRED_ROLE_KEY))
  } catch (e) {
    return 'shipper'
  }
}

function setPreferredRole(role) {
  try {
    wx.setStorageSync(PREFERRED_ROLE_KEY, normalizeRole(role))
  } catch (e) {
    // 忽略。
  }
}

// 登录成功后初始化身份：按登录页偏好；偏好司机但已确认无档案时回落货主。
function applyAfterLogin() {
  const preferred = getPreferredRole()
  const available = getDriverAvailable()
  const role = preferred === 'driver' && available !== false ? 'driver' : 'shipper'
  setRole(role)
  return role
}

// 司机档案确认（个人中心查询后）：无档案且当前为司机身份时回落货主端。
// 返回生效身份，供页面刷新导航。
function confirmDriverAvailable(hasDriver) {
  setDriverAvailable(hasDriver)
  if (!hasDriver && getRole() === 'driver') {
    setRole('shipper')
  }
  return getRole()
}

// 退出登录后重置身份态（guest 态由登录态推断）。
function resetRole() {
  try {
    wx.setStorageSync(ROLE_KEY, 'shipper')
    wx.removeStorageSync(DRIVER_AVAILABLE_KEY)
  } catch (e) {
    // 忽略。
  }
}

module.exports = {
  getRole,
  setRole,
  getDriverAvailable,
  setDriverAvailable,
  getPreferredRole,
  setPreferredRole,
  applyAfterLogin,
  confirmDriverAvailable,
  resetRole
}
