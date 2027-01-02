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

// 证件表单草稿：系统级选图面板关闭后页面可能触发 onShow 重入甚至整页重载，
// 草稿用于恢复未提交的号码、日期与已上传文件，避免用户填写内容被清空。
const DRAFT_KEY = 'cityrelay_certificate_form_draft'
const DRAFT_TTL = 60 * 60 * 1000

function readDraft(type) {
  try {
    const raw = wx.getStorageSync(DRAFT_KEY)
    if (!raw) return null
    const draft = typeof raw === 'string' ? JSON.parse(raw) : raw
    if (!draft || Number(draft.type) !== Number(type)) return null
    if (!draft.updatedAt || Date.now() - draft.updatedAt > DRAFT_TTL) return null
    return draft
  } catch (e) {
    return null
  }
}

function writeDraft(draft) {
  try {
    wx.setStorageSync(DRAFT_KEY, Object.assign({}, draft, { updatedAt: Date.now() }))
  } catch (e) {
    // 存储不可用时忽略，不影响提交。
  }
}

function removeDraft() {
  try {
    wx.removeStorageSync(DRAFT_KEY)
  } catch (e) {
    // 忽略。
  }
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

// 证件状态：1 未提交、2 待审核、3 已认证、4 已拒绝、5 已过期。
const CERT_STATUS_NOT_SUBMITTED = 1

// 仅「未提交」的当前版本可由司机本人发起送审。
// 已拒绝证件需先经「更新证件」修改（服务端会把状态重置为未提交）后再送审。
function isSubmittable(cert) {
  return !!cert && cert.certificateStatus === CERT_STATUS_NOT_SUBMITTED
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
    // 编辑态表单中正/反面照片的展示路径（本地临时文件或鉴权下载后的临时路径），用于上传后回显图片。
    formFrontPath: '',
    formBackPath: '',
    submitting: false,
    uploading: false,
    // 当前证件是否处于「未提交」状态：可发起送审，展示「提交审核」按钮。
    canSubmitAudit: false,
    // 送审请求进行中，防止重复点击。
    submittingAudit: false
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
    // 页面被重新载入时恢复未提交的表单草稿，保持编辑态。
    const draft = readDraft(type)
    if (draft) {
      this.setData({
        editing: true,
        certificateNumber: draft.certificateNumber || '',
        issueDate: draft.issueDate || '',
        expiryDate: draft.expiryDate || '',
        frontFileId: draft.frontFileId || null,
        backFileId: draft.backFileId || null
      })
      // 草稿仅保存文件 Id，重新载入后需拉取图片回显到表单。
      if (draft.frontFileId) this.loadFormPhoto(draft.frontFileId, 'front')
      if (draft.backFileId) this.loadFormPhoto(draft.backFileId, 'back')
    }
    wx.setNavigationBarTitle({ title: def.label + '详情' })
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ loading: false, hasDriver: false })
      return
    }
    // 首次进入展示加载态；选图面板关闭导致的 onShow 重入不重置加载态与编辑态。
    this.loadDetail(!this._loaded)
  },

  // 拉取司机证件列表并定位当前证件类型的当前版本，刷新详情、状态与底部操作区。
  // firstLoad：首次进入展示整页加载态；重入与送审后刷新均不打断当前画面。
  loadDetail(firstLoad) {
    const seq = (this._loadSeq || 0) + 1
    this._loadSeq = seq
    // 选图面板关闭后 onShow 可能重入：此时不得整页回到加载态，也不得复位编辑态与已填写内容。
    const keepEditing = this.data.editing === true
    const formState = {
      certificateNumber: this.data.certificateNumber,
      issueDate: this.data.issueDate,
      expiryDate: this.data.expiryDate,
      frontFileId: this.data.frontFileId,
      backFileId: this.data.backFileId,
      formFrontPath: this.data.formFrontPath,
      formBackPath: this.data.formBackPath
    }
    if (firstLoad) this.setData({ loading: true })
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
            id: cert.id,
            certificateStatus: cert.certificateStatus,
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
            // 仅「未提交」状态可送审：已拒绝证件需先经「更新证件」修改，
            // 服务端会把状态重置为未提交，届时才可再次送审。
            canSubmitAudit: isSubmittable(detail),
            // 未生成时直接展开提交表单；已生成时先展示详情，点「更新证件」再展开表单。
            // 编辑态被保留时沿用用户已填写与已上传内容，避免选图后表单被清空。
            editing: keepEditing ? true : (!cert),
            editCertificate: cert,
            certificateNumber: keepEditing ? formState.certificateNumber : '',
            issueDate: keepEditing ? formState.issueDate : (cert && cert.issueDate ? fmt.formatDate(cert.issueDate) : ''),
            expiryDate: keepEditing ? formState.expiryDate : (cert && cert.expiryDate ? fmt.formatDate(cert.expiryDate) : ''),
            frontFileId: keepEditing ? formState.frontFileId : (cert ? cert.frontFileId : null),
            backFileId: keepEditing ? formState.backFileId : (cert ? cert.backFileId : null),
            formFrontPath: keepEditing ? formState.formFrontPath : '',
            formBackPath: keepEditing ? formState.formBackPath : '',
            submitting: keepEditing ? this.data.submitting : false,
            uploading: keepEditing ? this.data.uploading : false,
            loading: false
          })
          this._loaded = true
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
    const frontFileId = cert ? cert.frontFileId : null
    const backFileId = cert ? cert.backFileId : null
    this.setData({
      editing: true,
      certificateNumber: '',
      issueDate: cert && cert.issueText !== '--' ? cert.issueText : '',
      expiryDate: cert && cert.expiryText !== '--' ? cert.expiryText : '',
      frontFileId: frontFileId,
      backFileId: backFileId,
      // 复用详情页已下载的照片路径，未就绪则重新拉取，确保更新表单直接展示已有照片。
      formFrontPath: (cert && cert.frontState === 'ready' && cert.frontTempPath) || '',
      formBackPath: (cert && cert.backState === 'ready' && cert.backTempPath) || ''
    })
    if (frontFileId && !this.data.formFrontPath) this.loadFormPhoto(frontFileId, 'front')
    if (backFileId && !this.data.formBackPath) this.loadFormPhoto(backFileId, 'back')
    this.persistDraft()
  },

  // 下载已上传证件照片到编辑表单展示路径，供上传/更新后回显与预览。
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

  cancelEdit() {
    this.setData({ editing: false })
    removeDraft()
  },

  // 保存未提交表单草稿，选图或页面重载后可恢复。
  persistDraft() {
    if (!this.data.editing) return
    writeDraft({
      type: this.data.type,
      certificateNumber: this.data.certificateNumber,
      issueDate: this.data.issueDate,
      expiryDate: this.data.expiryDate,
      frontFileId: this.data.frontFileId,
      backFileId: this.data.backFileId
    })
  },

  onNumberInput(e) {
    this.setData({ certificateNumber: e.detail.value })
    this.persistDraft()
  },

  onIssueDateChange(e) {
    this.setData({ issueDate: e.detail.value })
    this.persistDraft()
  },

  onExpiryDateChange(e) {
    this.setData({ expiryDate: e.detail.value })
    this.persistDraft()
  },

  chooseFront() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(2)
      .then((file) => {
        const localPath = file && file.localPath ? file.localPath : ''
        this.setData({ frontFileId: file.id, formFrontPath: localPath })
        if (!localPath) this.loadFormPhoto(file.id, 'front')
        this.persistDraft()
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  chooseBack() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(2)
      .then((file) => {
        const localPath = file && file.localPath ? file.localPath : ''
        this.setData({ backFileId: file.id, formBackPath: localPath })
        if (!localPath) this.loadFormPhoto(file.id, 'back')
        this.persistDraft()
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
        removeDraft()
        wx.showToast({ title: '提交成功', icon: 'success' })
        setTimeout(() => wx.navigateBack(), 600)
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  // 提交审核：仅「未提交」状态的当前版本可送审。
  // 服务端按 rowVersion 做乐观并发校验；送审成功后证件状态与 rowVersion 均会变化，
  // 因此需重新拉取列表刷新详情，刷新后「提交审核」按钮因状态不再可送审而隐藏。
  sendAudit() {
    if (this.data.submittingAudit) return
    const cert = this.data.detail
    if (!isSubmittable(cert)) {
      wx.showToast({ title: '当前证件状态不可提交审核', icon: 'none' })
      return
    }
    this.setData({ submittingAudit: true })
    api.submitDriverCertificateAuditApi(cert.id, cert.rowVersion)
      .then(() => {
        // 标记列表页需要刷新，返回后由「我的证件」onShow 重新拉取。
        const app = getApp()
        app.globalData.certificatesDirty = true
        const autoApproved = this.data.toggleEnabled === false
        wx.showToast({
          title: autoApproved ? '已提交，自动审核通过' : '已提交审核',
          icon: 'success'
        })
        this.loadDetail(false)
      })
      .catch(() => {
        // 失败提示已由 request 统一弹出，此处仅复位按钮状态。
      })
      .then(() => {
        this.setData({ submittingAudit: false })
      })
  }
})
