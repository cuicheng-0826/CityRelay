// 我的成交（货主与司机共用）：分页成交列表，支持成交状态筛选。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const PAGE_SIZE = 10
const TABS = [
  { key: 0, label: '全部' },
  { key: 1, label: '生效中' },
  { key: 2, label: '解除待确认' },
  { key: 3, label: '已解除' },
  { key: 4, label: '已取消' }
]

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading', // loading / ready / empty / error / unauthenticated
    tabs: TABS,
    activeStatus: 0,
    items: [],
    totalCount: 0,
    pageIndex: 1,
    hasMore: false,
    loadingMore: false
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

  onTabTap(e) {
    const status = Number(e.currentTarget.dataset.status)
    if (status === this.data.activeStatus) return
    this.setData({ activeStatus: status })
    this.refresh()
  },

  refresh() {
    this.setData({ viewState: 'loading' })
    return this.loadPage(1, true)
  },

  loadPage(pageIndex, reset) {
    const status = this.data.activeStatus || null
    return api.getMyDealsApi(pageIndex, status)
      .then((page) => {
        const mapped = page.items.map((item) => ({
          id: item.id,
          dealNo: item.dealNo,
          title: item.freightTitleSnapshot,
          route: regions.cityNameOf(item.originCityCodeSnapshot) + ' → ' + regions.cityNameOf(item.destinationCityCodeSnapshot),
          amountText: fmt.formatAmount(item.dealAmount, item.currencyCode),
          roleLabel: item.asShipper ? '货主' : '司机',
          statusLabel: enums.labelOf(enums.DealStatusLabels, item.dealStatus),
          statusValue: item.dealStatus,
          vehiclePlate: item.vehiclePlateNumberSnapshot,
          acceptedText: fmt.formatDateTime(item.acceptedAt)
        }))
        const items = reset ? mapped : this.data.items.concat(mapped)
        this.setData({
          items: items,
          totalCount: page.totalCount,
          pageIndex: pageIndex,
          hasMore: items.length < page.totalCount,
          viewState: items.length === 0 ? 'empty' : 'ready'
        })
      })
      .catch((err) => {
        if (err && err.status === 401) {
          this.setData({ viewState: 'unauthenticated', isLoggedIn: false })
          return
        }
        this.setData({ viewState: 'error' })
      })
  },

  onReachBottom() {
    if (!this.data.hasMore || this.data.loadingMore || this.data.viewState !== 'ready') {
      return
    }
    this.setData({ loadingMore: true })
    this.loadPage(this.data.pageIndex + 1, false)
      .then(() => this.setData({ loadingMore: false }))
  },

  goDetail(e) {
    wx.navigateTo({ url: '/pages/deal/detail?id=' + e.currentTarget.dataset.id })
  },

  handleRetry() {
    this.refresh()
  }
})
