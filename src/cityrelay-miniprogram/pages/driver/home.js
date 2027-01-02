// 司机工作台（司机端 Tab 1）：司机头部与接单状态只读、统计、资质自检清单、绑定车辆与推荐货源。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

// 资格自检项与维护页映射（后端 DriverQualificationCheckDto.Code）。
const CHECK_TARGETS = {
  DriverProfile: { path: '/pages/driver/profile', text: '去建档' },
  DriverStatus: { path: '/pages/driver/profile', text: '查看档案' },
  DriverAuditStatus: { path: '/pages/driver/profile', text: '查看审核' },
  Certificates: { path: '/pages/driver/certificates', text: '维护证件' },
  UserStatus: null
}

function safe(promise) {
  return promise.catch(() => null)
}

function todayPrefix() {
  const d = new Date()
  const m = d.getMonth() + 1
  const day = d.getDate()
  return d.getFullYear() + '-' + (m < 10 ? '0' + m : m) + '-' + (day < 10 ? '0' + day : day)
}

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading', // loading / ready / error / unauthenticated / no-driver
    hasDriver: false,
    driver: null,
    driverName: '',
    driverNo: '',
    auditLabel: '',
    acceptText: '',
    acceptClass: 'tag-green',
    vehicleSummary: '',
    qualificationBadge: '',
    qualificationBadgeClass: 'tag-green',
    stats: { visibleFreights: 0, quotations: '—', todayDeals: 0 },
    checks: [],
    expiringCertificates: [],
    vehicles: [],
    recommended: []
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
      return
    }
    this.setData({ isLoggedIn: true })
    this.refresh()
  },

  onPullDownRefresh() {
    if (!token.isLoggedIn()) {
      wx.stopPullDownRefresh()
      return
    }
    this.refresh().then(() => wx.stopPullDownRefresh())
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  goDriverProfile() {
    wx.navigateTo({ url: '/pages/driver/profile' })
  },

  goCertificates() {
    wx.navigateTo({ url: '/pages/driver/certificates' })
  },

  goVehicleList() {
    wx.navigateTo({ url: '/pages/vehicle/list' })
  },

  goVehicleEdit() {
    wx.navigateTo({ url: '/pages/vehicle/edit' })
  },

  goHall() {
    wx.redirectTo({ url: '/pages/index/index' })
  },

  goDeals() {
    wx.redirectTo({ url: '/pages/deal/mine' })
  },

  goQuotes() {
    wx.redirectTo({ url: '/pages/quote/mine' })
  },

  goFreightDetail(e) {
    wx.navigateTo({ url: '/pages/freight/detail?id=' + e.currentTarget.dataset.id })
  },

  goCheckTarget(e) {
    const path = e.currentTarget.dataset.path
    if (!path) return
    wx.navigateTo({ url: path })
  },

  refresh() {
    this.setData({ viewState: 'loading' })
    return Promise.all([
      safe(api.getCurrentDriverApi()),
      safe(api.getDriverQualificationApi()),
      safe(api.getMyVehiclesApi(1)),
      safe(api.browseFreightsApi({ pageIndex: 1, pageSize: 2 })),
      safe(api.getMyDealsApi(1)),
      safe(api.getMyQuotationsApi(1, { silent: true }))
    ]).then((results) => {
      const driver = results[0]
      const qualification = results[1]
      const vehiclePage = results[2]
      const browsePage = results[3]
      const dealPage = results[4]
      const quotationPage = results[5]

      if (!token.isLoggedIn()) {
        this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
        return
      }

      const app = getApp()
      app.setCurrentDriver(driver || null)
      const effectiveRole = role.confirmDriverAvailable(Boolean(driver))
      const tabbar = this.selectComponent('#tabbar')
      if (tabbar) tabbar.refresh()

      if (effectiveRole !== 'driver') {
        // 无司机档案时按身份回落规则回到货主端导航，工作台仅保留建档引导。
        this.setData({
          hasDriver: false,
          driver: null,
          isLoggedIn: true,
          viewState: 'no-driver',
          checks: [],
          expiringCertificates: [],
          stats: { visibleFreights: 0, quotations: 0, todayDeals: 0 }
        })
        return
      }

      const vehicles = (vehiclePage && vehiclePage.items) || []
      const normalVehicles = vehicles.filter((v) => v.vehicleStatus === 1)
      const primaryVehicle = normalVehicles[0] || vehicles[0] || null
      const vehicleSummary = primaryVehicle
        ? primaryVehicle.plateNumber + ' | ' + enums.labelOf(enums.VehicleTypeLabels, primaryVehicle.vehicleType)
          + (primaryVehicle.vehicleLength ? ' ' + primaryVehicle.vehicleLength + '米' : '')
        : '暂未绑定车辆'

      const checks = ((qualification && qualification.checks) || []).map((c) => {
        const target = CHECK_TARGETS[c.code] || null
        return {
          code: c.code,
          name: c.name,
          passed: c.passed === true,
          message: c.message || '',
          guidance: c.guidance || '',
          targetPath: target ? target.path : '',
          targetText: target ? target.text : ''
        }
      })

      const isQualified = Boolean(qualification && qualification.isQualified)
      const driverStatus = driver ? driver.driverStatus : 0
      const acceptText = driverStatus === 1 ? '可接单' : '平台已暂停接单'

      const deals = ((dealPage && dealPage.items) || []).filter((d) => d.AsShipper === false || d.asShipper === false)
      const prefix = todayPrefix()
      const todayDeals = deals.filter((d) => String(d.acceptedAt || '').indexOf(prefix) === 0).length

      const recommended = ((browsePage && browsePage.items) || []).slice(0, 2).map((f) => ({
        id: f.id,
        freightNo: f.freightNo,
        title: f.freightTitle,
        cargoName: f.cargoName,
        route: regions.cityNameOf(f.originCityCode) + ' → ' + regions.cityNameOf(f.destinationCityCode),
        amountText: fmt.formatAmount(f.expectedPrice, f.currencyCode),
        loadingTimeLabel: enums.labelOf(enums.LoadingTimeTypeLabels, f.loadingTimeType),
        isAssignedDriver: f.isAssignedDriver === true
      }))

      const stats = {
        visibleFreights: (browsePage && browsePage.totalCount) || 0,
        quotations: (quotationPage && quotationPage.totalCount) || 0,
        todayDeals: todayDeals
      }

      this.setData({
        hasDriver: Boolean(driver),
        driver: driver || null,
        driverName: driver ? driver.driverName : '',
        driverNo: driver ? driver.driverNo : '',
        auditLabel: driver ? enums.labelOf(enums.DriverAuditStatusLabels, driver.auditStatus) : '',
        acceptText: acceptText,
        acceptClass: driverStatus === 1 ? 'tag-green' : 'tag-orange',
        vehicleSummary: vehicleSummary,
        qualificationBadge: isQualified ? '资质核验通过' : '资质待完善',
        qualificationBadgeClass: isQualified ? 'tag-green' : 'tag-orange',
        stats: stats,
        checks: checks,
        expiringCertificates: (qualification && qualification.expiringCertificates) || [],
        vehicles: normalVehicles.map((v) => ({
          id: v.id,
          plateNumber: v.plateNumber,
          vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, v.vehicleType),
          lengthLabel: v.vehicleLength ? v.vehicleLength + '米' : '-',
          loadWeight: v.loadWeight == null ? '-' : v.loadWeight + ' 吨',
          auditLabel: enums.labelOf(enums.VehicleAuditStatusLabels, v.auditStatus)
        })),
        recommended: recommended,
        viewState: 'ready'
      })
    })
      .catch((err) => {
        if (err && err.status === 401) {
          this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
          return
        }
        this.setData({ viewState: 'error' })
      })
  },

  handleRetry() {
    this.refresh()
  }
})
