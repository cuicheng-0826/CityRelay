// 司机档案：蓝色渐变头部 + 档案总览 + 基本信息 + 证件资质审核；保留建档与姓名编辑。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')
const { BASE_URL } = require('../../config')

const CERT_TYPES = [
  { type: 1, label: '身份证', optional: false },
  { type: 2, label: '驾驶证', optional: false },
  { type: 3, label: '从业资格证', optional: true }
]

function avatarInitial(driverName, nickname) {
  const text = String(driverName || nickname || '').trim()
  return text ? text[0] : '司'
}

function certRow(def, items) {
  const matched = (items || []).filter((c) => c.certificateType === def.type)
  const current = matched.filter((c) => c.isCurrent === true)
  const cert = current.length ? current[current.length - 1] : (matched.length ? matched[matched.length - 1] : null)
  const status = cert ? cert.certificateStatus : null
  let statusText = def.optional ? '非必要' : '未提交'
  let statusClass = 'cert-idle'
  if (status === 3) {
    statusText = '已认证'
    statusClass = 'cert-approved'
  } else if (status === 2) {
    statusText = '待审核'
    statusClass = 'cert-pending'
  } else if (status === 4) {
    statusText = '已拒绝'
    statusClass = 'cert-rejected'
  } else if (status === 5) {
    statusText = '已过期'
    statusClass = 'cert-rejected'
  }
  return {
    type: def.type,
    label: def.label,
    optional: def.optional,
    status: status,
    statusText: statusText,
    statusClass: statusClass
  }
}

Page({
  data: {
    loading: true,
    isLoggedIn: false,
    hasDriver: false,
    driver: null,
    auditLabel: '',
    statusLabel: '',
    auditedText: '',
    // 档案总览展示字段
    nickname: '',
    avatarPath: '',
    avatarText: '司',
    userNo: '',
    registeredText: '',
    isVerified: false,
    archiveStatusClass: 'archive-orange',
    serviceText: '',
    serviceClass: '',
    certRows: [],
    certSummaryText: '已认证 0/2',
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
    const user = token.getUser()
    const nickname = user ? user.nickname : ''
    this.setData({
      isLoggedIn: true,
      nickname: nickname,
      avatarText: avatarInitial(null, nickname),
      userNo: user ? (user.userNo || '') : ''
    })
    this.loadDriver()
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  loadAvatar(profile) {
    const avatarFileId = profile && profile.avatarFileId
    if (!avatarFileId) {
      this.setData({ avatarPath: '' })
      return
    }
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

  loadDriver() {
    this.setData({ loading: true })
    Promise.all([
      api.getCurrentDriverApi().catch((err) => {
        if (err && err.status === 404) return null
        throw err
      }),
      api.getProfileApi().catch(() => null),
      api.getUserIdentitiesApi().catch(() => [])
    ]).then((results) => {
      const driver = results[0]
      const profile = results[1]
      const identities = results[2] || []
      const app = getApp()
      app.setCurrentDriver(driver || null)
      this.loadAvatar(profile)

      const userNo = (profile && profile.userNo) || this.data.userNo || ''
      const registeredText = profile && profile.createdAt
        ? fmt.formatDate(String(profile.createdAt).slice(0, 10))
        : ''
      const isVerified = identities.some((i) => i.isVerified === true)

      if (!driver) {
        this.setData({
          hasDriver: false,
          driver: null,
          avatarText: avatarInitial(null, this.data.nickname),
          userNo: userNo,
          registeredText: registeredText,
          isVerified: isVerified,
          loading: false
        })
        return null
      }

      return api.getDriverCertificatesApi(driver.id).catch(() => null)
        .then((certPage) => {
          const rows = CERT_TYPES.map((def) => certRow(def, certPage && certPage.items))
          const certifiedCount = rows.filter((r) => !r.optional && r.status === 3).length
          const auditStatus = driver.auditStatus
          const archiveStatusClass = auditStatus === 3
            ? 'archive-green'
            : auditStatus === 4 ? 'archive-red' : 'archive-orange'
          const serviceActive = driver.driverStatus === 1 && auditStatus === 3

          this.setData({
            hasDriver: true,
            driver: driver,
            avatarText: avatarInitial(driver.driverName, this.data.nickname),
            userNo: userNo,
            registeredText: registeredText,
            isVerified: isVerified,
            auditLabel: enums.labelOf(enums.DriverAuditStatusLabels, auditStatus),
            statusLabel: driver.driverStatus === 1 ? '正常' : driver.driverStatus === 2 ? '已禁用' : '已注销',
            auditedText: driver.lastAuditedAt ? fmt.formatDateTime(driver.lastAuditedAt) : '',
            archiveStatusClass: archiveStatusClass,
            serviceText: serviceActive ? '正常接单中' : (driver.driverStatus === 1 ? '待审核通过' : this.statusTextOf(driver.driverStatus)),
            serviceClass: serviceActive ? 'service-green' : 'service-orange',
            certRows: rows,
            certSummaryText: '已认证 ' + certifiedCount + '/' + CERT_TYPES.filter((d) => !d.optional).length,
            loading: false
          })
        })
    }).catch(() => {
      this.setData({ loading: false })
    })
  },

  statusTextOf(driverStatus) {
    return driverStatus === 1 ? '正常' : driverStatus === 2 ? '已禁用' : '已注销'
  },

  copyDriverNo() {
    const no = this.data.driver && this.data.driver.driverNo
    if (!no) return
    wx.setClipboardData({
      data: no,
      success() {
        wx.showToast({ title: '司机编号已复制', icon: 'none' })
      }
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
