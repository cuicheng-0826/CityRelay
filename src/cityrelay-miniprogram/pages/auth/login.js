const api = require('../../utils/api')
const token = require('../../utils/token')

Page({
  data: {
    mode: 'login', // login：手机号密码登录；register：手机号密码注册
    phone: '',
    nickname: '',
    password: '',
    submitting: false,
    wechatLoading: false
  },

  onLoad(query) {
    // 记录来源页，登录成功后返回；无来源页时回首页。
    this.redirectTo = query && query.redirect ? decodeURIComponent(query.redirect) : ''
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

  // 登录成功后的跳转：优先返回来源页。
  afterLogin() {
    const app = getApp()
    app.globalData.isLoggedIn = true
    app.resetDriverCache()

    if (this.redirectTo) {
      wx.redirectTo({ url: this.redirectTo })
    } else {
      wx.switchTab({ url: '/pages/index/index' })
    }
  },

  // 微信一键登录：wx.login 取 code，后端换取 openid 并自动注册或登录。
  handleWechatLogin() {
    if (this.data.wechatLoading) {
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
