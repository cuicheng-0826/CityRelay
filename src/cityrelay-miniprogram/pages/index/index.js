// 货源大厅：分页浏览可报价货源（需登录），支持起终点省市筛选。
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
    // 筛选（省市级联 picker 索引）
    provinces: [],
    originProvinceIndex: -1,
    originCityIndex: -1,
    originCities: [],
    destProvinceIndex: -1,
    destCityIndex: -1,
    destCities: []
  },

  onLoad() {
    this.setData({
      provinces: regions.ProvinceOptions.map((item) => item.name)
    })
  },

  onShow() {
    const loggedIn = token.isLoggedIn()
    this.setData({ isLoggedIn: loggedIn })
    if (loggedIn) {
      this.refresh()
    } else {
      this.setData({ viewState: 'unauthenticated' })
    }
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  refresh() {
    this.setData({ viewState: 'loading' })
    this.loadPage(1, true)
  },

  // 加载指定页数据。reset 为 true 时替换列表，否则追加。
  loadPage(pageIndex, reset) {
    const query = this.buildQuery()
    query.pageIndex = pageIndex
    query.pageSize = PAGE_SIZE

    return api.browseFreightsApi(query)
      .then((page) => {
        const mapped = page.items.map((item) => this.mapItem(item))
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
        if (reset || this.data.items.length === 0) {
          this.setData({ viewState: 'error' })
        } else {
          wx.showToast({ title: '加载失败，请重试', icon: 'none' })
        }
      })
  },

  buildQuery() {
    const query = {}
    if (this.data.originProvinceIndex >= 0) {
      query.originProvinceCode = regions.ProvinceOptions[this.data.originProvinceIndex].code
    }
    if (this.data.originCityIndex >= 0 && this.data.originCities[this.data.originCityIndex]) {
      query.originCityCode = this.data.originCities[this.data.originCityIndex].code
    }
    if (this.data.destProvinceIndex >= 0) {
      query.destinationProvinceCode = regions.ProvinceOptions[this.data.destProvinceIndex].code
    }
    if (this.data.destCityIndex >= 0 && this.data.destCities[this.data.destCityIndex]) {
      query.destinationCityCode = this.data.destCities[this.data.destCityIndex].code
    }
    return query
  },

  mapItem(item) {
    return {
      id: item.id,
      freightNo: item.freightNo,
      title: item.freightTitle,
      cargoName: item.cargoName,
      originCity: regions.cityNameOf(item.originCityCode),
      destCity: regions.cityNameOf(item.destinationCityCode),
      loadingTimeTypeLabel: enums.labelOf(enums.LoadingTimeTypeLabels, item.loadingTimeType),
      pricingTypeLabel: enums.labelOf(enums.PricingTypeLabels, item.pricingType),
      amountText: fmt.formatAmount(item.expectedPrice, item.currencyCode),
      publishedText: fmt.formatDateTime(item.publishedAt)
    }
  },

  onReachBottom() {
    if (!this.data.hasMore || this.data.loadingMore || this.data.viewState !== 'ready') {
      return
    }
    this.setData({ loadingMore: true })
    this.loadPage(this.data.pageIndex + 1, false)
      .then(() => this.setData({ loadingMore: false }))
  },

  onPullDownRefresh() {
    if (!this.data.isLoggedIn) {
      wx.stopPullDownRefresh()
      return
    }
    this.refresh()
    setTimeout(() => wx.stopPullDownRefresh(), 600)
  },

  // ===== 筛选选择 =====

  onOriginProvinceChange(e) {
    const index = Number(e.detail.value)
    const province = regions.ProvinceOptions[index]
    this.setData({
      originProvinceIndex: index,
      originCityIndex: -1,
      originCities: regions.CityOptionsByProvince[province.code] || []
    })
    this.refresh()
  },

  onOriginCityChange(e) {
    if (this.data.originProvinceIndex < 0) {
      return
    }
    this.setData({ originCityIndex: Number(e.detail.value) })
    this.refresh()
  },

  onDestProvinceChange(e) {
    const index = Number(e.detail.value)
    const province = regions.ProvinceOptions[index]
    this.setData({
      destProvinceIndex: index,
      destCityIndex: -1,
      destCities: regions.CityOptionsByProvince[province.code] || []
    })
    this.refresh()
  },

  onDestCityChange(e) {
    if (this.data.destProvinceIndex < 0) {
      return
    }
    this.setData({ destCityIndex: Number(e.detail.value) })
    this.refresh()
  },

  clearOriginFilter() {
    this.setData({ originProvinceIndex: -1, originCityIndex: -1, originCities: [] })
    this.refresh()
  },

  clearDestFilter() {
    this.setData({ destProvinceIndex: -1, destCityIndex: -1, destCities: [] })
    this.refresh()
  },

  goDetail(e) {
    const id = e.currentTarget.dataset.id
    wx.navigateTo({ url: '/pages/freight/detail?id=' + id })
  },

  handleRetry() {
    this.refresh()
  }
})
