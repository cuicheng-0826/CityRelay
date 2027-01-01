// 个人中心（双端共用 Tab 页）：资料展示、身份入口分流、退出登录。
// 司机档案确认后写入身份态；无档案且当前为司机身份时回落货主端。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')

Page({
  data: {
    isLoggedIn: false,
    user: null,
    nickname: '',
    driverChecked: false,
    hasDriver: false,
    menuGroups: []
  },

  onShow() {
    const loggedIn = token.isLoggedIn()
    const user = token.getUser()
    this.setData({
      isLoggedIn: loggedIn,
      user: user,
      nickname: user ? user.nickname : ''
    })

    if (!loggedIn) {
      this.setData({ menuGroups: [], driverChecked: false, hasDriver: false })
      role.resetRole()
      this.refreshTabbar()
      return
    }

    // 司机档案存在与否决定司机入口可见性与身份态（真实授权由后端判定）。
    api.getCurrentDriverApi()
      .then((driver) => {
        getApp().setCurrentDriver(driver)
        this.setData({ driverChecked: true, hasDriver: true })
        role.confirmDriverAvailable(true)
        this.buildMenus(true)
        this.refreshTabbar()
      })
      .catch(() => {
        getApp().setCurrentDriver(null)
        this.setData({ driverChecked: true, hasDriver: false })
        role.confirmDriverAvailable(false)
        this.buildMenus(false)
        this.refreshTabbar()
      })
  },

  refreshTabbar() {
    const tabbar = this.selectComponent('#tabbar')
    if (tabbar) {
      tabbar.refresh()
    }
  },

  buildMenus(hasDriver) {
    const driverGroup = hasDriver
      ? [
          { key: 'driver-profile', text: '司机档案', path: '/pages/driver/profile' },
          { key: 'driver-certs', text: '我的证件', path: '/pages/driver/certificates' },
          { key: 'vehicles', text: '我的车辆', path: '/pages/vehicle/list' }
        ]
      : [
          { key: 'driver-apply', text: '成为司机（建立档案）', path: '/pages/driver/profile' }
        ]

    this.setData({
      menuGroups: [
        {
          key: 'shipper',
          items: [
            { key: 'shipper-home', text: '货主工作台', path: 'tab:/pages/shipper/home' },
            { key: 'publish', text: '发布货源', path: '/pages/publish/publish' },
            { key: 'my-freights', text: '我的货源', path: '/pages/freight/mine' }
          ]
        },
        {
          key: 'driver',
          items: driverGroup
        },
        {
          key: 'common',
          items: [
            { key: 'my-deals', text: '我的订单', path: 'tab:/pages/deal/mine' }
          ]
        }
      ]
    })
  },

  handleMenuTap(e) {
    const path = e.currentTarget.dataset.path
    if (!path) {
      wx.showToast({ title: '该功能暂未接入', icon: 'none' })
      return
    }

    // tab: 前缀表示底部导航层级的页面，需重定向保持层级。
    if (path.indexOf('tab:') === 0) {
      wx.redirectTo({ url: path.slice(4) })
      return
    }

    wx.navigateTo({
      url: path,
      fail() {
        wx.showToast({ title: '页面暂未开放', icon: 'none' })
      }
    })
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  handleLogout() {
    wx.showModal({
      title: '退出登录',
      content: '确定要退出当前账号吗？',
      success: (res) => {
        if (!res.confirm) return
        const refreshToken = token.getRefreshToken()
        api.logoutApi(refreshToken)
          .catch(() => {})
          .then(() => {
            getApp().clearLoginState()
            role.resetRole()
            wx.showToast({ title: '已退出登录', icon: 'success' })
            // 退出后回未登录首页（guest 引导态）。
            wx.redirectTo({ url: '/pages/home/home' })
          })
      }
    })
  }
})
