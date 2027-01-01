// 货主工作台（货主端 Tab 1）：统计头部、发布入口、招募中货源、收到的报价前端聚合与快捷动作。
// 报价聚合仅调用既有按货源维度接口，不新增后端聚合端点。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading', // loading / ready / empty / error / unauthenticated
    activeTab: 'freights', // freights / quotations
    stats: { published: 0, quotations: 0, deals: 0 },
    recruiting: [],
    groupedQuotations: [],
    pendingCount: 0,
    operatingId: 0,
    showNegotiateForm: false,
    negotiateId: 0,
    negotiateAmount: '',
    negotiateRemark: '',
    submitting: false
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

  goPublish() {
    wx.navigateTo({ url: '/pages/publish/publish' })
  },

  goMyFreights() {
    wx.redirectTo({ url: '/pages/freight/mine' })
  },

  goDeals() {
    wx.redirectTo({ url: '/pages/deal/mine' })
  },

  goFreightDetail(e) {
    wx.navigateTo({ url: '/pages/freight/detail?id=' + e.currentTarget.dataset.id })
  },

  switchTab(e) {
    this.setData({ activeTab: e.currentTarget.dataset.tab })
  },

  refresh() {
    this.setData({ viewState: 'loading' })
    return Promise.all([api.getMyFreightsApi(1), api.getMyDealsApi(1)])
      .then((result) => {
        const freightPage = result[0]
        const dealPage = result[1]
        const items = freightPage.items || []
        const deals = dealPage.items || []

        const recruiting = items
          .filter((f) => f.freightStatus === 3)
          .map((f) => ({
            id: f.id,
            freightNo: f.freightNo,
            title: f.freightTitle,
            cargoName: f.cargoName,
            route: regions.cityNameOf(f.originCityCode) + ' → ' + regions.cityNameOf(f.destinationCityCode),
            amountText: fmt.formatAmount(f.expectedPrice, f.currencyCode),
            visibilityLabel: enums.labelOf(enums.VisibilityTypeLabels, f.visibilityType),
            loadingTimeLabel: enums.labelOf(enums.LoadingTimeTypeLabels, f.loadingTimeType)
          }))

        const myDealsCount = deals.filter((d) => d.AsShipper === true || d.asShipper === true).length
        const stats = {
          published: freightPage.totalCount || 0,
          quotations: 0,
          deals: myDealsCount > 0 ? myDealsCount : dealPage.totalCount || 0
        }

        this.setData({ stats, recruiting })
        return this.loadQuotationGroups(items.filter((f) => f.freightStatus === 3 || f.freightStatus === 4))
      })
      .then((groups) => {
        const all = []
        let pending = 0
        groups.forEach((g) => {
          g.items.forEach((q) => {
            all.push(q)
            if (q.statusValue === 1 || q.statusValue === 2) pending += 1
          })
        })
        this.setData({
          groupedQuotations: groups.filter((g) => g.items.length > 0),
          pendingCount: pending,
          stats: Object.assign({}, this.data.stats, { quotations: all.length }),
          viewState: this.data.recruiting.length === 0 && groups.every((g) => g.items.length === 0) ? 'empty' : 'ready'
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

  // 按本人活跃货源逐货源拉取报价，合并为按货源分组的列表。
  loadQuotationGroups(freights) {
    if (!freights.length) {
      return Promise.resolve([])
    }
    return Promise.all(freights.map((freight) => {
      return api.getQuotationsByFreightApi(freight.id)
        .then((list) => {
          const items = (list || []).map((q) => this.decorateQuotation(q, freight))
          return {
            freightId: freight.id,
            freightTitle: freight.freightTitle,
            route: regions.cityNameOf(freight.originCityCode) + ' → ' + regions.cityNameOf(freight.destinationCityCode),
            items: items
          }
        })
        .catch(() => ({
          freightId: freight.id,
          freightTitle: freight.freightTitle,
          route: regions.cityNameOf(freight.originCityCode) + ' → ' + regions.cityNameOf(freight.destinationCityCode),
          items: []
        }))
    })).then((groups) => {
      // 仅对「议价中」报价查询历史，判断最新出价归属（货主出价后等待司机确认）。
      const negotiating = []
      groups.forEach((g) => {
        g.items.forEach((q) => {
          if (q.statusValue === 2) negotiating.push(q)
        })
      })
      return Promise.all(negotiating.map((q) => {
        return api.getQuotationHistoryApi(q.id)
          .then((history) => {
            const last = this.latestHistory(history)
            if (last && last.actionType === 3) {
              q.waitingDriver = true
              q.stateText = '已出价，等待司机确认'
              q.canAccept = false
              q.canReject = false
            } else {
              q.stateText = '司机已还价，待确认'
            }
            return q
          })
          .catch(() => q)
      })).then(() => groups)
    })
  },

  latestHistory(history) {
    if (!history || !history.length) return null
    return history.slice().sort((a, b) => {
      const seq = (b.sequenceNumber || 0) - (a.sequenceNumber || 0)
      if (seq !== 0) return seq
      return String(b.createdAt || '').localeCompare(String(a.createdAt || ''))
    })[0]
  },

  decorateQuotation(q, freight) {
    const status = q.quotationStatus
    const active = q.isActive === true || status === 1 || status === 2
    return {
      id: q.id,
      freightId: freight.id,
      freightTitle: freight.freightTitle,
      route: regions.cityNameOf(freight.originCityCode) + ' → ' + regions.cityNameOf(freight.destinationCityCode),
      amountText: fmt.formatAmount(q.quotationAmount, q.currencyCode),
      statusValue: status,
      statusLabel: enums.labelOf(enums.QuotationStatusLabels, status),
      vehiclePlate: q.vehiclePlateNumberSnapshot,
      vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, q.vehicleTypeSnapshot),
      remark: q.quotationRemark,
      submittedText: fmt.formatDateTime(q.submittedAt),
      waitingDriver: false,
      stateText: '',
      // 后端规则：待货主确认可发起议价；议价中仅接受/拒绝（司机侧才可还价）。
      canAccept: active && (status === 1 || status === 2),
      canNegotiate: active && status === 1,
      canReject: active && (status === 1 || status === 2)
    }
  },

  // ===== 快捷报价动作 =====

  acceptQuotation(e) {
    const id = e.currentTarget.dataset.id
    wx.showModal({
      title: '确认接受报价',
      content: '接受后将立即形成成交，是否继续？',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ operatingId: id })
        api.acceptQuotationApi(id)
          .then(() => {
            wx.showToast({ title: '成交已达成', icon: 'success' })
            this.refresh()
          })
          .catch(() => {})
          .then(() => this.setData({ operatingId: 0 }))
      }
    })
  },

  openNegotiateForm(e) {
    this.setData({
      showNegotiateForm: true,
      negotiateId: e.currentTarget.dataset.id,
      negotiateAmount: '',
      negotiateRemark: ''
    })
  },

  closeNegotiateForm() {
    this.setData({ showNegotiateForm: false })
  },

  onNegotiateAmountInput(e) {
    this.setData({ negotiateAmount: e.detail.value })
  },

  onNegotiateRemarkInput(e) {
    this.setData({ negotiateRemark: e.detail.value })
  },

  submitNegotiate() {
    if (this.data.submitting) return
    const amount = Number(this.data.negotiateAmount)
    if (!this.data.negotiateAmount || isNaN(amount) || amount <= 0) {
      wx.showToast({ title: '请输入有效的议价金额', icon: 'none' })
      return
    }
    this.setData({ submitting: true })
    api.proposeNegotiationApi(this.data.negotiateId, {
      proposedAmount: amount,
      remark: this.data.negotiateRemark.trim() || null
    })
      .then(() => {
        wx.showToast({ title: '议价已发出', icon: 'success' })
        this.setData({ showNegotiateForm: false })
        this.refresh()
      })
      .catch(() => {})
      .then(() => this.setData({ submitting: false }))
  },

  rejectQuotation(e) {
    const id = e.currentTarget.dataset.id
    wx.showModal({
      title: '拒绝报价',
      editable: true,
      placeholderText: '拒绝原因（可选）',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ operatingId: id })
        api.rejectQuotationApi(id, { reason: res.content || null })
          .then(() => {
            wx.showToast({ title: '已拒绝', icon: 'success' })
            this.refresh()
          })
          .catch(() => {})
          .then(() => this.setData({ operatingId: 0 }))
      }
    })
  },

  handleRetry() {
    this.refresh()
  }
})
