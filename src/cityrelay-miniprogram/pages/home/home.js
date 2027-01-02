// 默认首页（未登录引导态）：欢迎区、双身份引导卡片、热门货源脱敏推荐。
// 已登录访问时重定向到对应端首页（闪屏已分流，此处兜底直访）。
const { request } = require('../../utils/request')
const token = require('../../utils/token')
const role = require('../../utils/role')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const HOT_PAGE_SIZE = 2

Page({
  data: {
    isLoggedIn: false,
    hotItems: [],
    hotState: 'loading' // loading / ready / empty
  },

  onShow() {
    const loggedIn = token.isLoggedIn()
    if (loggedIn) {
      // 已登录用户访问首页：司机进入货源大厅，货主进入发货工作台。
      const driverAvailable = role.getDriverAvailable()
      const target = role.getRole() === 'driver' && driverAvailable !== false
        ? '/pages/index/index'
        : '/pages/shipper/home'
      wx.redirectTo({ url: target })
      return
    }

    this.setData({ isLoggedIn: false })
    this.loadHotFreights()
  },

  // 热门货源推荐：调用既有浏览接口；未登录请求 401 静默处理为占位态。
  loadHotFreights() {
    this.setData({ hotState: 'loading' })
    request({
      path: '/api/freight-browse',
      method: 'GET',
      data: { pageIndex: 1, pageSize: HOT_PAGE_SIZE },
      silent: true
    })
      .then((page) => {
        const items = (page.items || []).map((item) => ({
          id: item.id,
          originCity: regions.cityNameOf(item.originCityCode),
          destCity: regions.cityNameOf(item.destinationCityCode),
          cargoName: item.cargoName,
          weightText: item.weight ? item.weight + '吨' : '',
          amountText: fmt.formatAmount(item.expectedPrice, item.currencyCode)
        }))
        this.setData({ hotItems: items, hotState: items.length ? 'ready' : 'empty' })
      })
      .catch(() => {
        // 未登录（401）或网络异常：展示占位引导。
        this.setData({ hotItems: [], hotState: 'empty' })
      })
  },

  // 双身份引导：跳转登录页并预置身份偏好。
  goLoginAsShipper() {
    wx.navigateTo({ url: '/pages/auth/login?preferred=shipper' })
  },

  goLoginAsDriver() {
    wx.navigateTo({ url: '/pages/auth/login?preferred=driver' })
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  // 未登录点击货源：引导登录。
  goHotDetail() {
    wx.navigateTo({ url: '/pages/auth/login' })
  }
})
