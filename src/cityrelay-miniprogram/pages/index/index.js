// 货源大厅：分页浏览可报价货源（需登录），支持起终点省市筛选与卡片内联报价。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const PAGE_SIZE = 10

Page({
  // 卡片内联报价区点击占位：拦截冒泡，避免触发卡片跳转。
  noop() {},

  data: {
    isLoggedIn: false,
    canQuote: false,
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
    destCities: [],
    // 内联报价
    activeQuoteId: 0,
    myVehicles: [],
    vehicleIndex: -1,
    quoteAmount: '',
    quoteRemark: '',
    submittingQuoteId: 0,
    qualification: null
  },

  onLoad() {
    this.setData({
      provinces: regions.ProvinceOptions.map((item) => item.name)
    })
  },

  onShow() {
    const loggedIn = token.isLoggedIn()
    const canQuote = loggedIn && role.getRole() === 'driver' && role.getDriverAvailable() !== false
    this.setData({ isLoggedIn: loggedIn, canQuote: canQuote })
    if (loggedIn) {
      if (canQuote) {
        this.prepareQuoteContext()
      }
      this.refresh()
    } else {
      this.setData({ viewState: 'unauthenticated' })
    }
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  // 报价资格与本人启用车辆预加载（提交前按最新结果阻断）。
  prepareQuoteContext() {
    return Promise.all([
      api.getDriverQualificationApi().catch(() => null),
      api.getMyVehiclesApi(1).catch(() => null)
    ]).then((results) => {
      const qualification = results[0]
      const vehicles = ((results[1] && results[1].items) || []).filter(
        (v) => v.auditStatus === 3 && v.vehicleStatus === 1
      )
      this.setData({ qualification: qualification, myVehicles: vehicles })
    })
  },

  refresh() {
    this.setData({ viewState: 'loading', activeQuoteId: 0 })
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
          this.setData({ viewState: 'unauthenticated', isLoggedIn: false, canQuote: false })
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
      publishedText: fmt.formatDateTime(item.publishedAt),
      isAssignedDriver: item.isAssignedDriver === true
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

  // ===== 内联报价 =====

  toggleQuoteForm(e) {
    const id = Number(e.currentTarget.dataset.id)
    if (this.data.activeQuoteId === id) {
      this.setData({ activeQuoteId: 0 })
      return
    }

    // 提交前按既有资格判定接口逐项阻断并呈现原因与指引。
    return this.prepareQuoteContext().then(() => {
      const qualification = this.data.qualification
      if (qualification && !qualification.isQualified) {
        const reasons = (qualification.checks || [])
          .filter((c) => !c.passed)
          .map((c) => (c.message || c.name || '') + (c.guidance ? '（' + c.guidance + '）' : ''))
        wx.showModal({
          title: '暂不具备报价资格',
          content: reasons.join('；') || '请先完善司机档案与证件',
          showCancel: false
        })
        return
      }
      if (this.data.myVehicles.length === 0) {
        wx.showModal({
          title: '暂无可用车辆',
          content: '请先提交车辆并通过审核，再进行报价。',
          confirmText: '去提交',
          success: (res) => {
            if (res.confirm) {
              wx.navigateTo({ url: '/pages/vehicle/edit' })
            }
          }
        })
        return
      }
      this.setData({
        activeQuoteId: id,
        vehicleIndex: -1,
        quoteAmount: '',
        quoteRemark: ''
      })
    })
  },

  onVehicleChange(e) {
    this.setData({ vehicleIndex: Number(e.detail.value) })
  },

  onQuoteAmountInput(e) {
    this.setData({ quoteAmount: e.detail.value })
  },

  onQuoteRemarkInput(e) {
    this.setData({ quoteRemark: e.detail.value })
  },

  submitInlineQuote(e) {
    if (this.data.submittingQuoteId) return
    const freightId = Number(e.currentTarget.dataset.id)
    const vehicleIndex = this.data.vehicleIndex
    const amount = Number(this.data.quoteAmount)

    if (vehicleIndex < 0 || !this.data.myVehicles[vehicleIndex]) {
      wx.showToast({ title: '请选择报价车辆', icon: 'none' })
      return
    }
    if (!this.data.quoteAmount || isNaN(amount) || amount <= 0) {
      wx.showToast({ title: '请输入有效的报价金额', icon: 'none' })
      return
    }

    this.setData({ submittingQuoteId: freightId })
    api.submitQuotationApi({
      freightId: freightId,
      vehicleId: this.data.myVehicles[vehicleIndex].id,
      quotationAmount: amount,
      quotationRemark: this.data.quoteRemark.trim() || null
    })
      .then(() => {
        wx.showToast({ title: '报价已提交', icon: 'success' })
        this.refresh()
      })
      .catch(() => {})
      .then(() => this.setData({ submittingQuoteId: 0 }))
  },

  goDetail(e) {
    const id = e.currentTarget.dataset.id
    wx.navigateTo({ url: '/pages/freight/detail?id=' + id })
  },

  handleRetry() {
    this.refresh()
  }
})
