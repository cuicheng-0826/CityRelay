// 司机证件：列表展示与提交/更新（图片上传 + 审核开关提示）。
const api = require('../../utils/api')
const upload = require('../../utils/upload')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')

Page({
  data: {
    loading: true,
    hasDriver: false,
    driverId: 0,
    toggleEnabled: null, // null 表示未加载；true 需人工审核，false 自动审核通过
    certificates: [],
    // 提交弹层
    showForm: false,
    isUpdate: false,
    editCertificate: null,
    typeIndex: 0,
    types: [
      enums.DriverCertificateTypeLabels[1],
      enums.DriverCertificateTypeLabels[2],
      enums.DriverCertificateTypeLabels[3]
    ],
    certificateNumber: '',
    issueDate: '',
    expiryDate: '',
    frontFileId: null,
    frontFileName: '',
    backFileId: null,
    backFileName: '',
    submitting: false,
    uploading: false
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ loading: false, hasDriver: false })
      return
    }
    this.setData({ loading: true })
    api.getCurrentDriverApi()
      .then((driver) => {
        const app = getApp()
        app.setCurrentDriver(driver)
        this.setData({ hasDriver: true, driverId: driver.id })
        return Promise.all([
          api.getDriverCertificatesApi(driver.id),
          api.getDriverCertificateToggleApi().catch(() => null)
        ]).then((results) => {
          const toggle = results[1]
          this.setData({
            toggleEnabled: toggle ? toggle.manualAuditEnabled : null,
            certificates: this.mapCertificates(results[0].items),
            loading: false
          })
        })
      })
      .catch((err) => {
        if (err && err.status === 404) {
          this.setData({ hasDriver: false, loading: false })
          return
        }
        this.setData({ loading: false })
      })
  },

  mapCertificates(items) {
    return items.map((c) => ({
      id: c.id,
      certificateType: c.certificateType,
      typeLabel: enums.labelOf(enums.DriverCertificateTypeLabels, c.certificateType),
      statusLabel: enums.labelOf(enums.DriverCertificateStatusLabels, c.certificateStatus),
      statusValue: c.certificateStatus,
      isCurrent: c.isCurrent,
      hasNumber: c.hasCertificateNumber,
      issueDate: c.issueDate ? fmt.formatDate(c.issueDate) : '-',
      expiryDate: c.expiryDate ? fmt.formatDate(c.expiryDate) : '-',
      auditRemark: c.auditRemark,
      frontFileId: c.frontFileId,
      backFileId: c.backFileId,
      rowVersion: c.rowVersion,
      canUpdate: c.isCurrent
    }))
  },

  goDriverProfile() {
    wx.navigateTo({ url: '/pages/driver/profile' })
  },

  // 打开提交弹层（新增）。
  openCreate() {
    this.setData({
      showForm: true,
      isUpdate: false,
      editCertificate: null,
      typeIndex: 0,
      certificateNumber: '',
      issueDate: '',
      expiryDate: '',
      frontFileId: null,
      frontFileName: '',
      backFileId: null,
      backFileName: ''
    })
  },

  // 打开更新弹层（编辑当前版本证件）。
  openUpdate(e) {
    const cert = this.data.certificates.filter((c) => c.id === e.currentTarget.dataset.id)[0]
    if (!cert) return
    const typeIndex = cert.certificateType - 1
    this.setData({
      showForm: true,
      isUpdate: true,
      editCertificate: cert,
      typeIndex: typeIndex,
      certificateNumber: '',
      issueDate: cert.issueDate === '-' ? '' : cert.issueDate,
      expiryDate: cert.expiryDate === '-' ? '' : cert.expiryDate,
      frontFileId: cert.frontFileId,
      frontFileName: cert.frontFileId ? '已上传正面（保留）' : '',
      backFileId: cert.backFileId,
      backFileName: cert.backFileId ? '已上传反面（保留）' : ''
    })
  },

  closeForm() {
    this.setData({ showForm: false })
  },

  // 弹层内容点击占位：拦截冒泡，避免遮罩关闭。
  noop() {},

  onTypeChange(e) {
    this.setData({ typeIndex: Number(e.detail.value) })
  },

  onNumberInput(e) {
    this.setData({ certificateNumber: e.detail.value })
  },

  onIssueDateChange(e) {
    this.setData({ issueDate: e.detail.value })
  },

  onExpiryDateChange(e) {
    this.setData({ expiryDate: e.detail.value })
  },

  chooseFront() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(2)
      .then((file) => {
        this.setData({ frontFileId: file.id, frontFileName: file.originalFileName })
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  chooseBack() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(2)
      .then((file) => {
        this.setData({ backFileId: file.id, backFileName: file.originalFileName })
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  validate() {
    if (!this.data.certificateNumber.trim()) {
      return '请输入证件号码'
    }
    if (!this.data.issueDate) {
      return '请选择签发日期'
    }
    if (!this.data.expiryDate) {
      return '请选择有效期至'
    }
    if (this.data.expiryDate <= this.data.issueDate) {
      return '有效期需晚于签发日期'
    }
    return null
  },

  handleSubmit() {
    if (this.data.submitting) {
      return
    }
    const error = this.validate()
    if (error) {
      wx.showToast({ title: error, icon: 'none' })
      return
    }

    this.setData({ submitting: true })
    const payload = {
      certificateNumber: this.data.certificateNumber.trim(),
      issueDate: this.data.issueDate,
      expiryDate: this.data.expiryDate,
      frontFileId: this.data.frontFileId,
      backFileId: this.data.backFileId
    }

    const promise = this.data.isUpdate
      ? api.updateDriverCertificateApi(this.data.editCertificate.id, Object.assign(payload, {
          rowVersion: this.data.editCertificate.rowVersion
        }))
      : api.createDriverCertificateApi(this.data.driverId, Object.assign(payload, {
          certificateType: this.data.typeIndex + 1
        }))

    promise
      .then(() => {
        wx.showToast({ title: '提交成功', icon: 'success' })
        this.setData({ showForm: false })
        this.onShow()
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  }
})
