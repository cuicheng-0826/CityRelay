// 证件详情：按证件类型展示当前版本信息，并承担该类型证件的提交/更新。
const api = require('../../utils/api')
const upload = require('../../utils/upload')
const token = require('../../utils/token')
const fmt = require('../../utils/format')
const { BASE_URL } = require('../../config')

const CERT_DEFS = {
  1: { label: '身份证', tip: '请上传本人有效身份证正反面', frontLabel: '人像面', backLabel: '国徽面' },
  2: { label: '驾驶证', tip: '请上传本人有效驾驶证正反面', frontLabel: '正面', backLabel: '反面' },
  3: { label: '从业资格证', optional: true, tip: '从业资格证为非必要证件，可按实际持有情况提交', frontLabel: '正面', backLabel: '反面' }
}

function statusOf(cert) {
  if (!cert) return { text: '未生成', cls: 'st-idle' }
  const status = cert.certificateStatus
  if (status === 3) return { text: '已认证', cls: 'st-approved' }
  if (status === 2) return { text: '待审核', cls: 'st-pending' }
  if (status === 4) return { text: '已拒绝', cls: 'st-rejected' }
  if (status === 5) return { text: '已过期', cls: 'st-rejected' }
  return { text: '未提交', cls: 'st-idle' }
}

Page({
  data: {
    type: 1,
    typeLabel: '身份证',
    typeTip: '',
    frontLabel: '人像面',
    backLabel: '国徽面',
    loading: true,
    hasDriver: false,
    driverId: 0,
    toggleEnabled: null,
    noticeText: '',
    detail: null,
    statusText: '未生成',
    statusClass: 'st-idle',
    editing: false,
    editCertificate: null,
    certificateNumber: '',
    issueDate: '',
    expiryDate: '',
    frontFileId: null,
    backFileId: null,
    submitting: false,
    uploading: false
  },

  onLoad(options) {
    const type = Number(options && options.type) || 1
    const def = CERT_DEFS[type] || CERT_DEFS[1]
    this.setData({
      type: type,
      typeLabel: def.label,
      typeTip: def.tip,
      frontLabel: def.frontLabel,
      backLabel: def.backLabel
    })
    wx.setNavigationBarTitle({ title: def.label + '详情' })
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ loading: false, hasDriver: false })
      return
    }
    const seq = (this._loadSeq || 0) + 1
    this._loadSeq = seq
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
          if (seq !== this._loadSeq) return
          const items = (results[0] && results[0].items) || []
          const matched = items.filter((c) => c.certificateType === this.data.type)
          const current = matched.filter((c) => c.isCurrent === true)
          const cert = current.length ? current[current.length - 1] : null
          const st = statusOf(cert)
          const toggle = results[1]
          const detail = cert ? {
            certificateNo: cert.certificateNo,
            numberState: cert.maskedCertificateNumber || '未填写',
            issueText: cert.issueDate ? fmt.formatDate(cert.issueDate) : '--',
            expiryText: cert.expiryDate ? fmt.formatDate(cert.expiryDate) : '--',
            auditRemark: cert.auditRemark || '',
            hasFront: !!cert.frontFileId,
            hasBack: !!cert.backFileId,
            frontFileId: cert.frontFileId,
            backFileId: cert.backFileId,
            frontState: cert.frontFileId ? 'loading' : 'empty',
            backState: cert.backFileId ? 'loading' : 'empty',
            frontTempPath: '',
            backTempPath: '',
            rowVersion: cert.rowVersion
          } : null
          this.setData({
            detail: detail,
            statusText: st.text,
            statusClass: st.cls,
            toggleEnabled: toggle ? toggle.manualAuditEnabled : null,
            noticeText: toggle && toggle.manualAuditEnabled === false
              ? '证件人工审核未启用：提交后将自动审核通过'
              : '证件需人工审核：提交后请等待审核结果',
            // 未生成时直接展开提交表单；已生成时先展示详情，点「更新证件」再展开表单。
            editing: !cert,
            editCertificate: cert,
            certificateNumber: '',
            issueDate: cert && cert.issueDate ? fmt.formatDate(cert.issueDate) : '',
            expiryDate: cert && cert.expiryDate ? fmt.formatDate(cert.expiryDate) : '',
            frontFileId: cert ? cert.frontFileId : null,
            backFileId: cert ? cert.backFileId : null,
            submitting: false,
            uploading: false,
            loading: false
          })
          if (detail && detail.frontFileId) this.loadPhoto(detail.frontFileId, 'front', seq)
          if (detail && detail.backFileId) this.loadPhoto(detail.backFileId, 'back', seq)
        })
      })
      .catch((err) => {
        if (seq !== this._loadSeq) return
        if (err && err.status === 404) {
          this.setData({ hasDriver: false, loading: false })
          return
        }
        this.setData({ loading: false })
      })
  },

  // 通过鉴权头下载证件照片到临时路径，供 <image> 与 wx.previewImage 使用。
  loadPhoto(fileId, side, seq) {
    if (!fileId) return
    const accessToken = token.getAccessToken()
    const stKey = 'detail.' + side + 'State'
    const pathKey = 'detail.' + side + 'TempPath'
    wx.downloadFile({
      url: BASE_URL + '/api/files/' + fileId + '/content',
      header: accessToken ? { Authorization: 'Bearer ' + accessToken } : {},
      success: (res) => {
        if (seq !== this._loadSeq) return
        if (res.statusCode === 200 && res.tempFilePath) {
          this.setData({ [stKey]: 'ready', [pathKey]: res.tempFilePath })
        } else {
          this.setData({ [stKey]: 'error' })
        }
      },
      fail: () => {
        if (seq !== this._loadSeq) return
        this.setData({ [stKey]: 'error' })
      }
    })
  },

  previewPhoto(e) {
    const side = e.currentTarget.dataset.side
    const detail = this.data.detail
    if (!detail) return
    const fileId = side === 'front' ? detail.frontFileId : detail.backFileId
    const tempPath = side === 'front' ? detail.frontTempPath : detail.backTempPath
    const state = side === 'front' ? detail.frontState : detail.backState
    if (!fileId) {
      this.startEdit()
      return
    }
    if (state === 'ready' && tempPath) {
      wx.previewImage({ urls: [tempPath] })
      return
    }
    if (state === 'error') {
      this.setData({ [side === 'front' ? 'detail.frontState' : 'detail.backState']: 'loading' })
      this.loadPhoto(fileId, side, this._loadSeq || 1)
    }
  },

  copyCertificateNo() {
    const no = this.data.detail && this.data.detail.certificateNo
    if (!no) return
    wx.setClipboardData({
      data: no,
      success() {
        wx.showToast({ title: '已复制证件业务编号', icon: 'none' })
      }
    })
  },

  goDriverProfile() {
    wx.navigateTo({ url: '/pages/driver/profile' })
  },

  goList() {
    wx.navigateBack()
  },

  startEdit() {
    const cert = this.data.detail
    this.setData({
      editing: true,
      certificateNumber: '',
      issueDate: cert && cert.issueText !== '--' ? cert.issueText : '',
      expiryDate: cert && cert.expiryText !== '--' ? cert.expiryText : '',
      frontFileId: cert ? cert.frontFileId : null,
      backFileId: cert ? cert.backFileId : null
    })
  },

  cancelEdit() {
    this.setData({ editing: false })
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
        this.setData({ frontFileId: file.id })
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  chooseBack() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(2)
      .then((file) => {
        this.setData({ backFileId: file.id })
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
    if (this.data.submitting || this.data.uploading) return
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
    const isUpdate = !!this.data.editCertificate
    const promise = isUpdate
      ? api.updateDriverCertificateApi(this.data.editCertificate.id, Object.assign(payload, {
          rowVersion: this.data.editCertificate.rowVersion
        }))
      : api.createDriverCertificateApi(this.data.driverId, Object.assign(payload, {
          certificateType: this.data.type
        }))

    promise
      .then(() => {
        // 标记列表页需要刷新，返回后由「我的证件」onShow 重新拉取。
        const app = getApp()
        app.globalData.certificatesDirty = true
        wx.showToast({ title: '提交成功', icon: 'success' })
        setTimeout(() => wx.navigateBack(), 600)
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  }
})
