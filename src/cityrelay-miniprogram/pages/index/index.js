// 货源大厅（司机端 Tab 1 / 未登录可浏览公开货源）：司机身份下顶部展示
// 司机头部（姓名、编号、车辆摘要、资质核验、接单状态只读）与统计（可看货源 /
// 已报报价 / 今日撮合成交），并支持快捷筛选 chips（全部 / 匹配车型 / 尽快装货）。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const PAGE_SIZE = 10

function safe(promise) {
  return promise.catch(() => null)
}

function todayPrefix() {
  const d = new Date()
  const m = d.getMonth() + 1
  const day = d.getDate()
  return d.getFullYear() + '-' + (m < 10 ? '0' + m : m) + '-' + (day < 10 ? '0' + day : day)
}

// 城市多选展示文案：未选显示占位，单选显示城市名，多选显示「首城市等N城」（去掉「市」后缀避免卡片截断）。
function cityLabelOf(cities, codes) {
  if (!codes || codes.length === 0) return '选择城市'
  const names = codes
    .map((code) => {
      const city = (cities || []).find((item) => item.code === code)
      return city ? city.name : ''
    })
    .filter((name) => name)
  if (names.length === 0) return '选择城市'
  if (names.length === 1) return names[0]
  return names[0].replace(/市$/, '') + '等' + names.length + '城'
}

function cityHintOf(provinceIndex, codes) {
  if (provinceIndex < 0) return '先选省份再选城市'
  if (!codes || codes.length === 0) return '请选择城市（可多选）'
  return '已选' + codes.length + '个城市，点击修改'
}

// 与后端列表排序口径一致：指定司机优先、发布时间倒序、主键正序。
function compareFreight(a, b) {
  const assignedA = a.isAssignedDriver === true ? 1 : 0
  const assignedB = b.isAssignedDriver === true ? 1 : 0
  if (assignedA !== assignedB) return assignedB - assignedA
  const publishedA = String(a.publishedAt || '')
  const publishedB = String(b.publishedAt || '')
  if (publishedA !== publishedB) return publishedA < publishedB ? 1 : -1
  return (a.id || 0) - (b.id || 0)
}

Page({
  // 卡片内联报价区点击占位：拦截冒泡，避免触发卡片跳转。
  noop() {},

  data: {
    isLoggedIn: false,
    canQuote: false,
    // 司机视图头部（仅司机身份加载）
    driverHeader: null,
    driverStats: { visible: 0, quotes: 0, todayDeals: 0 },
    // 快捷筛选 chips：all 全部 / vehicle 匹配车型 / loading 尽快装货
    vehicleChipLabel: '',
    matchVehicleType: 0,
    activeChip: 'all',
    viewState: 'loading', // loading / ready / empty / error / unauthenticated
    items: [],
    totalCount: 0,
    pageIndex: 1,
    hasMore: false,
    loadingMore: false,
    // 筛选（省市级联；城市支持多选）
    provinces: [],
    originProvinceIndex: -1,
    originCityCodes: [],
    originCities: [],
    originCityLabel: '选择城市',
    originCityHint: '先选省份再选城市',
    destProvinceIndex: -1,
    destCityCodes: [],
    destCities: [],
    destCityLabel: '选择城市',
    destCityHint: '先选省份再选城市',
    // 城市多选弹层
    cityModalVisible: false,
    cityModalSide: '',
    cityModalTitle: '',
    cityModalOptions: [],
    cityModalSelectedCount: 0,
    cityModalConfirmText: '确定',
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
        this.loadDriverView()
      } else {
        this.setData({ driverHeader: null, driverStats: { visible: 0, quotes: 0, todayDeals: 0 }, activeChip: 'all', vehicleChipLabel: '' })
      }
      this.refresh()
    } else {
      this.setData({ viewState: 'unauthenticated', driverHeader: null, driverStats: { visible: 0, quotes: 0, todayDeals: 0 } })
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

  // 司机视图头部与统计：全部静默加载，失败仅影响对应区块展示。
  loadDriverView() {
    return Promise.all([
      safe(api.getCurrentDriverApi()),
      safe(api.getDriverQualificationApi()),
      safe(api.getMyVehiclesApi(1)),
      safe(api.getMyQuotationsApi(1, { silent: true })),
      safe(api.getMyDealsApi(1, null, { silent: true }))
    ]).then((results) => {
      const driver = results[0]
      const qualification = results[1]
      const vehiclePage = results[2]
      const quotationPage = results[3]
      const dealPage = results[4]

      if (!token.isLoggedIn()) return

      const vehicles = ((vehiclePage && vehiclePage.items) || [])
      const primaryVehicle = vehicles.find((v) => v.vehicleStatus === 1) || vehicles[0] || null
      const vehicleSummary = primaryVehicle
        ? primaryVehicle.plateNumber + ' | ' + enums.labelOf(enums.VehicleTypeLabels, primaryVehicle.vehicleType)
          + (primaryVehicle.vehicleLength ? ' ' + primaryVehicle.vehicleLength + '米' : '')
        : '暂未绑定车辆'

      const isQualified = Boolean(qualification && qualification.isQualified)
      const driverStatus = driver ? driver.driverStatus : 0

      const deals = ((dealPage && dealPage.items) || []).filter(
        (d) => d.AsShipper === false || d.asShipper === false
      )
      const prefix = todayPrefix()
      const todayDeals = deals.filter((d) => String(d.acceptedAt || '').indexOf(prefix) === 0).length

      // 匹配车型 chip：按本人第一辆启用车辆类型筛选；无启用车辆时不展示。
      const normalVehicle = vehicles.find((v) => v.vehicleStatus === 1) || null

      this.setData({
        driverHeader: {
          driverName: driver ? driver.driverName : '',
          driverNo: driver ? driver.driverNo : '',
          vehicleSummary: vehicleSummary,
          qualificationLabel: isQualified ? '资质核验通过' : '资质待完善',
          qualificationClass: isQualified ? 'tag-green' : 'tag-orange',
          acceptLabel: driverStatus === 1 ? '接单状态：可接单' : '接单状态：平台已暂停接单',
          acceptClass: driverStatus === 1 ? 'tag-green' : 'tag-orange'
        },
        driverStats: {
          visible: this.data.totalCount,
          quotes: (quotationPage && quotationPage.totalCount) || 0,
          todayDeals: todayDeals
        },
        vehicleChipLabel: normalVehicle
          ? '匹配车型' + (normalVehicle.vehicleLength ? '(' + normalVehicle.vehicleLength + '米)' : '')
          : '',
        matchVehicleType: normalVehicle ? normalVehicle.vehicleType : 0,
        // 车辆信息变化后原「匹配车型」筛选可能失效，回退全部。
        activeChip: this.data.activeChip === 'vehicle' && !normalVehicle ? 'all' : this.data.activeChip
      })
    })
  },

  // ===== 快捷筛选 chips =====

  onChipTap(e) {
    const chip = e.currentTarget.dataset.chip
    if (chip === this.data.activeChip) return
    this.setData({ activeChip: chip })
    this.refresh()
  },

  refresh() {
    this._browseCache = {}
    this.setData({ viewState: 'loading', activeQuoteId: 0 })
    this.loadPage(1, true)
  },

  // 加载指定页数据。reset 为 true 时替换列表，否则追加。
  loadPage(pageIndex, reset) {
    const combos = this.buildBrowseCombos()
    const request = combos.length === 1
      ? this.fetchSinglePage(combos[0], pageIndex)
      : this.fetchMergedPage(combos, pageIndex)

    return request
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
        // 司机视图统计「可看货源」随列表口径同步。
        if (this.data.canQuote && this.data.driverHeader) {
          this.setData({ 'driverStats.visible': page.totalCount })
        }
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

  fetchSinglePage(query, pageIndex) {
    return api.browseFreightsApi(Object.assign({}, query, { pageIndex: pageIndex, pageSize: PAGE_SIZE }))
  },

  // 城市多选：后端每次仅接受单一起点 / 终点城市，按所选城市（两端同时多选时取组合）
  // 拆分请求；各城市组合互不重叠。为凑满前 pageIndex 页，每个组合取第 1..pageIndex 页
  // 后按后端排序口径重排、去重并截取当前页，结果页按组合缓存供上拉加载复用。
  fetchMergedPage(combos, pageIndex) {
    const cache = this._browseCache || (this._browseCache = {})
    const tasks = []
    combos.forEach((combo) => {
      const key = JSON.stringify(combo)
      const entry = cache[key] || (cache[key] = { pages: {} })
      for (let p = 1; p <= pageIndex; p++) {
        if (entry.pages[p]) continue
        tasks.push(
          api.browseFreightsApi(Object.assign({}, combo, { pageIndex: p, pageSize: PAGE_SIZE }))
            .then((page) => {
              entry.pages[p] = { items: page.items || [], totalCount: page.totalCount || 0 }
            })
        )
      }
    })
    return Promise.all(tasks).then(() => {
      const seen = {}
      const merged = []
      let totalCount = 0
      combos.forEach((combo) => {
        const entry = cache[JSON.stringify(combo)]
        const firstPage = entry.pages[1]
        totalCount += firstPage ? firstPage.totalCount : 0
        for (let p = 1; p <= pageIndex; p++) {
          const page = entry.pages[p]
          if (!page) continue
          page.items.forEach((item) => {
            if (seen[item.id]) return
            seen[item.id] = true
            merged.push(item)
          })
        }
      })
      merged.sort(compareFreight)
      const start = (pageIndex - 1) * PAGE_SIZE
      return { items: merged.slice(start, start + PAGE_SIZE), totalCount: totalCount }
    })
  },

  // 基础筛选条件（省 + 快捷 chips，不含城市）。
  buildBaseQuery() {
    const query = {}
    if (this.data.originProvinceIndex >= 0) {
      query.originProvinceCode = regions.ProvinceOptions[this.data.originProvinceIndex].code
    }
    if (this.data.destProvinceIndex >= 0) {
      query.destinationProvinceCode = regions.ProvinceOptions[this.data.destProvinceIndex].code
    }
    // 快捷筛选 chips（仅司机身份展示）。
    if (this.data.canQuote && this.data.activeChip === 'vehicle' && this.data.matchVehicleType) {
      query.requiredVehicleType = this.data.matchVehicleType
    }
    if (this.data.canQuote && this.data.activeChip === 'loading') {
      query.loadingTimeType = 3
    }
    return query
  },

  // 按已选起点 / 终点城市组合出单次请求条件；未选城市的一侧仅保留省份条件。
  buildBrowseCombos() {
    const base = this.buildBaseQuery()
    const originCodes = this.data.originCityCodes.length > 0 ? this.data.originCityCodes : [null]
    const destCodes = this.data.destCityCodes.length > 0 ? this.data.destCityCodes : [null]
    const combos = []
    originCodes.forEach((originCode) => {
      destCodes.forEach((destCode) => {
        const query = Object.assign({}, base)
        if (originCode) query.originCityCode = originCode
        if (destCode) query.destinationCityCode = destCode
        combos.push(query)
      })
    })
    return combos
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
      originCityCodes: [],
      originCities: regions.CityOptionsByProvince[province.code] || [],
      originCityLabel: '选择城市',
      originCityHint: '请选择城市（可多选）'
    })
    this.refresh()
  },

  onDestProvinceChange(e) {
    const index = Number(e.detail.value)
    const province = regions.ProvinceOptions[index]
    this.setData({
      destProvinceIndex: index,
      destCityCodes: [],
      destCities: regions.CityOptionsByProvince[province.code] || [],
      destCityLabel: '选择城市',
      destCityHint: '请选择城市（可多选）'
    })
    this.refresh()
  },

  // 城市多选弹层：起点 / 终点共用，未选省份时先提示选省。
  openOriginCityModal() {
    this.openCityModal('origin')
  },

  openDestCityModal() {
    this.openCityModal('dest')
  },

  openCityModal(side) {
    const provinceIndex = side === 'origin' ? this.data.originProvinceIndex : this.data.destProvinceIndex
    if (provinceIndex < 0) {
      wx.showToast({ title: '请先选择省份', icon: 'none' })
      return
    }
    const cities = side === 'origin' ? this.data.originCities : this.data.destCities
    const selectedCodes = side === 'origin' ? this.data.originCityCodes : this.data.destCityCodes
    const options = cities.map((city) => ({
      code: city.code,
      name: city.name,
      selected: selectedCodes.indexOf(city.code) >= 0
    }))
    const count = options.filter((item) => item.selected).length
    this.setData({
      cityModalVisible: true,
      cityModalSide: side,
      cityModalTitle: side === 'origin' ? '选择起点城市' : '选择终点城市',
      cityModalOptions: options,
      cityModalSelectedCount: count,
      cityModalConfirmText: count > 0 ? '确定(' + count + ')' : '确定'
    })
  },

  toggleCityOption(e) {
    const index = Number(e.currentTarget.dataset.index)
    const options = this.data.cityModalOptions.map((item, i) =>
      i === index ? { code: item.code, name: item.name, selected: !item.selected } : item
    )
    const count = options.filter((item) => item.selected).length
    this.setData({
      cityModalOptions: options,
      cityModalSelectedCount: count,
      cityModalConfirmText: count > 0 ? '确定(' + count + ')' : '确定'
    })
  },

  clearModalSelection() {
    const options = this.data.cityModalOptions.map((item) => ({
      code: item.code,
      name: item.name,
      selected: false
    }))
    this.setData({
      cityModalOptions: options,
      cityModalSelectedCount: 0,
      cityModalConfirmText: '确定'
    })
  },

  closeCityModal() {
    this.setData({
      cityModalVisible: false,
      cityModalSide: '',
      cityModalTitle: '',
      cityModalOptions: [],
      cityModalSelectedCount: 0,
      cityModalConfirmText: '确定'
    })
  },

  confirmCityModal() {
    const side = this.data.cityModalSide
    const options = this.data.cityModalOptions
    const cities = side === 'origin' ? this.data.originCities : this.data.destCities
    const codes = options.filter((item) => item.selected).map((item) => item.code)
    const patch = {
      cityModalVisible: false,
      cityModalSide: '',
      cityModalTitle: '',
      cityModalOptions: [],
      cityModalSelectedCount: 0,
      cityModalConfirmText: '确定'
    }
    const label = cityLabelOf(cities, codes)
    const hint = cityHintOf(side === 'origin' ? this.data.originProvinceIndex : this.data.destProvinceIndex, codes)
    if (side === 'origin') {
      patch.originCityCodes = codes
      patch.originCityLabel = label
      patch.originCityHint = hint
    } else {
      patch.destCityCodes = codes
      patch.destCityLabel = label
      patch.destCityHint = hint
    }
    this.setData(patch)
    this.refresh()
  },

  clearOriginFilter() {
    this.setData({
      originProvinceIndex: -1,
      originCityCodes: [],
      originCities: [],
      originCityLabel: '选择城市',
      originCityHint: '先选省份再选城市'
    })
    this.refresh()
  },

  clearDestFilter() {
    this.setData({
      destProvinceIndex: -1,
      destCityCodes: [],
      destCities: [],
      destCityLabel: '选择城市',
      destCityHint: '先选省份再选城市'
    })
    this.refresh()
  },

  // 清空起点与终点筛选，恢复全部货源列表。
  clearAllFilters() {
    this.setData({
      originProvinceIndex: -1,
      originCityCodes: [],
      originCities: [],
      originCityLabel: '选择城市',
      originCityHint: '先选省份再选城市',
      destProvinceIndex: -1,
      destCityCodes: [],
      destCities: [],
      destCityLabel: '选择城市',
      destCityHint: '先选省份再选城市'
    })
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
