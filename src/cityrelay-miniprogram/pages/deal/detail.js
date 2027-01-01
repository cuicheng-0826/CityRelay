// 成交详情：快照信息、历史记录、解除申请（生效中）与解除申请撤销处理。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

Page({
  data: {
    dealId: 0,
    loading: true,
    loadError: false,
    deal: null,
    // 展示字段
    dealStatusLabel: '',
    statusValue: 0,
    dealAmountText: '',
    routeText: '',
    weightText: '',
    volumeText: '',
    quantityText: '',
    loadingTimeText: '',
    acceptedText: '',
    closeRequestText: '',
    closedText: '',
    // 历史记录
    records: [],
    // 解除申请弹层
    showCloseForm: false,
    closeReason: '',
    submitting: false
  },

  onLoad(query) {
    this.setData({ dealId: Number(query.id) || 0 })
  },

  onShow() {
    this.loadDetail()
  },

  loadDetail() {
    if (!this.data.dealId) {
      this.setData({ loading: false, loadError: true })
      return
    }

    this.setData({ loading: true, loadError: false })

    api.getDealDetailApi(this.data.dealId)
      .then((deal) => {
        this.setData({
          deal: deal,
          dealStatusLabel: enums.labelOf(enums.DealStatusLabels, deal.dealStatus),
          statusValue: deal.dealStatus,
          dealAmountText: fmt.formatAmount(deal.dealAmount, deal.currencyCode),
          routeText: regions.cityNameOf(deal.originCityCodeSnapshot) + ' → ' + regions.cityNameOf(deal.destinationCityCodeSnapshot),
          weightText: deal.weightSnapshot == null ? '-' : deal.weightSnapshot + ' 吨',
          volumeText: deal.volumeSnapshot == null ? '-' : deal.volumeSnapshot + ' 方',
          quantityText: deal.quantitySnapshot == null ? '-' : String(deal.quantitySnapshot),
          loadingTimeText: this.buildLoadingTimeText(deal),
          acceptedText: fmt.formatDateTime(deal.acceptedAt),
          closeRequestText: deal.closeRequestedAt ? fmt.formatDateTime(deal.closeRequestedAt) : '',
          closedText: deal.closedAt ? fmt.formatDateTime(deal.closedAt) : '',
          loading: false
        })
        this.loadRecords()
      })
      .catch((err) => {
        this.setData({ loading: false, loadError: true })
        if (err && err.status === 401) {
          wx.navigateTo({ url: '/pages/auth/login' })
        }
      })
  },

  buildLoadingTimeText(deal) {
    if (deal.loadingTimeTypeSnapshot === 1 && deal.loadingStartAtSnapshot) {
      return fmt.formatDate(deal.loadingStartAtSnapshot) + ' ~ ' + fmt.formatDate(deal.loadingEndAtSnapshot)
    }
    return enums.labelOf(enums.LoadingTimeTypeLabels, deal.loadingTimeTypeSnapshot)
  },

  loadRecords() {
    api.getDealRecordsApi(this.data.dealId)
      .then((records) => {
        const mapped = records.map((r) => ({
          id: r.id,
          actionLabel: enums.labelOf(RECORD_ACTION_LABELS, r.actionType),
          statusLabel: r.currentDealStatus ? enums.labelOf(enums.DealStatusLabels, r.currentDealStatus) : '',
          remark: r.remark,
          reason: r.reason,
          timeText: fmt.formatDateTime(r.createdAt)
        }))
        this.setData({ records: mapped })
      })
      .catch(() => {})
  },

  // 申请解除成交（仅生效中允许）。
  openCloseForm() {
    this.setData({ showCloseForm: true, closeReason: '' })
  },

  closeCloseForm() {
    this.setData({ showCloseForm: false })
  },

  onCloseReasonInput(e) {
    this.setData({ closeReason: e.detail.value })
  },

  submitCloseRequest() {
    if (this.data.submitting) {
      return
    }
    const reason = this.data.closeReason.trim()
    if (!reason) {
      wx.showToast({ title: '请填写解除原因', icon: 'none' })
      return
    }
    if (reason.length > 200) {
      wx.showToast({ title: '解除原因不能超过 200 字', icon: 'none' })
      return
    }

    this.setData({ submitting: true })
    api.requestDealCloseApi(this.data.dealId, { reason: reason })
      .then(() => {
        wx.showToast({ title: '解除申请已提交', icon: 'success' })
        this.setData({ showCloseForm: false })
        this.loadDetail()
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  goFreightDetail() {
    if (this.data.deal) {
      wx.navigateTo({ url: '/pages/freight/detail?id=' + this.data.deal.freightId })
    }
  },

  handleRetry() {
    this.loadDetail()
  }
})

// 成交历史动作标签（数值与后端 FreightDealActionType 一致）。
const RECORD_ACTION_LABELS = {
  1: '成交创建',
  2: '申请解除',
  3: '确认解除',
  4: '拒绝解除',
  5: '管理员取消'
}
