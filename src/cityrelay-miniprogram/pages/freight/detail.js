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
    attachments: [],
    targets: [],
    operatingId: 0,
    // 司机侧
    myVehicles: [],
    driverQualification: null,
    driverQuotation: null,
    driverHistory: [],
    driverDeal: null,
    driverDealStatusLabel: '',
    driverDealAmountText: '',
    // 报价弹层
    showQuotationForm: false,
    vehicleIndex: -1,
    quotationAmount: '',
    quotationRemark: '',
    // 司机金额弹层（修改报价 / 再次议价）
    showAmountForm: false,
    amountMode: 'modify',
    amountTargetId: 0,
    amountValue: '',
    amountRemark: '',
    // 货主议价弹层
    showNegotiateForm: false,
    negotiateId: 0,
    negotiateAmount: '',
    negotiateRemark: '',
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

    // 浏览详情接口：发布人任意状态可见完整信息，司机仅可见招募中且审核通过的脱敏数据；
    // 本人接口仅覆盖发布人自身货源，司机从大厅/报价/成交进入时必然 404。
    api.getFreightBrowseDetailApi(this.data.freightId)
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
          this.loadFreightExtras()
          if (freight.freightStatus === 7) {
            this.loadDeal()
          }
        } else if (this.data.isLoggedIn) {
          // 司机视角：资格/车辆检查、当前报价与议价时间线、成交达成卡片。
          this.prepareDriverContext()
          this.loadDriverQuotation()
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

  // 弹层内容点击占位：拦截冒泡，避免遮罩关闭。
  noop() {},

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

  // 司机视角：加载我的当前报价、议价时间线与成交达成卡片。
  loadDriverQuotation() {
    return api.getQuotationsByFreightApi(this.data.freightId)
      .then((list) => {
        const q = (list && list.length)
          ? list.slice().sort((a, b) => String(b.submittedAt || '').localeCompare(String(a.submittedAt || '')))[0]
          : null

        if (!q) {
          this.setData({
            driverQuotation: null,
            driverHistory: [],
            driverDeal: null
          })
          return
        }

        let quotationStatus = q.quotationStatus
        return api.getQuotationHistoryApi(q.id)
          .then((history) => {
            const sorted = (history || []).slice().sort((a, b) =>
              (a.sequenceNumber || 0) - (b.sequenceNumber || 0)
            )
            const last = sorted.length ? sorted[sorted.length - 1] : null
            const shipperProposed = !!(last && last.actionType === 3)
            const status = quotationStatus
            const active = status === 1 || status === 2

            let hint = ''
            if (status === 2 && shipperProposed) {
              hint = '货主还价：' + fmt.formatAmount(last.currentAmount, q.currencyCode) + '，等待您确认'
            } else if (status === 2) {
              hint = '您已提出新金额，等待货主确认'
            } else if (status === 1) {
              hint = '等待货主确认报价'
            }

            this.setData({
              driverQuotation: {
                id: q.id,
                amountText: fmt.formatAmount(q.quotationAmount, q.currencyCode),
                statusValue: status,
                statusLabel: enums.labelOf(enums.QuotationStatusLabels, status),
                negotiationRound: q.negotiationRound,
                vehiclePlate: q.vehiclePlateNumberSnapshot,
                submittedText: fmt.formatDateTime(q.submittedAt),
                hint: hint,
                canModify: active && status === 1,
                canAcceptProposal: active && status === 2 && shipperProposed,
                canCounterOffer: active && status === 2 && shipperProposed,
                canWithdraw: active
              },
              driverHistory: sorted.map((r) => ({
                id: r.id,
                actionLabel: enums.labelOf(enums.QuotationActionTypeLabels, r.actionType),
                amountText: fmt.formatAmount(r.currentAmount, q.currencyCode),
                operatorLabel: r.operatorType === 2 ? '货主' : r.operatorType === 1 ? '司机'
                  : r.operatorType === 4 ? '平台' : '系统',
                timeText: fmt.formatDateTime(r.createdAt)
              }))
            })
          })
          .catch(() => {
            this.setData({ driverHistory: [] })
          })
          .then(() => {
            if (quotationStatus === 3 || quotationStatus === 7 || this.data.freight.freightStatus === 7) {
              this.loadDriverDeal()
            }
          })
      })
      .catch(() => {
        this.setData({ driverQuotation: null, driverHistory: [], driverDeal: null })
      })
  },

  loadDriverDeal() {
    api.getDealByFreightApi(this.data.freightId)
      .then((deal) => {
        if (!deal || !deal.id) return
        this.setData({
          driverDeal: deal,
          driverDealStatusLabel: enums.labelOf(enums.DealStatusLabels, deal.dealStatus),
          driverDealAmountText: fmt.formatAmount(deal.dealAmount, deal.currencyCode)
        })
      })
      .catch(() => {})
  },

  openDriverAmountForm(e) {
    this.setData({
      showAmountForm: true,
      amountMode: e.currentTarget.dataset.mode,
      amountTargetId: Number(e.currentTarget.dataset.id),
      amountValue: '',
      amountRemark: ''
    })
  },

  closeDriverAmountForm() {
    this.setData({ showAmountForm: false })
  },

  onDriverAmountInput(e) {
    this.setData({ amountValue: e.detail.value })
  },

  onDriverAmountRemarkInput(e) {
    this.setData({ amountRemark: e.detail.value })
  },

  submitDriverAmount() {
    if (this.data.submitting) return
    const amount = Number(this.data.amountValue)
    if (!this.data.amountValue || isNaN(amount) || amount <= 0) {
      wx.showToast({ title: '请输入有效的金额', icon: 'none' })
      return
    }
    this.setData({ submitting: true })
    const remark = this.data.amountRemark.trim() || null
    const task = this.data.amountMode === 'modify'
      ? api.modifyQuotationAmountApi(this.data.amountTargetId, {
        quotationAmount: amount,
        remark: remark
      })
      : api.counterOfferQuotationApi(this.data.amountTargetId, {
        proposedAmount: amount,
        remark: remark
      })

    task.then(() => {
      wx.showToast({ title: this.data.amountMode === 'modify' ? '报价已修改' : '还价已提交', icon: 'success' })
      this.setData({ showAmountForm: false })
      this.loadDriverQuotation()
    })
      .catch(() => {})
      .then(() => this.setData({ submitting: false }))
  },

  acceptDriverProposal(e) {
    const id = Number(e.currentTarget.dataset.id)
    wx.showModal({
      title: '接受货主出价',
      content: '接受后报价金额将更新为货主出价，并回到「待货主确认」，等待货主最终确认成交。是否继续？',
      success: (res) => {
        if (!res.confirm) return
        api.acceptShipperProposalApi(id)
          .then(() => {
            wx.showToast({ title: '已接受货主出价', icon: 'success' })
            this.loadDriverQuotation()
          })
          .catch(() => {})
      }
    })
  },

  withdrawDriverQuotation(e) {
    const id = Number(e.currentTarget.dataset.id)
    wx.showModal({
      title: '撤回报价',
      content: '撤回后该报价不可恢复，是否继续？',
      success: (res) => {
        if (!res.confirm) return
        api.withdrawQuotationApi(id)
          .then(() => {
            wx.showToast({ title: '报价已撤回', icon: 'success' })
            this.loadDriverQuotation()
          })
          .catch(() => {})
      }
    })
  },

  // ===== 货主侧 =====

  // 货主视角：附件与指定司机名单（仅既有接口，不新增后端能力）。
  loadFreightExtras() {
    api.getFreightAttachmentsApi(this.data.freightId)
      .then((list) => {
        this.setData({
          attachments: (list || []).map((a) => ({
            id: a.id,
            typeLabel: enums.labelOf(enums.FreightAttachmentTypeLabels, a.attachmentType),
            fileName: a.originalFileName,
            fileSize: a.fileSize
          }))
        })
      })
      .catch(() => {})
    api.getFreightTargetsApi(this.data.freightId)
      .then((list) => {
        this.setData({
          targets: (list || []).map((t) => ({
            id: t.id,
            driverName: t.targetDriverName || ('司机档案 #' + t.targetDriverId),
            driverId: t.targetDriverId
          }))
        })
      })
      .catch(() => {})
  },

  loadQuotations() {
    api.getQuotationsByFreightApi(this.data.freightId)
      .then((list) => {
        const mapped = (list || []).map((q) => {
          const status = q.quotationStatus
          const active = q.isActive === true || status === 1 || status === 2
          return {
            id: q.id,
            amountText: fmt.formatAmount(q.quotationAmount, q.currencyCode),
            statusLabel: enums.labelOf(enums.QuotationStatusLabels, status),
            statusValue: status,
            negotiationRound: q.negotiationRound,
            vehiclePlate: q.vehiclePlateNumberSnapshot,
            vehicleTypeLabel: enums.labelOf(enums.VehicleTypeLabels, q.vehicleTypeSnapshot),
            remark: q.quotationRemark,
            submittedText: fmt.formatDateTime(q.submittedAt),
            isActive: active,
            waitingDriver: false,
            stateText: '',
            // 后端规则：待货主确认可发起议价；议价中仅接受/拒绝（司机侧才可还价）。
            canAccept: active && (status === 1 || status === 2),
            canNegotiate: active && status === 1,
            canReject: active && (status === 1 || status === 2)
          }
        })
        this.setData({ quotations: mapped, quotationsLoaded: true })

        // 议价中报价需结合最新历史判断出价归属（ActionType 3 = 货主发起议价）。
        const negotiating = mapped.filter((q) => q.statusValue === 2)
        return Promise.all(negotiating.map((q) => {
          return api.getQuotationHistoryApi(q.id)
            .then((history) => {
              const last = this.latestQuotationRecord(history)
              const patch = {}
              if (last && last.actionType === 3) {
                patch.waitingDriver = true
                patch.stateText = '货主已出价，等待司机确认'
                patch.canAccept = false
                patch.canReject = false
              } else if (last) {
                patch.stateText = '司机已还价：' + enums.labelOf(enums.QuotationActionTypeLabels, last.actionType)
              }
              this.patchQuotation(q.id, patch)
            })
            .catch(() => {})
        }))
      })
      .catch(() => {
        this.setData({ quotationsLoaded: true })
      })
  },

  latestQuotationRecord(history) {
    if (!history || !history.length) return null
    return history.slice().sort((a, b) => {
      const seq = (b.sequenceNumber || 0) - (a.sequenceNumber || 0)
      if (seq !== 0) return seq
      return String(b.createdAt || '').localeCompare(String(a.createdAt || ''))
    })[0]
  },

  patchQuotation(id, patch) {
    const list = this.data.quotations.map((q) => (q.id === id ? Object.assign({}, q, patch) : q))
    this.setData({ quotations: list })
  },

  // 货主底部货源操作：暂停招募（3→4）/ 下架（3、4→5）。
  operateFreight(e) {
    const target = Number(e.currentTarget.dataset.target)
    const freight = this.data.freight
    if (!freight) return
    const actionText = target === 4 ? '暂停招募' : '下架'
    wx.showModal({
      title: '确认' + actionText,
      content: '确定要将「' + freight.freightTitle + '」' + actionText + '吗？',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ operatingId: freight.id })
        api.updateFreightStatusApi(freight.id, target, freight.rowVersion)
          .then(() => {
            wx.showToast({ title: actionText + '成功', icon: 'success' })
            this.loadDetail()
          })
          .catch(() => {})
          .then(() => this.setData({ operatingId: 0 }))
      }
    })
  },

  onShareAppMessage() {
    const freight = this.data.freight
    return {
      title: freight ? freight.freightTitle : '城际物流货源',
      path: '/pages/freight/detail?id=' + this.data.freightId
    }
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

  // 货主发起议价（自定义出价弹层）。
  negotiateQuotation(e) {
    const id = e.currentTarget.dataset.id
    const quotation = this.data.quotations.filter((q) => q.id === id)[0]
    if (!quotation) return
    this.setData({ showNegotiateForm: true, negotiateId: id, negotiateAmount: '', negotiateRemark: '' })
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
        this.loadQuotations()
      })
      .catch(() => {})
      .then(() => this.setData({ submitting: false }))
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
