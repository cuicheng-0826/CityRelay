// 申请成为司机（三步聚合引导）：基本档案 / 证件核验 / 绑定车辆。
// 仅做状态汇总与维护页跳转，提交审核复用既有 /api/driver-audits/{id}/submit。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')
const enums = require('../../utils/enums')

function safe(promise) {
  return promise.catch(() => null)
}

const CERT_TYPES = [1, 2, 3]

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading',
    driver: null,
    driverName: '',
    phoneBoundText: '已绑定手机号（后端加密保存，不回显）',
    auditLabel: '',
    steps: [],
    certificateRows: [],
    vehicleSummary: '',
    vehicleAuditLabel: '',
    agreed: false,
    submitting: false,
    canSubmit: false
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
      return
    }
    this.setData({ isLoggedIn: true })
    this.refresh()
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  goBack() {
    wx.navigateBack({
      fail() {
        wx.redirectTo({ url: '/pages/profile/profile' })
      }
    })
  },

  goStep(e) {
    const path = e.currentTarget.dataset.path
    if (!path) return
    wx.navigateTo({ url: path })
  },

  goCertificates() {
    wx.navigateTo({ url: '/pages/driver/certificates' })
  },

  goVehicles() {
    wx.navigateTo({ url: '/pages/vehicle/list' })
  },

  onAgreementChange(e) {
    this.setData({ agreed: e.detail.value.length > 0 })
    this.updateSubmitFlag()
  },

  updateSubmitFlag() {
    const d = this.data.driver
    const canSubmit = Boolean(d && d.auditStatus === 1 && this.data.agreed && !this.data.submitting)
    this.setData({ canSubmit: canSubmit })
  },

  refresh() {
    this.setData({ viewState: 'loading' })
    return Promise.all([
      safe(api.getCurrentDriverApi()),
      safe(api.getUserIdentitiesApi())
    ]).then((results) => {
      if (!token.isLoggedIn()) {
        this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
        return
      }
      const driver = results[0]
      const identities = results[1] || []
      const hasPhone = identities.some((i) => i.providerCode === 'PHONE')
      const hasWechat = identities.some((i) => i.providerCode === 'WECHAT')
      const phoneBoundText = hasPhone
        ? '已绑定手机号（后端加密保存，不回显）'
        : hasWechat ? '微信一键登录（未绑定手机号）' : '登录身份已绑定'

      getApp().setCurrentDriver(driver || null)
      if (driver) {
        role.setDriverAvailable(true)
      }

      if (!driver) {
        this.setData({
          driver: null,
          driverName: '',
          phoneBoundText: phoneBoundText,
          auditLabel: '',
          steps: [
            { num: 1, title: '基本档案', statusText: '待办', statusType: 'pending', desc: '创建司机档案并填写姓名', path: '/pages/driver/profile' },
            { num: 2, title: '证件核验', statusText: '待办', statusType: 'pending', desc: '上传身份证、驾驶证与从业资格证', path: '' },
            { num: 3, title: '绑定车辆', statusText: '待办', statusType: 'pending', desc: '绑定自有车辆并上传车辆证件', path: '' }
          ],
          certificateRows: [],
          vehicleSummary: '',
          vehicleAuditLabel: '',
          canSubmit: false,
          viewState: 'ready'
        })
        return
      }

      return Promise.all([
        safe(api.getDriverCertificatesApi(driver.id)),
        safe(api.getMyVehiclesApi(1))
      ]).then((sub) => {
        const certList = ((sub[0] && sub[0].items) || []).filter((c) => c.isCurrent === true)
        const vehicles = (sub[1] && sub[1].items) || []
        const normalVehicles = vehicles.filter((v) => v.vehicleStatus === 1)
        const primaryVehicle = normalVehicles[0] || vehicles[0] || null

        const certificateRows = CERT_TYPES.map((type) => {
          const c = certList.filter((x) => x.certificateType === type)[0]
          const status = c ? c.certificateStatus : 1
          return {
            type: type,
            typeLabel: enums.labelOf(enums.DriverCertificateTypeLabels, type),
            statusLabel: enums.labelOf(enums.DriverCertificateStatusLabels, status),
            statusValue: status,
            hasFront: Boolean(c && c.frontFileId),
            hasBack: Boolean(c && c.backFileId)
          }
        })

        const anyCertPending = certificateRows.some((r) => r.statusValue === 2)
        const allCertApproved = certificateRows.every((r) => r.statusValue === 3)
        const certStepState = allCertApproved
          ? { statusText: '已完成', statusType: 'done' }
          : anyCertPending ? { statusText: '审核中', statusType: 'auditing' }
            : { statusText: '待办', statusType: 'pending' }

        const anyVehiclePending = vehicles.some((v) => v.auditStatus === 2)
        const vehicleDone = normalVehicles.some((v) => v.auditStatus === 3)
        const vehicleStepState = vehicleDone
          ? { statusText: '已完成', statusType: 'done' }
          : anyVehiclePending ? { statusText: '审核中', statusType: 'auditing' }
            : { statusText: '待办', statusType: 'pending' }

        const steps = [
          {
            num: 1,
            title: '基本档案',
            statusText: driver.auditStatus === 3 ? '已完成' : driver.auditStatus === 2 ? '审核中' : '已填写',
            statusType: driver.auditStatus === 3 ? 'done' : driver.auditStatus === 2 ? 'auditing' : 'done',
            desc: driver.driverName,
            path: '/pages/driver/profile'
          },
          Object.assign({
            num: 2,
            title: '证件核验',
            desc: '身份证 / 驾驶证 / 从业资格证',
            path: '/pages/driver/certificates'
          }, certStepState),
          Object.assign({
            num: 3,
            title: '绑定车辆',
            desc: '绑定准运车辆并提交车辆证件',
            path: '/pages/vehicle/list'
          }, vehicleStepState)
        ]

        const vehicleSummary = primaryVehicle
          ? primaryVehicle.plateNumber + ' | ' + enums.labelOf(enums.VehicleTypeLabels, primaryVehicle.vehicleType)
            + (primaryVehicle.vehicleLength ? ' ' + primaryVehicle.vehicleLength + '米' : '')
          : '暂未绑定车辆'

        this.setData({
          driver: driver,
          driverName: driver.driverName,
          phoneBoundText: phoneBoundText,
          auditLabel: enums.labelOf(enums.DriverAuditStatusLabels, driver.auditStatus),
          steps: steps,
          certificateRows: certificateRows,
          vehicleSummary: vehicleSummary,
          vehicleAuditLabel: primaryVehicle ? enums.labelOf(enums.VehicleAuditStatusLabels, primaryVehicle.auditStatus) : '',
          viewState: 'ready'
        })
        this.updateSubmitFlag()
      })
    })
      .catch(() => this.setData({ viewState: 'error' }))
  },

  submitApply() {
    if (!this.data.canSubmit) return
    const d = this.data.driver
    this.setData({ submitting: true })
    this.updateSubmitFlag()
    api.submitDriverAuditApi(d.id, d.rowVersion)
      .then(() => {
        wx.showToast({ title: '申请已提交，等待审核', icon: 'success' })
        role.setRole('driver')
        setTimeout(() => wx.redirectTo({ url: '/pages/driver/home' }), 1200)
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
        this.updateSubmitFlag()
      })
  }
})
