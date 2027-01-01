// 启动闪屏：品牌展示与本地初始化，不发起业务数据请求。
// 按登录态与身份分流：已登录进对应端首页，未登录进引导首页。
const token = require('../../utils/token')
const role = require('../../utils/role')

const SPLASH_DURATION = 1800

Page({
  data: {
    loadingText: '平台数据载入中…'
  },

  onLoad() {
    this.setData({ loadingText: '平台数据载入中…' })
    setTimeout(() => this.navigateNext(), SPLASH_DURATION)
  },

  navigateNext() {
    const loggedIn = token.isLoggedIn()
    let target = '/pages/home/home'

    if (loggedIn) {
      const currentRole = role.getRole()
      const driverAvailable = role.getDriverAvailable()
      // 司机端首页 = 货源大厅（Tab 1）；货主端首页 = 发货（Tab 1，临时由发布货源页承载）。
      if (currentRole === 'driver' && driverAvailable !== false) {
        target = '/pages/index/index'
      } else {
        target = '/pages/publish/publish'
      }
    }

    wx.redirectTo({
      url: target,
      fail() {
        // 兜底：任一目标页异常时进未登录首页。
        wx.redirectTo({ url: '/pages/home/home' })
      }
    })
  }
})
