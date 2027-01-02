// 车辆证件：按车辆查看与提交/更新（图片上传 + 审核开关提示）。
const api = require('../../utils/api')
const upload = require('../../utils/upload')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')

Page({
  data: {
    vehicleId: 0,
    vehiclePlate: '',
    loading: true,
    toggleEnabled: null,
    certificates: [],
    // 提交弹层
    showForm: false,
    isUpdate: false,
    editCertificate: null,
    typeIndex: 0,
    types: [],
    issueDate: '',
    expiryDate: '',
    frontFileId: null,
    frontFileName: '',
    backFileId: null,
    backFileName: '',
    submitting: false,
    uploading: false
  },

  onLoad(query) {
    this.setData({
      vehicleId: Number(query.vehicleId) || 0,
      types: [
        enums.VehicleCertificateTypeLabels[1],
        enums.VehicleCertificateTypeLabels[2],
        enums.VehicleCertificateTypeLabels[3],
        enums.VehicleCertificateTypeLabels[4]
      ]
    })
  },

  onShow() {
    if (!this.data.vehicleId || !token.isLoggedIn()) {
      this.setData({ loading: false })
      return
    }
    // 选图面板关闭后 onShow 可能重入：仅首次进入显示整页加载态，避免弹层表单被刷新。
    if (!this._loaded) this.setData({ loading: true })

    Promise.all([
      api.getVehicleDetailApi(this.data.vehicleId).catch(() => null),
      api.getVehicleCertificatesApi(this.data.vehicleId),
      api.getVehicleCertificateToggleApi().catch(() => null)
    ])
      .then((results) => {
        const vehicle = results[0]
        const list = results[1].items ? results[1].items : results[1]
        const toggle = results[2]
        this.setData({
          vehiclePlate: vehicle ? vehicle.plateNumber : '',
          certificates: this.mapCertificates(list),
          toggleEnabled: toggle ? toggle.manualAuditEnabled : null,
          loading: false
        })
        this._loaded = true
      })
      .catch(() => {
        this.setData({ loading: false })
      })
  },

  mapCertificates(items) {
    return items.map((c) => ({
      id: c.id,
      certificateType: c.certificateType,
      typeLabel: enums.labelOf(enums.VehicleCertificateTypeLabels, c.certificateType),
      statusLabel: enums.labelOf(enums.VehicleCertificateStatusLabels, c.certificateStatus),
      statusValue: c.certificateStatus,
      isCurrent: c.isCurrent,
      issueDate: c.issueDate ? fmt.formatDate(c.issueDate) : '-',
      expiryDate: c.expiryDate ? fmt.formatDate(c.expiryDate) : '-',
      auditRemark: c.auditRemark,
      frontFileId: c.frontFileId,
      backFileId: c.backFileId,
      rowVersion: c.rowVersion,
      canUpdate: c.isCurrent
    }))
  },

  openCreate() {
    this.setData({
      showForm: true,
      isUpdate: false,
      editCertificate: null,
      typeIndex: 0,
      issueDate: '',
      expiryDate: '',
      frontFileId: null,
      frontFileName: '',
      backFileId: null,
      backFileName: ''
    })
  },

  openUpdate(e) {
    const cert = this.data.certificates.filter((c) => c.id === e.currentTarget.dataset.id)[0]
    if (!cert) return
    this.setData({
      showForm: true,
      isUpdate: true,
      editCertificate: cert,
      typeIndex: cert.certificateType - 1,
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

  onIssueDateChange(e) {
    this.setData({ issueDate: e.detail.value })
  },

  onExpiryDateChange(e) {
    this.setData({ expiryDate: e.detail.value })
  },

  chooseFront() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(3)
      .then((file) => {
        this.setData({ frontFileId: file.id, frontFileName: file.originalFileName })
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  chooseBack() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(3)
      .then((file) => {
        this.setData({ backFileId: file.id, backFileName: file.originalFileName })
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  validate() {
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
      issueDate: this.data.issueDate,
      expiryDate: this.data.expiryDate,
      frontFileId: this.data.frontFileId,
      backFileId: this.data.backFileId
    }

    const promise = this.data.isUpdate
      ? api.updateVehicleCertificateApi(this.data.editCertificate.id, Object.assign(payload, {
          rowVersion: this.data.editCertificate.rowVersion
        }))
      : api.createVehicleCertificateApi(this.data.vehicleId, Object.assign(payload, {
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
