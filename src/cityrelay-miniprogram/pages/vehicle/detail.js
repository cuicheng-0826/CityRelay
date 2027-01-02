// 车辆详情：基本信息 + 车辆证件信息（含车辆送审、证件提交/更新弹层）。
// 基本信息整卡点击进入编辑页；证件列表下方加号卡打开新证件提交弹层。
// 降级约束：车辆模型无颜色/VIN 字段、证件号码密文存储不回显、证件图片需鉴权头无法直接预览，均不展示。
const api = require('../../utils/api')
const upload = require('../../utils/upload')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')
const { BASE_URL } = require('../../config')

// 车辆审核与证件状态胶囊配色：未提交 / 待审核为琥珀色，已通过绿色，已拒绝 / 已过期红色。
function auditPillClass(value) {
  if (value === 3) return 'pill-green'
  if (value === 4 || value === 5) return 'pill-red'
  if (value === 1 || value === 2) return 'pill-amber'
  return 'pill-gray'
}

// 业务状态胶囊配色：1 正常绿色，2 已禁用红色，3 已注销灰色。
function statusPillClass(value) {
  if (value === 1) return 'pill-green'
  if (value === 2) return 'pill-red'
  return 'pill-gray'
}

Page({
  data: {
    vehicleId: 0,
    loading: true,
    isLoggedIn: false,
    loadError: false,
    // 基本信息
    plateNumber: '',
    vehicleNo: '',
    vehicleTypeLabel: '',
    lengthLabel: '',
    loadWeight: '',
    statusLabel: '',
    statusValue: 0,
    statusPillClass: 'pill-gray',
    auditLabel: '',
    auditValue: 0,
    auditPillClass: 'pill-gray',
    auditRemark: '',
    rowVersion: '',
    canSubmitAudit: false,
    auditSubmitting: false,
    // 证件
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
    // 弹层表单正/反面照片的回显路径（本次上传的本地临时路径或经鉴权下载的临时路径）。
    formFrontPath: '',
    formBackPath: '',
    submitting: false,
    uploading: false
  },

  onLoad(query) {
    this.setData({
      vehicleId: Number(query.id) || 0,
      types: [
        enums.VehicleCertificateTypeLabels[1],
        enums.VehicleCertificateTypeLabels[2],
        enums.VehicleCertificateTypeLabels[3],
        enums.VehicleCertificateTypeLabels[4]
      ]
    })
  },

  onShow() {
    const loggedIn = token.isLoggedIn()
    if (!this.data.vehicleId || !loggedIn) {
      this.setData({ isLoggedIn: loggedIn, loading: false, loadError: !this.data.vehicleId && loggedIn })
      return
    }
    // 选图面板关闭后 onShow 可能重入：仅首次进入显示整页加载态，避免证件弹层被刷新。
    if (!this._loaded) this.setData({ isLoggedIn: true, loading: true, loadError: false })
    this.fetchDetail()
  },

  // 拉取车辆、证件与审核开关并写入页面数据（送审成功后也复用此方法刷新）。
  fetchDetail() {
    return Promise.all([
      api.getVehicleDetailApi(this.data.vehicleId),
      api.getVehicleCertificatesApi(this.data.vehicleId).catch(() => null),
      api.getVehicleCertificateToggleApi().catch(() => null)
    ])
      .then((results) => {
        const v = results[0]
        const list = results[1] ? (results[1].items ? results[1].items : results[1]) : []
        const toggle = results[2]
        this.setData({
          plateNumber: v.plateNumber,
          vehicleNo: v.vehicleNo || '',
          vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, v.vehicleType),
          lengthLabel: v.vehicleLength ? enums.labelOf(enums.VehicleLengthLabels, v.vehicleLength) : '',
          loadWeight: v.loadWeight == null ? '' : v.loadWeight + ' 吨',
          statusLabel: v.vehicleStatus === 1 ? '正常' : v.vehicleStatus === 2 ? '已禁用' : '已注销',
          statusValue: v.vehicleStatus,
          statusPillClass: statusPillClass(v.vehicleStatus),
          auditLabel: enums.labelOf(enums.VehicleAuditStatusLabels, v.auditStatus),
          auditValue: v.auditStatus,
          auditPillClass: auditPillClass(v.auditStatus),
          auditRemark: v.lastAuditRemark || '',
          rowVersion: v.rowVersion || '',
          // 与 Web 端口径一致：已注销不可送审，仅未提交（1）或已拒绝（4）可提交审核。
          canSubmitAudit: v.vehicleStatus !== 3 && (v.auditStatus === 1 || v.auditStatus === 4),
          toggleEnabled: toggle ? toggle.manualAuditEnabled : null,
          certificates: this.mapCertificates(list),
          loading: false
        })
        this._loaded = true
      })
      .catch((err) => {
        if (err && err.status === 401) {
          this.setData({ isLoggedIn: false, loading: false })
          return
        }
        this.setData({ loading: false, loadError: true })
      })
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  // 仅展示当前版本证件（历史版本在证件管理页查看）。
  mapCertificates(items) {
    return items
      .filter((c) => c.isCurrent)
      .map((c) => ({
        id: c.id,
        certificateType: c.certificateType,
        typeLabel: enums.labelOf(enums.VehicleCertificateTypeLabels, c.certificateType),
        statusLabel: enums.labelOf(enums.VehicleCertificateStatusLabels, c.certificateStatus),
        statusValue: c.certificateStatus,
        pillClass: auditPillClass(c.certificateStatus),
        issueDate: c.issueDate ? fmt.formatDate(c.issueDate) : '-',
        expiryDate: c.expiryDate ? fmt.formatDate(c.expiryDate) : '-',
        auditRemark: c.auditRemark,
        frontFileId: c.frontFileId,
        backFileId: c.backFileId,
        rowVersion: c.rowVersion
      }))
  },

  goEdit() {
    wx.navigateTo({ url: '/pages/vehicle/edit?id=' + this.data.vehicleId })
  },

  // 基本信息卡右侧「提交审核」：确认后调用既有车辆送审接口并刷新详情。
  // 按钮使用 catchtap，避免触发整卡跳转编辑页。
  submitAudit() {
    if (this.data.auditSubmitting || !this.data.canSubmitAudit) return
    wx.showModal({
      title: '提交审核',
      content: '确认提交车辆资料审核吗？',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ auditSubmitting: true })
        api.submitVehicleAuditApi(this.data.vehicleId, this.data.rowVersion)
          .then(() => this.fetchDetail())
          .then(() => {
            wx.showToast({
              title: this.data.auditValue === 3 ? '已提交，车辆已自动审核通过' : '已提交审核',
              icon: 'none'
            })
          })
          .catch(() => {})
          .then(() => this.setData({ auditSubmitting: false }))
      }
    })
  },

  // 证件信息卡「新增车辆证件」卡：提交新证件（表单弹层）。
  openSubmitCert() {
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
      backFileName: '',
      formFrontPath: '',
      formBackPath: ''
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
      backFileName: cert.backFileId ? '已上传反面（保留）' : '',
      formFrontPath: '',
      formBackPath: ''
    })
    // 既有照片经鉴权下载后回显到更新表单。
    if (cert.frontFileId) this.loadFormPhoto(cert.frontFileId, 'front')
    if (cert.backFileId) this.loadFormPhoto(cert.backFileId, 'back')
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
        const localPath = file && file.localPath ? file.localPath : ''
        this.setData({ frontFileId: file.id, frontFileName: file.originalFileName, formFrontPath: localPath })
        if (!localPath) this.loadFormPhoto(file.id, 'front')
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  chooseBack() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(3)
      .then((file) => {
        const localPath = file && file.localPath ? file.localPath : ''
        this.setData({ backFileId: file.id, backFileName: file.originalFileName, formBackPath: localPath })
        if (!localPath) this.loadFormPhoto(file.id, 'back')
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  // 带鉴权头下载证件照片到临时路径，供弹层表单回显（不直接拼接文件内容地址）。
  loadFormPhoto(fileId, side) {
    if (!fileId) {
      this.setData(side === 'front' ? { formFrontPath: '' } : { formBackPath: '' })
      return
    }
    const seqKey = side === 'front' ? '_formFrontSeq' : '_formBackSeq'
    const seq = (this[seqKey] || 0) + 1
    this[seqKey] = seq
    const pathKey = side === 'front' ? 'formFrontPath' : 'formBackPath'
    const accessToken = token.getAccessToken()
    wx.downloadFile({
      url: BASE_URL + '/api/files/' + fileId + '/content',
      header: accessToken ? { Authorization: 'Bearer ' + accessToken } : {},
      success: (res) => {
        if (seq !== this[seqKey]) return
        if (res.statusCode === 200 && res.tempFilePath) {
          this.setData({ [pathKey]: res.tempFilePath })
        }
      },
      fail: () => {
        // 回显失败时保留「已上传」文字占位，不影响替换与提交。
      }
    })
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
