// 我的货源（货主）：分页列表与上架/下架操作。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const PAGE_SIZE = 10

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading', // loading / ready / empty / error / unauthenticated
    items: [],
    totalCount: 0,
    pageIndex: 1,
    hasMore: false,
    loadingMore: false,
    operatingId: 0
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

  refresh() {
    this.setData({ viewState: 'loading' })
    this.loadPage(1, true)
  },

  loadPage(pageIndex, reset) {
    return api.getMyFreightsApi(pageIndex)
      .then((page) => {
        const mapped = page.items.map((item) => ({
          id: item.id,
          freightNo: item.freightNo,
          title: item.freightTitle,
          cargoName: item.cargoName,
          rowVersion: item.rowVersion,
          route: regions.cityNameOf(item.originCityCode) + ' → ' + regions.cityNameOf(item.destinationCityCode),
          statusLabel: enums.labelOf(enums.FreightStatusLabels, item.freightStatus),
          statusValue: item.freightStatus,
          auditLabel: enums.labelOf(enums.FreightAuditStatusLabels, item.auditStatus),
          auditValue: item.auditStatus,
          amountText: fmt.formatAmount(item.expectedPrice, item.currencyCode),
          canOnShelf: item.freightStatus === 1 || item.freightStatus === 2 || item.freightStatus === 5,
          canOffShelf: item.freightStatus === 1 || item.freightStatus === 2 || item.freightStatus === 3 || item.freightStatus === 4,
          canPause: item.freightStatus === 3,
          canResume: item.freightStatus === 4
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
    wx.navigateTo({ url: '/pages/freight/detail?id=' + e.currentTarget.dataset.id })
  },

  // 上架（3）/暂停（4）/下架（5），口径与 Web 端一致。
  changeStatus(e) {
    const id = e.currentTarget.dataset.id
    const target = e.currentTarget.dataset.target
    const item = this.data.items.filter((it) => it.id === id)[0]
    if (!item) return

    const actionText = target === 3 ? '上架' : target === 4 ? '暂停' : '下架'
    wx.showModal({
      title: '确认' + actionText,
      content: '确定要将「' + item.title + '」' + actionText + '吗？',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ operatingId: id })
        api.updateFreightStatusApi(id, target, item.rowVersion)
          .then(() => {
            wx.showToast({ title: actionText + '成功', icon: 'success' })
            this.refresh()
          })
          .catch(() => {})
          .then(() => {
            this.setData({ operatingId: 0 })
          })
      }
    })
  },

  handleRetry() {
    this.refresh()
  }
})
