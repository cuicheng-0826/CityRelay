// 货主工作台（货主端 Tab 1）：统计头部、发布入口、我的货源（全部状态）卡片、收到的报价前端聚合与快捷动作。
// 报价聚合仅调用既有按货源维度接口，不新增后端聚合端点。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')
const freightCard = require('../../utils/freight-card')

// 「我的货源」展示排序：招募中优先，其次待审核、草稿、暂停、下架、过期、已成交。
const STATUS_ORDER = { 3: 0, 2: 1, 1: 2, 4: 3, 5: 4, 6: 5, 7: 6 }

// 卡片头文案随货源状态变化：已上架（招募中）展示「自行上架」，未上架与历史货源展示对应状态。
const FREIGHT_HEAD_TEXTS = {
  1: '未上架货源（草稿）',
  2: '未上架货源（待审核）',
  3: '当前招募中货源（自行上架）',
  4: '暂停招募货源（已暂停）',
  5: '已下架货源（已下架）',
  6: '已过期货源（已过期）',
  7: '已成交货源（已成交）'
}

function sortMyFreights(items) {
  const orderOf = (status) => (STATUS_ORDER[status] != null ? STATUS_ORDER[status] : 9)
  return (items || []).slice().sort((a, b) => orderOf(a.freightStatus) - orderOf(b.freightStatus))
}

Page({
  data: {
    isLoggedIn: false,
    nickname: '货主用户',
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
    const user = token.getUser() || {}
    this.setData({
      isLoggedIn: true,
      nickname: (user.nickname || '').trim() || '货主用户'
    })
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

        const recruitFreights = sortMyFreights(items)

        const myDealsCount = deals.filter((d) => d.AsShipper === true || d.asShipper === true).length
        const stats = {
          published: freightPage.totalCount || 0,
          quotations: 0,
          deals: myDealsCount > 0 ? myDealsCount : dealPage.totalCount || 0
        }

        this.setData({
          stats,
          recruiting: recruitFreights.map((f) => this.buildRecruitCard(f, null))
        })
        return Promise.all([
          this.enrichRecruiting(recruitFreights),
          this.loadQuotationGroups(items.filter((f) => f.freightStatus === 3 || f.freightStatus === 4))
        ])
      })
      .then((result) => {
        const recruiting = result[0]
        const groups = result[1]
        const all = []
        let pending = 0
        groups.forEach((g) => {
          g.items.forEach((q) => {
            all.push(q)
            if (q.statusValue === 1 || q.statusValue === 2) pending += 1
          })
        })
        this.setData({
          recruiting,
          groupedQuotations: groups.filter((g) => g.items.length > 0),
          pendingCount: pending,
          stats: Object.assign({}, this.data.stats, { quotations: all.length }),
          viewState: recruiting.length === 0 && groups.every((g) => g.items.length === 0) ? 'empty' : 'ready'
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

  // 逐条查询货源详情，补齐区县、规格与装货时间；单条失败回退列表字段。卡片头按状态映射。
  enrichRecruiting(freights) {
    return freightCard
      .enrichFreightCards(freights, (id) => api.getFreightDetailApi(id, { silent: true }))
      .then((cards) => cards.map((card, i) => Object.assign({}, card.view, {
        headText: FREIGHT_HEAD_TEXTS[freights[i].freightStatus] || '我的货源'
      })))
  },

  // 货源卡片：路线（城市 + 区县）、规格行、期望运价与装货时间，头部括号展示实际状态。
  buildRecruitCard(freight, detail) {
    return Object.assign({}, freightCard.buildCardView(freight, detail), {
      headText: FREIGHT_HEAD_TEXTS[freight.freightStatus] || '我的货源'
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
