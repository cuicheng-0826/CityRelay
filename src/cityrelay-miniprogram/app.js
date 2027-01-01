// 城际物流小程序入口。
// 登录态由 utils/token 统一管理；页面在需要时自行校验并跳转登录页。
const token = require('./utils/token')

App({
  globalData: {
    appName: '城际物流',
    // 司机档案缓存：登录后首次访问司机相关页面时加载。
    currentDriver: null,
    driverChecked: false
  },

  onLaunch() {
    // 本地有令牌即视为已登录，真实校验以接口为准。
  },

  // 供各页面获取登录用户摘要。
  getCurrentUser() {
    return token.getUser()
  },

  // 司机档案缓存。
  setCurrentDriver(driver) {
    this.globalData.currentDriver = driver
    this.globalData.driverChecked = true
  },

  resetDriverCache() {
    this.globalData.currentDriver = null
    this.globalData.driverChecked = false
  },

  clearLoginState() {
    token.clearLoginState()
    this.resetDriverCache()
  }
})
