// 双版个人中心（共用 Tab 页）：按当前身份渲染货主版 / 司机版统计与分组，
// 提供身份切换抽屉入口、账户设置与文件管理入口、退出登录。
// 身份态为纯前端展示态，真实授权由后端判定。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')
const { BASE_URL } = require('../../config')

function safe(promise) {
  return promise.catch(() => null)
}

Page({
  data: {
    isLoggedIn: false,
    user: null,
    nickname: '',
    avatarPath: '',
    currentRole: 'shipper',
    hasDriver: false,
    identityLabel: '已绑定登录身份',
    driverChecked: false,
    switchBanner: '',
    stats: [],
    statsNote: '',
    menuGroups: []
  },

  onShow() {
    const loggedIn = token.isLoggedIn()
    const user = token.getUser()
    this.setData({
      isLoggedIn: loggedIn,
      user: user,
      nickname: user ? user.nickname : '',
      avatarPath: '',
      currentRole: role.getRole(),
      switchBanner: ''
    })

    if (!loggedIn) {
      this.setData({ menuGroups: [], stats: [], statsNote: '', driverChecked: false, hasDriver: false })
      role.resetRole()
      this.refreshTabbar()
      return
    }

    this.loadAvatar()
    this.loadData()
  },

  loadAvatar() {
    const avatarFileId = (this.data.user && this.data.user.avatarFileId) || null
    if (!avatarFileId) return
    const accessToken = token.getAccessToken()
    wx.downloadFile({
      url: BASE_URL + '/api/files/' + avatarFileId + '/content',
      header: accessToken ? { Authorization: 'Bearer ' + accessToken } : {},
      success: (res) => {
        if (res.statusCode === 200 && res.tempFilePath) {
          this.setData({ avatarPath: res.tempFilePath })
        }
      },
      fail() {}
    })
  },

  refreshTabbar() {
    const tabbar = this.selectComponent('#tabbar')
    if (tabbar) tabbar.refresh()
  },

  loadData() {
    // 司机档案存在与否决定司机入口可见性与身份态（真实授权由后端判定）。
    Promise.all([
      safe(api.getCurrentDriverApi()),
      safe(api.getUserIdentitiesApi()),
      safe(api.getMyFreightsApi(1)),
      safe(api.getMyDealsApi(1))
    ]).then((results) => {
      if (!token.isLoggedIn()) {
        this.setData({ isLoggedIn: false, driverChecked: false })
        return null
      }
      const driver = results[0]
      const identities = results[1] || []
      const freightPage = results[2]
      const dealPage = results[3]
      const hasDriver = Boolean(driver)

      getApp().setCurrentDriver(driver || null)
      const effectiveRole = role.confirmDriverAvailable(hasDriver)

      const verified = identities.some((i) => i.isVerified === true)
      const identityLabel = hasDriver
        ? '司机资质已建立'
        : verified ? '已绑定登录身份' : '个人用户'

      this.setData({
        driverChecked: true,
        hasDriver: hasDriver,
        currentRole: effectiveRole,
        identityLabel: identityLabel
      })
      this.buildMenus(hasDriver, effectiveRole)
      this.refreshTabbar()

      // 我的报价仅司机身份需要；货主端不请求 /api/quotations/mine。
      if (!hasDriver) {
        this.loadStats(effectiveRole, freightPage, dealPage, null)
        return null
      }
      return safe(api.getMyQuotationsApi(1, { silent: true }))
        .then((quotationPage) => {
          this.loadStats(effectiveRole, freightPage, dealPage, quotationPage)
        })
    })
  },

  loadStats(currentRole, freightPage, dealPage, quotationPage) {
    const freights = (freightPage && freightPage.items) || []
    const deals = (dealPage && dealPage.items) || []
    const quotations = (quotationPage && quotationPage.items) || []

    if (currentRole === 'driver') {
      const myDeals = deals.filter((d) => d.AsShipper === false || d.asShipper === false)
      const currentQuotes = quotations.filter((q) => q.quotationStatus === 1 || q.quotationStatus === 2).length
      const negotiating = quotations.filter((q) => q.quotationStatus === 2).length
      this.setData({
        stats: [
          { value: currentQuotes, label: '当前报价', icon: 'ic-tag' },
          { value: negotiating, label: '议价中', icon: 'ic-chat' },
          { value: myDeals.length, label: '撮合成功', icon: 'ic-handshake-stat', dot: true }
        ],
        statsNote: '统计基于已加载的最近报价与成交记录'
      })
      return
    }

    const draftCount = freights.filter((f) => f.freightStatus === 1).length
    const recruitingCount = freights.filter((f) => f.freightStatus === 3).length
    const shipperDeals = deals.filter((d) => d.AsShipper === true || d.asShipper === true).length
    const active = freights.filter((f) => f.freightStatus === 3 || f.freightStatus === 4)

    this.setData({
      stats: [
        { value: draftCount, label: '草稿货源', icon: 'ic-freight' },
        { value: recruitingCount, label: '招募中', icon: 'ic-tag' },
        { value: '—', label: '收到报价', icon: 'ic-chat' },
        { value: shipperDeals, label: '已成交', icon: 'ic-handshake-stat', dot: true }
      ],
      statsNote: '统计基于已加载的最近货源与成交记录'
    })

    // 收到报价按活跃货源逐货源聚合（与货主工作台同口径）。
    if (active.length === 0) {
      this.setData({
        stats: this.data.stats.map((s) => s.label === '收到报价' ? Object.assign({}, s, { value: 0 }) : s)
      })
      return
    }
    Promise.all(active.map((f) => safe(api.getQuotationsByFreightApi(f.id))))
      .then((lists) => {
        const count = lists.reduce((sum, list) => sum + ((list || []).length), 0)
        this.setData({
          stats: this.data.stats.map((s) => s.label === '收到报价' ? Object.assign({}, s, { value: count }) : s)
        })
      })
  },

  buildMenus(hasDriver, currentRole) {
    const commonGroup = [
      { key: 'account-settings', text: '账号与安全', icon: 'ic-shield', path: '/pages/account/settings' },
      { key: 'file-list', text: '文件管理', icon: 'ic-folder', path: '/pages/file/list' }
    ]

    const groups = currentRole === 'driver'
      ? [
          {
            key: 'driver',
            title: '司机接单管理',
            items: hasDriver
              ? [
                  { key: 'driver-home', text: '司机工作台', icon: 'ic-workbench', path: '/pages/driver/home' },
                  { key: 'driver-profile', text: '司机档案与审核', icon: 'ic-driver-file', path: '/pages/driver/profile' },
                  { key: 'driver-certs', text: '司机证件管理', icon: 'ic-driver-cert', path: '/pages/driver/certificates' },
                  { key: 'vehicles', text: '车辆绑定与授权', icon: 'ic-vehicle', path: '/pages/vehicle/list' },
                  { key: 'quote-history', text: '我的报价历史', icon: 'ic-quote', path: 'tab:/pages/quote/mine' },
                  { key: 'driver-deals', text: '成交记录', icon: 'ic-deal', path: 'tab:/pages/deal/mine' }
                ]
              : [
                  { key: 'driver-apply', text: '申请成为司机', icon: 'ic-driver-file', path: '/pages/driver/apply' }
                ]
          },
          {
            key: 'common',
            title: '平台服务与设置',
            items: commonGroup.concat([
              { key: 'switch-role', text: '切换身份', icon: 'ic-switch', action: 'switch-role' },
              { key: 'deactivate-driver', text: '注销司机档案', icon: 'ic-lock', action: 'deactivate-driver' },
              { key: 'deactivate-account', text: '注销账户', icon: 'ic-lock', action: 'deactivate-account', danger: true }
            ])
          }
        ]
      : [
          {
            key: 'shipper',
            title: '货主核心管理',
            items: [
              { key: 'my-freights', text: '我的货源管理', icon: 'ic-freight', path: 'tab:/pages/freight/mine' },
              { key: 'received-quotes', text: '收到的司机报价', icon: 'ic-quote', path: 'tab:/pages/shipper/home' },
              { key: 'shipper-deals', text: '我的成交单据', icon: 'ic-deal', path: 'tab:/pages/deal/mine' },
              { key: 'freight-attachments', text: '我的货源附件', icon: 'ic-folder', path: 'tab:/pages/freight/mine', note: '货源详情内维护' }
            ]
          },
          {
            key: 'common',
            title: '通用与安全',
            items: [
              { key: 'driver-apply', text: '申请成为司机', icon: 'ic-driver-cert', path: '/pages/driver/apply' },
              { key: 'switch-role', text: '切换身份', icon: 'ic-switch', action: 'switch-role' },
              { key: 'account-settings', text: '账号与安全', icon: 'ic-shield', path: '/pages/account/settings' },
              { key: 'file-list', text: '文件管理', icon: 'ic-folder', path: '/pages/file/list' },
              { key: 'deactivate-account', text: '注销账户', icon: 'ic-lock', action: 'deactivate-account', danger: true }
            ]
          }
        ]

    this.setData({ menuGroups: groups })
  },

  openRoleSwitcher() {
    this.selectComponent('#roleSwitcher').open()
  },

  onRoleChange(e) {
    const label = e.detail.label || '对应'
    this.setData({ switchBanner: '已成功切换为' + label + '身份' })
    this.loadData()
  },

  handleMenuTap(e) {
    const d = e.currentTarget.dataset
    if (d.action === 'switch-role') {
      this.openRoleSwitcher()
      return
    }
    if (d.action === 'deactivate-driver') {
      this.confirmDeactivateDriver()
      return
    }
    if (d.action === 'deactivate-account') {
      wx.navigateTo({ url: '/pages/account/settings?action=deactivate' })
      return
    }
    const path = d.path
    if (!path) {
      wx.showToast({ title: d.note || '该功能暂未开放', icon: 'none' })
      return
    }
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

  confirmDeactivateDriver() {
    const d = getApp().globalData.currentDriver
    if (!d) {
      wx.showToast({ title: '尚未建立司机档案', icon: 'none' })
      return
    }
    wx.showModal({
      title: '注销司机档案',
      content: '注销后不可恢复，且无法以司机身份报价；个人用户账户不受影响。确定继续吗？',
      confirmColor: '#e34d59',
      success: (res) => {
        if (!res.confirm) return
        api.deactivateDriverApi(d.id, d.rowVersion)
          .then(() => {
            getApp().setCurrentDriver(null)
            role.setDriverAvailable(false)
            role.setRole('shipper')
            wx.showToast({ title: '司机档案已注销', icon: 'success' })
            this.loadData()
          })
          .catch(() => {})
      }
    })
  },

  goSettings() {
    wx.navigateTo({ url: '/pages/account/settings' })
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
            wx.redirectTo({ url: '/pages/home/home' })
          })
      }
    })
  }
})
