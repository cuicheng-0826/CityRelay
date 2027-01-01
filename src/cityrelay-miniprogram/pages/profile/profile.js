// 个人中心（TabBar 页）：资料展示、身份入口分流、退出登录。
const api = require('../../utils/api')
const token = require('../../utils/token')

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
      return
    }

    // 司机档案存在与否决定司机入口可见性（仅控制入口显隐，真实授权由后端判定）。
    api.getCurrentDriverApi()
      .then((driver) => {
        getApp().setCurrentDriver(driver)
        this.setData({ driverChecked: true, hasDriver: true })
        this.buildMenus(true)
      })
      .catch(() => {
        getApp().setCurrentDriver(null)
        this.setData({ driverChecked: true, hasDriver: false })
        this.buildMenus(false)
      })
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
            { key: 'publish', text: '发布货源', path: 'tab:/pages/publish/publish' },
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
            { key: 'my-deals', text: '我的订单', path: '/pages/deal/mine' }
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

    // tab: 前缀表示 TabBar 页面，需要 switchTab。
    if (path.indexOf('tab:') === 0) {
      wx.switchTab({ url: path.slice(4) })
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
            wx.showToast({ title: '已退出登录', icon: 'success' })
            this.onShow()
          })
      }
    })
  }
})
