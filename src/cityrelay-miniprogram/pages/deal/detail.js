// 成交详情单据化：成交横幅、固化快照、撮合流程时间线、解除申请原因多选映射。
// 后端成交详情不含明文联系方式与装卸地址解密端点，电话一键拨打按降级处理（不展示）。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

const CLOSE_REASON_OPTIONS = [
  '司机电话未接通无法对接',
  '双方行程变更取消发货',
  '货物与描述不一致',
  '其他原因'
]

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
    vehicleTypeLabel: '',
    vehicleLengthText: '',
    requiredVehicleTypeLabel: '',
    acceptedText: '',
    closeRequestText: '',
    closedText: '',
    // 撮合流程时间线（按创建时间正序）
    records: [],
    // 解除申请弹层
    showCloseForm: false,
    closeReasonOptions: [],
    closeRemark: '',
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
          vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, deal.vehicleTypeSnapshot),
          vehicleLengthText: deal.vehicleLengthSnapshot == null ? '-' : deal.vehicleLengthSnapshot + ' 米',
          requiredVehicleTypeLabel: deal.requiredVehicleTypeSnapshot
            ? enums.labelOf(enums.VehicleTypeLabels, deal.requiredVehicleTypeSnapshot)
            : '不限',
          acceptedText: fmt.formatDateTime(deal.acceptedAt),
          closeRequestText: deal.closeRequestedAt ? fmt.formatDateTime(deal.closeRequestedAt) : '',
          closedText: deal.closedAt ? fmt.formatDateTime(deal.closedAt) : '',
          loading: false
        })
        this.loadRecords()
      })
      .catch((err) => {
        this.setData({ loading: false, loadError: true })
        if (err && err.status === 401 && !token.isLoggedIn()) {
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
        const mapped = (records || []).map((r) => ({
          id: r.id,
          actionLabel: enums.labelOf(RECORD_ACTION_LABELS, r.actionType),
          statusLabel: r.currentDealStatus ? enums.labelOf(enums.DealStatusLabels, r.currentDealStatus) : '',
          remark: r.remark,
          reason: r.reason,
          timeText: fmt.formatDateTime(r.createdAt)
        })).sort((a, b) => String(a.timeText).localeCompare(String(b.timeText)))
        this.setData({ records: mapped })
      })
      .catch(() => {})
  },

  // ===== 解除申请表单（原因多选映射为文本） =====

  openCloseForm() {
    this.setData({
      showCloseForm: true,
      closeReasonOptions: CLOSE_REASON_OPTIONS.map((text) => ({ text, checked: false })),
      closeRemark: ''
    })
  },

  closeCloseForm() {
    this.setData({ showCloseForm: false })
  },

  // 弹层内容点击占位：拦截冒泡，避免遮罩关闭。
  noop() {},

  toggleCloseReason(e) {
    const index = Number(e.currentTarget.dataset.index)
    const options = this.data.closeReasonOptions.slice()
    options[index].checked = !options[index].checked
    this.setData({ closeReasonOptions: options })
  },

  onCloseRemarkInput(e) {
    this.setData({ closeRemark: e.detail.value })
  },

  submitCloseRequest() {
    if (this.data.submitting) return
    const selected = this.data.closeReasonOptions.filter((o) => o.checked).map((o) => o.text)
    if (selected.length === 0) {
      wx.showToast({ title: '请至少选择一项解除原因', icon: 'none' })
      return
    }
    const reason = selected.join('；')
    const remark = this.data.closeRemark.trim()
    if (reason.length > 500) {
      wx.showToast({ title: '解除原因不能超过 500 字', icon: 'none' })
      return
    }
    if (remark.length > 500) {
      wx.showToast({ title: '详细说明不能超过 500 字', icon: 'none' })
      return
    }

    wx.showModal({
      title: '确认提交解除申请',
      content: '提交后进入待确认状态或按平台规则自动确认，是否继续？',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ submitting: true })
        api.requestDealCloseApi(this.data.dealId, { reason, remark: remark || null })
          .then(() => {
            wx.showToast({ title: '解除申请已提交', icon: 'success' })
            this.setData({ showCloseForm: false })
            this.loadDetail()
          })
          .catch(() => {})
          .then(() => this.setData({ submitting: false }))
      }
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
