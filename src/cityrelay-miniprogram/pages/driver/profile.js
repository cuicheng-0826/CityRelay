// 司机档案：查看、提交与编辑（审核开关提示）。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')

Page({
  data: {
    loading: true,
    isLoggedIn: false,
    hasDriver: false,
    driver: null,
    auditLabel: '',
    statusLabel: '',
    auditedText: '',
    // 编辑表单
    editing: false,
    driverName: '',
    submitting: false
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, loading: false })
      return
    }
    this.setData({ isLoggedIn: true })
    this.loadDriver()
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  loadDriver() {
    this.setData({ loading: true })
    api.getCurrentDriverApi()
      .then((driver) => {
        const app = getApp()
        app.setCurrentDriver(driver)
        this.setData({
          hasDriver: true,
          driver: driver,
          auditLabel: enums.labelOf(enums.DriverAuditStatusLabels, driver.auditStatus),
          statusLabel: driver.driverStatus === 1 ? '正常' : driver.driverStatus === 2 ? '已禁用' : '已注销',
          auditedText: driver.lastAuditedAt ? fmt.formatDateTime(driver.lastAuditedAt) : '',
          loading: false
        })
      })
      .catch((err) => {
        if (err && err.status === 404) {
          // 未建档。
          const app = getApp()
          app.setCurrentDriver(null)
          this.setData({ hasDriver: false, driver: null, loading: false })
          return
        }
        this.setData({ loading: false })
      })
  },

  startCreate() {
    this.setData({ editing: true, driverName: '' })
  },

  startEdit() {
    this.setData({ editing: true, driverName: this.data.driver.driverName })
  },

  cancelEdit() {
    this.setData({ editing: false })
  },

  onNameInput(e) {
    this.setData({ driverName: e.detail.value })
  },

  handleSubmit() {
    if (this.data.submitting) {
      return
    }
    const name = this.data.driverName.trim()
    if (!name) {
      wx.showToast({ title: '请输入司机姓名', icon: 'none' })
      return
    }
    if (name.length > 30) {
      wx.showToast({ title: '司机姓名不能超过 30 字', icon: 'none' })
      return
    }

    this.setData({ submitting: true })
    const promise = this.data.hasDriver
      ? api.updateDriverApi(this.data.driver.id, {
          driverName: name,
          rowVersion: this.data.driver.rowVersion
        })
      : api.createDriverApi({ driverName: name })

    promise
      .then(() => {
        wx.showToast({
          title: this.data.hasDriver ? '已更新' : '提交成功',
          icon: 'success'
        })
        this.setData({ editing: false })
        this.loadDriver()
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  goCertificates() {
    wx.navigateTo({ url: '/pages/driver/certificates' })
  }
})
