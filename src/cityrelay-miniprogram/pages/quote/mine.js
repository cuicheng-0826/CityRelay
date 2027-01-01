// 我的报价（司机端 Tab 2）：本人全部司机档案报价，状态筛选与议价动作矩阵。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const MAX_PAGES = 10

const FILTERS = [
  { key: 0, label: '全部' },
  { key: 1, label: '待货主确认' },
  { key: 2, label: '议价中' },
  { key: 3, label: '已接受' },
  { key: 4, label: '已拒绝' },
  { key: 5, label: '已撤回' },
  { key: 7, label: '已成交' }
]

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading', // loading / ready / empty / error / unauthenticated
    filters: FILTERS,
    activeFilter: 0,
    allItems: [],
    items: [],
    totalCount: 0,
    // 金额弹层
    showAmountForm: false,
    amountMode: 'modify', // modify / counter
    targetId: 0,
    amountValue: '',
    amountRemark: '',
    submitting: false
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
      return
    }
    this.setData({ isLoggedIn: true })
    const tabbar = this.selectComponent('#tabbar')
    if (tabbar) tabbar.refresh()
    this.loadAll()
  },

  onPullDownRefresh() {
    if (!token.isLoggedIn()) {
      wx.stopPullDownRefresh()
      return
    }
    this.loadAll().then(() => wx.stopPullDownRefresh())
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  loadAll() {
    this.setData({ viewState: 'loading' })
    const fetchPage = (pageIndex, acc) => {
      return api.getMyQuotationsApi(pageIndex)
        .then((page) => {
          const merged = acc.concat((page.items || []).map((item) => this.mapItem(item)))
          const hasMore = page.totalCount > merged.length && pageIndex < MAX_PAGES
          if (hasMore) {
            return fetchPage(pageIndex + 1, merged)
          }
          this.setData({
            allItems: merged,
            totalCount: page.totalCount,
            viewState: merged.length === 0 ? 'empty' : 'ready'
          })
          this.applyFilter()
        })
    }
    return fetchPage(1, [])
      .catch((err) => {
        if (err && err.status === 401) {
          this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
          return
        }
        this.setData({ viewState: 'error' })
      })
  },

  mapItem(item) {
    const status = item.quotationStatus
    const active = status === 1 || status === 2
    const lastAction = item.latestRecordActionType
    // 最新历史动作 3 = 货主发起议价；4 = 司机提出新金额；1/2 = 司机提交/修改。
    const shipperProposed = lastAction === 3
    const waitingShipper = status === 1 || (status === 2 && !shipperProposed)

    let hint = ''
    if (status === 2 && shipperProposed) {
      hint = '货主还价：' + fmt.formatAmount(item.latestRecordAmount, item.currencyCode) + '，等待您确认'
    } else if (status === 2) {
      hint = '您已提出新金额，等待货主确认'
    } else if (status === 1) {
      hint = '等待货主确认报价'
    }

    return {
      id: item.id,
      quotationNo: item.quotationNo,
      freightId: item.freightId,
      freightTitle: item.freightTitle,
      route: regions.cityNameOf(item.originCityCode) + ' → ' + regions.cityNameOf(item.destinationCityCode),
      expectedText: fmt.formatAmount(item.expectedPrice, item.currencyCode),
      freightStatusLabel: enums.labelOf(enums.FreightStatusLabels, item.freightStatus),
      amountText: fmt.formatAmount(item.quotationAmount, item.currencyCode),
      statusLabel: enums.labelOf(enums.QuotationStatusLabels, status),
      statusValue: status,
      negotiationRound: item.negotiationRound,
      vehiclePlate: item.vehiclePlateNumberSnapshot,
      submittedText: fmt.formatDateTime(item.submittedAt),
      hint: hint,
      // 动作矩阵对齐 QuotationRules 与议价归属。
      canModify: active && status === 1,
      canAcceptProposal: active && status === 2 && shipperProposed,
      canCounterOffer: active && status === 2 && shipperProposed,
      canWithdraw: active,
      waitingShipper: waitingShipper,
      canViewDeal: status === 3 || status === 7
    }
  },

  onFilterTap(e) {
    this.setData({ activeFilter: Number(e.currentTarget.dataset.key) })
    this.applyFilter()
  },

  applyFilter() {
    const key = this.data.activeFilter
    const items = key === 0
      ? this.data.allItems
      : this.data.allItems.filter((item) => item.statusValue === key)
    this.setData({ items: items })
  },

  openAmountForm(e) {
    const mode = e.currentTarget.dataset.mode
    const id = Number(e.currentTarget.dataset.id)
    this.setData({
      showAmountForm: true,
      amountMode: mode,
      targetId: id,
      amountValue: '',
      amountRemark: ''
    })
  },

  closeAmountForm() {
    this.setData({ showAmountForm: false })
  },

  onAmountInput(e) {
    this.setData({ amountValue: e.detail.value })
  },

  onAmountRemarkInput(e) {
    this.setData({ amountRemark: e.detail.value })
  },

  submitAmount() {
    if (this.data.submitting) return
    const amount = Number(this.data.amountValue)
    if (!this.data.amountValue || isNaN(amount) || amount <= 0) {
      wx.showToast({ title: '请输入有效的报价金额', icon: 'none' })
      return
    }
    this.setData({ submitting: true })
    const data = {
      proposedAmount: amount,
      remark: this.data.amountRemark.trim() || null
    }
    // 待货主确认走「修改报价金额」，议价中走「提出新金额」。
    const task = this.data.amountMode === 'modify'
      ? api.modifyQuotationAmountApi(this.data.targetId, {
        quotationAmount: amount,
        remark: data.remark
      })
      : api.counterOfferQuotationApi(this.data.targetId, data)

    task.then(() => {
      wx.showToast({ title: this.data.amountMode === 'modify' ? '报价已修改' : '还价已提交', icon: 'success' })
      this.setData({ showAmountForm: false })
      this.loadAll()
    })
      .catch(() => {})
      .then(() => this.setData({ submitting: false }))
  },

  acceptProposal(e) {
    const id = Number(e.currentTarget.dataset.id)
    wx.showModal({
      title: '接受货主出价',
      content: '接受后报价金额将更新为货主出价，并回到「待货主确认」，等待货主最终确认成交。是否继续？',
      success: (res) => {
        if (!res.confirm) return
        api.acceptShipperProposalApi(id)
          .then(() => {
            wx.showToast({ title: '已接受货主出价', icon: 'success' })
            this.loadAll()
          })
          .catch(() => {})
      }
    })
  },

  withdraw(e) {
    const id = Number(e.currentTarget.dataset.id)
    wx.showModal({
      title: '撤回报价',
      content: '撤回后该报价不可恢复，是否继续？',
      success: (res) => {
        if (!res.confirm) return
        api.withdrawQuotationApi(id)
          .then(() => {
            wx.showToast({ title: '报价已撤回', icon: 'success' })
            this.loadAll()
          })
          .catch(() => {})
      }
    })
  },

  goFreightDetail(e) {
    wx.navigateTo({ url: '/pages/freight/detail?id=' + e.currentTarget.dataset.id })
  },

  goDealDetail(e) {
    const item = this.data.items.filter((x) => x.id === Number(e.currentTarget.dataset.id))[0]
    if (!item) return
    api.getDealByFreightApi(item.freightId)
      .then((deal) => {
        if (deal && deal.id) {
          wx.navigateTo({ url: '/pages/deal/detail?id=' + deal.id })
        } else {
          wx.showToast({ title: '暂无成交记录', icon: 'none' })
        }
      })
      .catch(() => {})
  },

  handleRetry() {
    this.loadAll()
  }
})
