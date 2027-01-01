// 我的车辆列表：展示与新增入口。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')

Page({
  data: {
    loading: true,
    isLoggedIn: false,
    items: [],
    totalCount: 0,
    pageIndex: 1,
    hasMore: false,
    loadingMore: false
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, loading: false })
      return
    }
    this.setData({ isLoggedIn: true })
    this.refresh()
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  refresh() {
    this.setData({ loading: true })
    this.loadPage(1, true)
  },

  loadPage(pageIndex, reset) {
    return api.getMyVehiclesApi(pageIndex)
      .then((page) => {
        const mapped = page.items.map((v) => ({
          id: v.id,
          plateNumber: v.plateNumber,
          vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, v.vehicleType),
          lengthLabel: v.vehicleLength ? enums.labelOf(enums.VehicleLengthLabels, v.vehicleLength) : '-',
          loadWeight: v.loadWeight == null ? '-' : v.loadWeight + ' 吨',
          statusLabel: v.vehicleStatus === 1 ? '正常' : v.vehicleStatus === 2 ? '已禁用' : '已注销',
          auditLabel: enums.labelOf(enums.VehicleAuditStatusLabels, v.auditStatus),
          auditValue: v.auditStatus,
          updatedText: fmt.formatDateTime(v.updatedAt)
        }))
        const items = reset ? mapped : this.data.items.concat(mapped)
        this.setData({
          items: items,
          totalCount: page.totalCount,
          pageIndex: pageIndex,
          hasMore: items.length < page.totalCount,
          loading: false
        })
      })
      .catch((err) => {
        if (err && err.status === 401) {
          this.setData({ isLoggedIn: false, loading: false })
          return
        }
        this.setData({ loading: false })
      })
  },

  onReachBottom() {
    if (!this.data.hasMore || this.data.loadingMore || this.data.loading) {
      return
    }
    this.setData({ loadingMore: true })
    this.loadPage(this.data.pageIndex + 1, false)
      .then(() => this.setData({ loadingMore: false }))
  },

  goEdit() {
    wx.navigateTo({ url: '/pages/vehicle/edit' })
  },

  goEditExisting(e) {
    wx.navigateTo({ url: '/pages/vehicle/edit?id=' + e.currentTarget.dataset.id })
  },

  goCertificates(e) {
    wx.navigateTo({ url: '/pages/vehicle/certificates?vehicleId=' + e.currentTarget.dataset.id })
  }
})
