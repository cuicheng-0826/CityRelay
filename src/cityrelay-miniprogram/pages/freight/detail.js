// 货源详情：司机可见报价入口，货主可见报价列表与接受/还价/拒绝。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const fmt = require('../../utils/format')

Page({
  data: {
    freightId: 0,
    loading: true,
    loadError: false,
    isLoggedIn: false,
    isPublisher: false,
    freight: null,
    // 展示字段
    routeText: '',
    loadingTimeLabel: '',
    pricingTypeLabel: '',
    visibilityLabel: '',
    statusLabel: '',
    auditLabel: '',
    expectedAmountText: '',
    weightText: '',
    volumeText: '',
    quantityText: '',
    loadingTimeText: '',
    expiresText: '',
    // 成交信息（已成交时）
    deal: null,
    dealStatusLabel: '',
    dealAmountText: '',
    // 报价列表（货主视图）
    quotations: [],
    quotationsLoaded: false,
    // 司机侧
    myVehicles: [],
    driverQualification: null,
    // 报价弹层
    showQuotationForm: false,
    vehicleIndex: -1,
    quotationAmount: '',
    quotationRemark: '',
    submitting: false
  },

  onLoad(query) {
    this.setData({
      freightId: Number(query.id) || 0,
      isLoggedIn: token.isLoggedIn()
    })
  },

  onShow() {
    this.loadDetail()
  },

  loadDetail() {
    if (!this.data.freightId) {
      this.setData({ loading: false, loadError: true })
      return
    }

    this.setData({ loading: true, loadError: false })

    api.getFreightDetailApi(this.data.freightId)
      .then((freight) => {
        const user = token.getUser()
        const isPublisher = !!(user && user.userId === freight.publisherUserId)

        this.setData({
          freight,
          isPublisher,
          routeText: regions.cityNameOf(freight.originCityCode) + ' → ' + regions.cityNameOf(freight.destinationCityCode),
          loadingTimeLabel: enums.labelOf(enums.LoadingTimeTypeLabels, freight.loadingTimeType),
          pricingTypeLabel: enums.labelOf(enums.PricingTypeLabels, freight.pricingType),
          visibilityLabel: enums.labelOf(enums.VisibilityTypeLabels, freight.visibilityType),
          statusLabel: enums.labelOf(enums.FreightStatusLabels, freight.freightStatus),
          auditLabel: enums.labelOf(enums.FreightAuditStatusLabels, freight.auditStatus),
          expectedAmountText: fmt.formatAmount(freight.expectedPrice, freight.currencyCode),
          weightText: freight.weight == null ? '-' : freight.weight + ' 吨',
          volumeText: freight.volume == null ? '-' : freight.volume + ' 方',
          quantityText: freight.quantity == null ? '-' : String(freight.quantity),
          loadingTimeText: this.buildLoadingTimeText(freight),
          expiresText: freight.expiresAt ? fmt.formatDateTime(freight.expiresAt) : '-',
          loading: false
        })

        if (isPublisher) {
          this.loadQuotations()
          if (freight.freightStatus === 7) {
            this.loadDeal()
          }
        } else if (this.data.isLoggedIn) {
          // 司机视角：检查报价资格与车辆，支持报价。
          this.prepareDriverContext()
        }
      })
      .catch(() => {
        this.setData({ loading: false, loadError: true })
      })
  },

  buildLoadingTimeText(freight) {
    if (freight.loadingTimeType === 1 && freight.loadingStartAt) {
      return fmt.formatDate(freight.loadingStartAt) + ' ~ ' + fmt.formatDate(freight.loadingEndAt)
    }
    return enums.labelOf(enums.LoadingTimeTypeLabels, freight.loadingTimeType)
  },

  // ===== 司机侧 =====

  prepareDriverContext() {
    // 报价资格检查（司机档案、审核状态、证件等）。
    api.getDriverQualificationApi()
      .then((qualification) => {
        this.setData({ driverQualification: qualification })
      })
      .catch(() => {})
    // 我的车辆列表（报价需选择车辆）。
    api.getMyVehiclesApi(1)
      .then((page) => {
        this.setData({
          myVehicles: page.items.filter((v) => v.auditStatus === 3 && v.vehicleStatus === 1)
        })
      })
      .catch(() => {})
  },

  openQuotationForm() {
    const qualification = this.data.driverQualification
    if (qualification && !qualification.isQualified) {
      wx.showModal({
        title: '暂不具备报价资格',
        content: qualification.failedItems.join('；') || '请先完善司机档案与证件',
        showCancel: false
      })
      return
    }
    if (this.data.myVehicles.length === 0) {
      wx.showModal({
        title: '暂无可用车辆',
        content: '请先在我的页面提交车辆并通过审核，再进行报价。',
        confirmText: '去提交',
        success: (res) => {
          if (res.confirm) {
            wx.navigateTo({ url: '/pages/vehicle/edit' })
          }
        }
      })
      return
    }
    this.setData({ showQuotationForm: true, vehicleIndex: -1, quotationAmount: '', quotationRemark: '' })
  },

  closeQuotationForm() {
    this.setData({ showQuotationForm: false })
  },

  onVehicleChange(e) {
    this.setData({ vehicleIndex: Number(e.detail.value) })
  },

  onQuotationAmountInput(e) {
    this.setData({ quotationAmount: e.detail.value })
  },

  onQuotationRemarkInput(e) {
    this.setData({ quotationRemark: e.detail.value })
  },

  submitQuotation() {
    if (this.data.submitting) {
      return
    }
    const vehicleIndex = this.data.vehicleIndex
    const amount = Number(this.data.quotationAmount)

    if (vehicleIndex < 0) {
      wx.showToast({ title: '请选择报价车辆', icon: 'none' })
      return
    }
    if (!this.data.quotationAmount || isNaN(amount) || amount <= 0) {
      wx.showToast({ title: '请输入有效的报价金额', icon: 'none' })
      return
    }

    this.setData({ submitting: true })
    api.submitQuotationApi({
      freightId: this.data.freightId,
      vehicleId: this.data.myVehicles[vehicleIndex].id,
      quotationAmount: amount,
      quotationRemark: this.data.quotationRemark.trim() || null
    })
      .then(() => {
        wx.showToast({ title: '报价已提交', icon: 'success' })
        this.setData({ showQuotationForm: false })
        this.loadDetail()
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  // ===== 货主侧 =====

  loadQuotations() {
    api.getQuotationsByFreightApi(this.data.freightId)
      .then((list) => {
        const mapped = list.map((q) => ({
          id: q.id,
          amountText: fmt.formatAmount(q.quotationAmount, q.currencyCode),
          statusLabel: enums.labelOf(enums.QuotationStatusLabels, q.quotationStatus),
          statusValue: q.quotationStatus,
          negotiationRound: q.negotiationRound,
          vehiclePlate: q.vehiclePlateNumberSnapshot,
          vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, q.vehicleTypeSnapshot),
          remark: q.quotationRemark,
          submittedText: fmt.formatDateTime(q.submittedAt),
          isActive: q.quotationStatus === 1 || q.quotationStatus === 2
        }))
        this.setData({ quotations: mapped, quotationsLoaded: true })
      })
      .catch(() => {
        this.setData({ quotationsLoaded: true })
      })
  },

  loadDeal() {
    api.getDealByFreightApi(this.data.freightId)
      .then((deal) => {
        this.setData({
          deal,
          dealStatusLabel: enums.labelOf(enums.DealStatusLabels, deal.dealStatus),
          dealAmountText: fmt.formatAmount(deal.dealAmount, deal.currencyCode)
        })
      })
      .catch(() => {})
  },

  // 货主接受报价（即成交）。
  acceptQuotation(e) {
    const id = e.currentTarget.dataset.id
    wx.showModal({
      title: '确认接受报价',
      content: '接受后将立即形成成交，是否继续？',
      success: (res) => {
        if (!res.confirm) return
        api.acceptQuotationApi(id)
          .then(() => {
            wx.showToast({ title: '成交已达成', icon: 'success' })
            this.loadDetail()
          })
          .catch(() => {})
      }
    })
  },

  // 货主还价。
  negotiateQuotation(e) {
    const id = e.currentTarget.dataset.id
    const quotation = this.data.quotations.filter((q) => q.id === id)[0]
    if (!quotation) return

    wx.showModal({
      title: '向司机还价',
      editable: true,
      placeholderText: '请输入还价金额（元）',
      success: (res) => {
        if (!res.confirm) return
        const amount = Number(res.content)
        if (!res.content || isNaN(amount) || amount <= 0) {
          wx.showToast({ title: '请输入有效的还价金额', icon: 'none' })
          return
        }
        api.proposeNegotiationApi(id, { proposedAmount: amount })
          .then(() => {
            wx.showToast({ title: '还价已发出', icon: 'success' })
            this.loadQuotations()
          })
          .catch(() => {})
      }
    })
  },

  // 货主拒绝报价。
  rejectQuotation(e) {
    const id = e.currentTarget.dataset.id
    wx.showModal({
      title: '拒绝报价',
      editable: true,
      placeholderText: '拒绝原因（可选）',
      success: (res) => {
        if (!res.confirm) return
        api.rejectQuotationApi(id, { reason: res.content || null })
          .then(() => {
            wx.showToast({ title: '已拒绝', icon: 'success' })
            this.loadQuotations()
          })
          .catch(() => {})
      }
    })
  },

  goDealDetail() {
    if (this.data.deal) {
      wx.navigateTo({ url: '/pages/deal/detail?id=' + this.data.deal.id })
    }
  },

  handleRetry() {
    this.loadDetail()
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login?redirect=' + encodeURIComponent('/pages/freight/detail?id=' + this.data.freightId) })
  }
})
