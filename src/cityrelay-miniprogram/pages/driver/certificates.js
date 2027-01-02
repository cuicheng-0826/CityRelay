// 我的证件：按身份证 / 驾驶证 / 从业资格证分组展示，点击分组进入对应证件详情。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')

const CERT_DEFS = [
  { type: 1, label: '身份证', optional: false, extraLabel: '有效期限', icon: 'ic-id-card-color' },
  { type: 2, label: '驾驶证', optional: false, extraLabel: '有效期限', icon: 'ic-driver-license-color' },
  { type: 3, label: '从业资格证', optional: true, extraLabel: '有效期限', icon: 'ic-qualification-cert-color' }
]

function statusOf(cert) {
  if (!cert) return { text: '未上传', cls: 'st-idle' }
  const status = cert.certificateStatus
  if (status === 3) return { text: '已认证', cls: 'st-approved' }
  if (status === 2) return { text: '待审核', cls: 'st-pending' }
  if (status === 4) return { text: '已拒绝', cls: 'st-rejected' }
  if (status === 5) return { text: '已过期', cls: 'st-rejected' }
  return { text: '未提交', cls: 'st-idle' }
}

Page({
  data: {
    loading: true,
    hasDriver: false,
    driverName: '',
    toggleEnabled: null,
    noticeText: '您尚未上传任何证件，上传后可提交审核',
    certGroups: [],
    hasAnyCert: false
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
        // 详情页修改后回跳或重新进入本页时，强制清除刷新标记并重新拉取。
        app.globalData.certificatesDirty = false
        this.setData({ hasDriver: true, driverName: driver.driverName || '' })
        return Promise.all([
          api.getDriverCertificatesApi(driver.id),
          api.getDriverCertificateToggleApi().catch(() => null)
        ]).then((results) => {
          const items = (results[0] && results[0].items) || []
          const toggle = results[1]
          const groups = CERT_DEFS.map((def) => {
            const matched = items.filter((c) => c.certificateType === def.type)
            const current = matched.filter((c) => c.isCurrent === true)
            const cert = current.length ? current[current.length - 1] : null
            const st = statusOf(cert)
            // 三类证件统一展示有效期限：当前版本签发日期 ~ 有效期至；缺失字段降级为 --。
            let extraText = '--'
            if (cert && cert.issueDate && cert.expiryDate) {
              extraText = fmt.formatDate(cert.issueDate) + ' ~ ' + fmt.formatDate(cert.expiryDate)
            } else if (cert && cert.expiryDate) {
              extraText = fmt.formatDate(cert.expiryDate)
            }
            return {
              type: def.type,
              label: def.label,
              iconName: def.icon,
              optional: def.optional,
              extraLabel: def.extraLabel,
              hasCert: !!cert,
              statusText: st.text,
              statusClass: st.cls,
              nameText: this.data.driverName || '--',
              numberText: cert && cert.maskedCertificateNumber
                ? cert.maskedCertificateNumber
                : (cert && cert.hasCertificateNumber ? '已填写' : '--'),
              extraText: extraText
            }
          })
          const hasAnyCert = groups.some((g) => g.hasCert)
          const noticeText = hasAnyCert
            ? (toggle && toggle.manualAuditEnabled === false
                ? '证件人工审核未启用：提交后将自动审核通过'
                : '证件需人工审核：提交后请等待审核结果')
            : '您尚未上传任何证件，上传后可提交审核'
          this.setData({
            toggleEnabled: toggle ? toggle.manualAuditEnabled : null,
            certGroups: groups,
            hasAnyCert: hasAnyCert,
            noticeText: noticeText,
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

  goDriverProfile() {
    wx.navigateTo({ url: '/pages/driver/profile' })
  },

  goDetail(e) {
    const type = Number(e.currentTarget.dataset.type)
    if (!type) return
    wx.navigateTo({ url: '/pages/driver/certificate-detail?type=' + type })
  },

  goService() {
    wx.showToast({ title: '请通过平台官方渠道联系客服', icon: 'none' })
  }
})
