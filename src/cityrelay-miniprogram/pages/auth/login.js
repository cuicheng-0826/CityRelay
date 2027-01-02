const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')

Page({
  data: {
    mode: 'login', // login：手机号密码登录；register：手机号密码注册
    // 手机号密码表单默认折叠，点击「手机号密码登录」后展开。
    formVisible: false,
    phone: '',
    nickname: '',
    password: '',
    // 使用身份偏好：个人货主 / 个人司机（登录后可自由切换）。
    preferredRole: 'shipper',
    // 服务协议勾选：未勾选不可登录或注册。
    agreed: false,
    submitting: false,
    wechatLoading: false
  },

  onLoad(query) {
    // 记录来源页，登录成功后返回；无来源页时进入对应端首页。
    this.redirectTo = query && query.redirect ? decodeURIComponent(query.redirect) : ''

    // 双身份引导卡预置偏好（home 页传入 preferred 参数）。
    const preferred = query && (query.preferred === 'driver' || query.preferred === 'shipper')
      ? query.preferred
      : role.getPreferredRole()
    role.setPreferredRole(preferred)
    this.setData({ preferredRole: preferred })
  },

  toggleForm() {
    this.setData({ formVisible: !this.data.formVisible })
  },

  switchMode() {
    this.setData({
      mode: this.data.mode === 'login' ? 'register' : 'login'
    })
  },

  onPhoneInput(e) {
    this.setData({ phone: e.detail.value })
  },

  onNicknameInput(e) {
    this.setData({ nickname: e.detail.value })
  },

  onPasswordInput(e) {
    this.setData({ password: e.detail.value })
  },

  selectRole(e) {
    const value = e.currentTarget.dataset.role
    if (value !== 'shipper' && value !== 'driver') {
      return
    }
    role.setPreferredRole(value)
    this.setData({ preferredRole: value })
  },

  toggleAgree() {
    this.setData({ agreed: !this.data.agreed })
  },

  // 协议前置校验：未勾选时不发起登录或注册请求。
  ensureAgreed() {
    if (this.data.agreed) {
      return true
    }
    wx.showToast({ title: '请先阅读并勾选服务协议', icon: 'none' })
    return false
  },

  // 登录成功后的跳转：优先返回来源页，否则进入对应端首页。
  afterLogin() {
    const app = getApp()
    app.globalData.isLoggedIn = true
    app.resetDriverCache()

    const activeRole = role.applyAfterLogin()
    // 司机登录后默认进入货源大厅；货主进入发货工作台。
    const homePath = activeRole === 'driver' ? '/pages/index/index' : '/pages/shipper/home'

    if (this.redirectTo) {
      wx.redirectTo({ url: this.redirectTo })
    } else {
      wx.redirectTo({ url: homePath })
    }
  },

  // 微信一键登录：wx.login 取 code，后端换取 openid 并自动注册或登录。
  handleWechatLogin() {
    if (this.data.wechatLoading) {
      return
    }
    if (!this.ensureAgreed()) {
      return
    }
    this.setData({ wechatLoading: true })

    wx.login({
      success: (res) => {
        if (!res.code) {
          this.setData({ wechatLoading: false })
          wx.showToast({ title: '微信登录失败，请重试', icon: 'none' })
          return
        }

        api.wechatLoginApi(res.code)
          .then((response) => {
            token.applyTokenResponse(response)
            this.afterLogin()
          })
          .catch(() => {
            // 错误提示由请求层统一处理（如后端未配置微信凭据）。
          })
          .then(() => {
            this.setData({ wechatLoading: false })
          })
      },
      fail: () => {
        this.setData({ wechatLoading: false })
        wx.showToast({ title: '微信登录失败，请重试', icon: 'none' })
      }
    })
  },

  validateForm(needNickname) {
    const phone = this.data.phone.trim()
    const password = this.data.password

    if (!/^1\d{10}$/.test(phone)) {
      wx.showToast({ title: '请输入正确的手机号', icon: 'none' })
      return null
    }

    if (needNickname && !this.data.nickname.trim()) {
      wx.showToast({ title: '请输入昵称', icon: 'none' })
      return null
    }

    if (password.length < 6 || password.length > 64) {
      wx.showToast({ title: '密码长度需为 6 至 64 位', icon: 'none' })
      return null
    }

    return { phone, password }
  },

  handlePhoneLogin() {
    if (this.data.submitting) {
      return
    }
    if (!this.ensureAgreed()) {
      return
    }
    const form = this.validateForm(false)
    if (!form) {
      return
    }

    this.setData({ submitting: true })
    api.loginApi({
      identityValue: form.phone,
      password: form.password
    })
      .then((response) => {
        token.applyTokenResponse(response)
        this.afterLogin()
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  handlePhoneRegister() {
    if (this.data.submitting) {
      return
    }
    if (!this.ensureAgreed()) {
      return
    }
    const form = this.validateForm(true)
    if (!form) {
      return
    }

    this.setData({ submitting: true })
    api.registerApi({
      identityValue: form.phone,
      nickname: this.data.nickname.trim(),
      password: form.password
    })
      .then((response) => {
        token.applyTokenResponse(response)
        wx.showToast({ title: '注册成功', icon: 'success' })
        this.afterLogin()
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  handleSubmit() {
    if (this.data.mode === 'login') {
      this.handlePhoneLogin()
    } else {
      this.handlePhoneRegister()
    }
  }
})
