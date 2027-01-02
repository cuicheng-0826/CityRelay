// 发布货源：四步向导（路线信息 / 货物与车型 / 运费与定价模式 / 可见性与附件）。
// 每步点击「保存并下一步」时先校验并暂存当前步骤，通过后才进入下一步；最后一步支持保存草稿与确认并自行上架。
// 货物标题默认按起点与终点城市自动生成，手动修改后不再被覆盖。
// 定价模式支持 1 固定定价 / 2 司机报价 / 3 固定价格可议价；司机报价模式不提交期望运费。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const upload = require('../../utils/upload')

const MAX_ATTACHMENTS = 3
const TOTAL_STEPS = 4
const DRAFT_KEY = 'cityrelay_publish_draft'
const DRAFT_VERSION = 1

const PRICING_TYPES = [
  { value: 1, label: '固定定价', desc: '一口价，司机按标价接单' },
  { value: 2, label: '司机报价', desc: '不设期望运费，司机自由报价' },
  { value: 3, label: '固定价格可议价', desc: '标明期望运费，司机可出价议价' }
]

const DRAFT_FIELDS = [
  'freightTitle',
  'titleEdited',
  'cargoName',
  'cargoDescription',
  'weight',
  'volume',
  'quantity',
  'originProvinceIndex',
  'originCityIndex',
  'originAddress',
  'loadingContactName',
  'loadingContactPhone',
  'destProvinceIndex',
  'destCityIndex',
  'destAddress',
  'unloadingContactName',
  'unloadingContactPhone',
  'loadingTimeTypeIndex',
  'requiredVehicleTypeIndex',
  'requiredVehicleTypeText',
  'requiredVehicleLength',
  'pricingType',
  'expectedPrice',
  'expiryDate',
  'visibilityIndex',
  'targetDriverIds'
]

const MUNICIPAL_PLACEHOLDER_NAMES = {
  '市辖区': true,
  '县': true,
  '省直辖县级行政区划': true,
  '自治区直辖县级行政区划': true
}

function shortCityName(name) {
  return String(name || '').replace(/市$/, '').trim()
}

// 城市展示名：直辖市/省直辖市的占位名称回退省级名称（如「市辖区」→「上海市」）。
function cityDisplayName(province, city) {
  if (!city) return ''
  let name = city.name
  if (MUNICIPAL_PLACEHOLDER_NAMES[name] && province) {
    name = province.name
  }
  return shortCityName(name)
}

Page({
  data: {
    isLoggedIn: false,
    submitting: false,
    // 向导
    step: 1,
    steps: [
      { key: 'route', name: '路线信息' },
      { key: 'cargo', name: '货物与车型' },
      { key: 'pricing', name: '运费与定价' },
      { key: 'visibility', name: '可见性与附件' }
    ],
    // 路线信息
    originProvinceIndex: -1,
    originCityIndex: -1,
    originCities: [],
    originAddress: '',
    loadingContactName: '',
    loadingContactPhone: '',
    destProvinceIndex: -1,
    destCityIndex: -1,
    destCities: [],
    destAddress: '',
    unloadingContactName: '',
    unloadingContactPhone: '',
    loadingTimeTypeIndex: 1, // 默认可协商
    // 货物与车型要求
    freightTitle: '',
    titleEdited: false,
    cargoName: '',
    cargoDescription: '',
    weight: '',
    volume: '',
    quantity: '',
    requiredVehicleTypeIndex: -1,
    requiredVehicleTypeText: '不限车型',
    requiredVehicleLength: '',
    // 运费与定价模式
    pricingType: 3, // 默认固定价格可议价
    pricingTypes: PRICING_TYPES,
    expectedPrice: '',
    expiryDate: '',
    // 可见性与附件
    visibilityIndex: 0,
    targetDriverIds: '',
    attachments: [],
    // 选项
    provinces: [],
    provincesRaw: [],
    loadingTimeTypes: [],
    vehicleTypes: [],
    visibilityTypes: ['公开可见', '仅指定司机可见', '公开并指定司机优先']
  },

  onLoad() {
    this.setData({
      provinces: regions.ProvinceOptions.map((item) => item.name),
      provincesRaw: regions.ProvinceOptions,
      loadingTimeTypes: [
        enums.LoadingTimeTypeLabels[1],
        enums.LoadingTimeTypeLabels[2],
        enums.LoadingTimeTypeLabels[3]
      ],
      vehicleTypes: ['不限车型'].concat(
        [1, 2, 3, 4, 5, 6, 7, 8].map((v) => enums.VehicleTypeLabels[v])
      )
    }, () => this.restoreDraft())
  },

  onShow() {
    this.setData({ isLoggedIn: token.isLoggedIn() })
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  // ===== 本地步骤草稿 =====

  persistDraft(nextStep) {
    const data = {}
    DRAFT_FIELDS.forEach((key) => { data[key] = this.data[key] })
    const step = Number(nextStep) || this.data.step
    try {
      wx.setStorageSync(DRAFT_KEY, {
        version: DRAFT_VERSION,
        step: step >= 1 && step <= TOTAL_STEPS ? step : 1,
        data
      })
    } catch (e) {
      // 本地暂存失败不阻断填写流程。
    }
  },

  restoreDraft() {
    let draft = null
    try {
      draft = wx.getStorageSync(DRAFT_KEY)
    } catch (e) {
      draft = null
    }
    if (!draft || draft.version !== DRAFT_VERSION || !draft.data) return
    const data = draft.data
    const patch = {}
    DRAFT_FIELDS.forEach((key) => {
      if (data[key] !== undefined && data[key] !== null) patch[key] = data[key]
    })
    if (patch.originProvinceIndex >= 0) {
      const province = regions.ProvinceOptions[patch.originProvinceIndex]
      patch.originCities = province ? (regions.CityOptionsByProvince[province.code] || []) : []
      if (patch.originCityIndex >= patch.originCities.length) patch.originCityIndex = -1
    }
    if (patch.destProvinceIndex >= 0) {
      const province = regions.ProvinceOptions[patch.destProvinceIndex]
      patch.destCities = province ? (regions.CityOptionsByProvince[province.code] || []) : []
      if (patch.destCityIndex >= patch.destCities.length) patch.destCityIndex = -1
    }
    if ([1, 2, 3].indexOf(patch.pricingType) < 0) patch.pricingType = 3
    const step = Number(draft.step)
    patch.step = step >= 1 && step <= TOTAL_STEPS ? step : 1
    this.setData(patch)
  },

  clearDraft() {
    try {
      wx.removeStorageSync(DRAFT_KEY)
    } catch (e) {
      // 忽略本地存储异常。
    }
  },

  // ===== 默认标题 =====

  buildDefaultTitle() {
    const originProvince = this.data.provincesRaw[this.data.originProvinceIndex]
    const origin = this.data.originCityIndex >= 0 ? this.data.originCities[this.data.originCityIndex] : null
    const destProvince = this.data.provincesRaw[this.data.destProvinceIndex]
    const dest = this.data.destCityIndex >= 0 ? this.data.destCities[this.data.destCityIndex] : null
    if (!origin || !dest) return ''
    const originName = cityDisplayName(originProvince, origin)
    const destName = cityDisplayName(destProvince, dest)
    if (!originName || !destName) return ''
    return originName + '→' + destName + ' 货运'
  },

  syncDefaultTitle() {
    if (this.data.titleEdited) return
    const title = this.buildDefaultTitle()
    if (title) this.setData({ freightTitle: title })
  },

  // ===== 输入 =====

  onTitleInput(e) {
    const value = e.detail.value
    if (!String(value).trim()) {
      // 清空标题视为放弃手改，重新按起终点生成默认标题。
      this.setData({ freightTitle: value, titleEdited: false }, () => this.syncDefaultTitle())
      return
    }
    this.setData({ freightTitle: value, titleEdited: true })
  },
  onCargoNameInput(e) { this.setData({ cargoName: e.detail.value }) },
  onDescriptionInput(e) { this.setData({ cargoDescription: e.detail.value }) },
  onWeightInput(e) { this.setData({ weight: e.detail.value }) },
  onVolumeInput(e) { this.setData({ volume: e.detail.value }) },
  onQuantityInput(e) { this.setData({ quantity: e.detail.value }) },
  onExpectedPriceInput(e) { this.setData({ expectedPrice: e.detail.value }) },
  onOriginAddressInput(e) { this.setData({ originAddress: e.detail.value }) },
  onDestAddressInput(e) { this.setData({ destAddress: e.detail.value }) },
  onLoadingContactNameInput(e) { this.setData({ loadingContactName: e.detail.value }) },
  onLoadingContactPhoneInput(e) { this.setData({ loadingContactPhone: e.detail.value }) },
  onUnloadingContactNameInput(e) { this.setData({ unloadingContactName: e.detail.value }) },
  onUnloadingContactPhoneInput(e) { this.setData({ unloadingContactPhone: e.detail.value }) },
  onRequiredVehicleLengthInput(e) { this.setData({ requiredVehicleLength: e.detail.value }) },
  onTargetDriverIdsInput(e) { this.setData({ targetDriverIds: e.detail.value }) },

  onOriginProvinceChange(e) {
    const index = Number(e.detail.value)
    this.setData({
      originProvinceIndex: index,
      originCityIndex: -1,
      originCities: regions.CityOptionsByProvince[regions.ProvinceOptions[index].code] || []
    }, () => this.syncDefaultTitle())
  },
  onOriginCityChange(e) {
    this.setData({ originCityIndex: Number(e.detail.value) }, () => this.syncDefaultTitle())
  },
  onDestProvinceChange(e) {
    const index = Number(e.detail.value)
    this.setData({
      destProvinceIndex: index,
      destCityIndex: -1,
      destCities: regions.CityOptionsByProvince[regions.ProvinceOptions[index].code] || []
    }, () => this.syncDefaultTitle())
  },
  onDestCityChange(e) {
    this.setData({ destCityIndex: Number(e.detail.value) }, () => this.syncDefaultTitle())
  },
  onLoadingTimeTypeChange(e) { this.setData({ loadingTimeTypeIndex: Number(e.detail.value) }) },
  onRequiredVehicleTypeChange(e) {
    const index = Number(e.detail.value) - 1
    this.setData({
      requiredVehicleTypeIndex: index,
      requiredVehicleTypeText: index < 0 ? '不限车型' : enums.VehicleTypeLabels[index + 1]
    })
  },
  onPricingTypeChange(e) {
    const value = Number(e.currentTarget.dataset.value)
    if (value !== 1 && value !== 2 && value !== 3) return
    this.setData({ pricingType: value })
  },
  onVisibilitySelect(e) {
    this.setData({ visibilityIndex: Number(e.currentTarget.dataset.index) })
  },
  onExpiryDateChange(e) { this.setData({ expiryDate: e.detail.value }) },

  // ===== 附件选择 =====

  chooseAttachments() {
    const remain = MAX_ATTACHMENTS - this.data.attachments.length
    if (remain <= 0) {
      wx.showToast({ title: '最多上传 ' + MAX_ATTACHMENTS + ' 张货物图片', icon: 'none' })
      return
    }
    wx.chooseMedia({
      count: remain,
      mediaType: ['image'],
      sourceType: ['album', 'camera'],
      success: (res) => {
        const picked = (res.tempFiles || []).map((f) => ({ path: f.tempFilePath }))
        this.setData({ attachments: this.data.attachments.concat(picked) })
      }
    })
  },

  removeAttachment(e) {
    const index = Number(e.currentTarget.dataset.index)
    const list = this.data.attachments.slice()
    list.splice(index, 1)
    this.setData({ attachments: list })
  },

  // ===== 步骤切换 =====

  goNext() {
    if (!this.data.isLoggedIn) {
      this.goLogin()
      return
    }
    if (this.data.step >= TOTAL_STEPS) return
    const error = this.validateStep(this.data.step)
    if (error) {
      wx.showToast({ title: error, icon: 'none' })
      return
    }
    const nextStep = this.data.step + 1
    // 先保存当前步骤，保存成功后才进入下一步。
    this.persistDraft(nextStep)
    this.setData({ step: nextStep })
    this.scrollToTop()
  },

  prevStep() {
    if (this.data.step <= 1) return
    const prev = this.data.step - 1
    this.persistDraft(prev)
    this.setData({ step: prev })
    this.scrollToTop()
  },

  scrollToTop() {
    if (typeof wx.pageScrollTo === 'function') {
      wx.pageScrollTo({ scrollTop: 0, duration: 0 })
    }
  },

  // ===== 校验与提交 =====

  validateStep(step) {
    const d = this.data
    if (step === 1) {
      if (d.originProvinceIndex < 0 || d.originCityIndex < 0) return '请选择起点省与市'
      if (d.destProvinceIndex < 0 || d.destCityIndex < 0) return '请选择终点省与市'
      return null
    }
    if (step === 2) {
      if (!d.freightTitle.trim()) return '请输入货源标题'
      if (d.freightTitle.trim().length > 50) return '货源标题不能超过 50 字'
      if (!d.cargoName.trim()) return '请输入货物名称'
      if (d.weight && (isNaN(Number(d.weight)) || Number(d.weight) <= 0)) return '重量需为大于 0 的数字'
      if (d.volume && (isNaN(Number(d.volume)) || Number(d.volume) <= 0)) return '体积需为大于 0 的数字'
      if (d.quantity && (isNaN(Number(d.quantity)) || Number(d.quantity) <= 0)) return '件数需为大于 0 的数字'
      if (d.requiredVehicleLength && (isNaN(Number(d.requiredVehicleLength)) || Number(d.requiredVehicleLength) <= 0)) {
        return '要求车长需为大于 0 的数字'
      }
      return null
    }
    if (step === 3) {
      // 司机报价模式无期望运费；固定定价与固定价格可议价必须填写期望运费。
      if (d.pricingType !== 2) {
        if (!d.expectedPrice || isNaN(Number(d.expectedPrice)) || Number(d.expectedPrice) <= 0) {
          return '请输入有效的期望运费'
        }
      }
      return null
    }
    if (step === 4) {
      if (d.visibilityIndex > 0) {
        const ids = this.parseTargetDriverIds()
        if (ids.length === 0) return '请填写至少一位指定司机档案 ID'
      }
      return null
    }
    return null
  },

  validate() {
    for (let step = 1; step <= TOTAL_STEPS; step += 1) {
      const error = this.validateStep(step)
      if (error) return { step, error }
    }
    return null
  },

  parseTargetDriverIds() {
    const parts = String(this.data.targetDriverIds || '').split(/[,，\s]+/)
    const ids = []
    parts.forEach((p) => {
      const n = Number(p)
      if (Number.isInteger(n) && n > 0 && ids.indexOf(n) < 0) ids.push(n)
    })
    return ids
  },

  buildPayload() {
    const originProvince = this.data.provincesRaw[this.data.originProvinceIndex]
    const originCity = this.data.originCities[this.data.originCityIndex]
    const destProvince = this.data.provincesRaw[this.data.destProvinceIndex]
    const destCity = this.data.destCities[this.data.destCityIndex]
    const pricingType = Number(this.data.pricingType)
    return {
      freightTitle: this.data.freightTitle.trim(),
      cargoName: this.data.cargoName.trim(),
      cargoDescription: this.data.cargoDescription.trim() || null,
      weightUnit: this.data.weight ? 1 : null,
      weight: this.data.weight ? Number(this.data.weight) : null,
      volumeUnit: this.data.volume ? 1 : null,
      volume: this.data.volume ? Number(this.data.volume) : null,
      quantityUnit: this.data.quantity ? 1 : null,
      quantity: this.data.quantity ? Number(this.data.quantity) : null,
      originProvinceCode: originProvince.code,
      originCityCode: originCity.code,
      originAddress: this.data.originAddress.trim() || null,
      loadingContactName: this.data.loadingContactName.trim() || null,
      loadingContactPhone: this.data.loadingContactPhone.trim() || null,
      destinationProvinceCode: destProvince.code,
      destinationCityCode: destCity.code,
      destinationAddress: this.data.destAddress.trim() || null,
      unloadingContactName: this.data.unloadingContactName.trim() || null,
      unloadingContactPhone: this.data.unloadingContactPhone.trim() || null,
      loadingTimeType: this.data.loadingTimeTypeIndex + 1,
      requiredVehicleType: this.data.requiredVehicleTypeIndex >= 0 ? this.data.requiredVehicleTypeIndex + 1 : null,
      requiredVehicleLength: this.data.requiredVehicleLength ? Number(this.data.requiredVehicleLength) : null,
      pricingType,
      expectedPrice: pricingType === 2 ? null : Number(this.data.expectedPrice),
      currencyCode: 'CNY',
      visibilityType: this.data.visibilityIndex + 1,
      expiresAt: this.data.expiryDate ? this.data.expiryDate + 'T23:59:59+08:00' : null
    }
  },

  submit(mode) {
    if (!this.data.isLoggedIn) {
      this.goLogin()
      return
    }
    if (this.data.submitting) return
    const invalid = this.validate()
    if (invalid) {
      if (invalid.step !== this.data.step) {
        this.setData({ step: invalid.step })
        this.scrollToTop()
      }
      wx.showToast({ title: invalid.error, icon: 'none' })
      return
    }

    this.setData({ submitting: true })
    let freightId = 0
    api.createFreightApi(this.buildPayload())
      .then((id) => {
        freightId = Number(id)
        return this.attachExtras(freightId)
      })
      .then(() => {
        if (mode !== 'publish') return null
        return api.getFreightDetailApi(freightId)
          .then((detail) => api.updateFreightStatusApi(freightId, 3, detail.rowVersion))
      })
      .then(() => {
        wx.showToast({
          title: mode === 'publish' ? '已发布并自行上架' : '草稿已保存',
          icon: 'success'
        })
        this.clearDraft()
        this.resetForm()
        setTimeout(() => wx.redirectTo({ url: '/pages/shipper/home' }), 1000)
      })
      .catch((err) => {
        // 货源已创建但后续附加操作失败时给出明确提示，避免重复创建。
        if (freightId > 0) {
          wx.showModal({
            title: '货源已创建',
            content: '部分附加操作（附件 / 指定司机 / 自行上架）未完成，可在「我的货源」中继续处理。',
            showCancel: false
          })
        }
      })
      .then(() => this.setData({ submitting: false }))
  },

  // 附件上传（分类 4 货源图片）与指定司机名单（均依赖新建后的 freightId）。
  attachExtras(freightId) {
    const tasks = []
    this.data.attachments.forEach((att, index) => {
      tasks.push(
        upload.uploadFile(att.path, 4)
          .then((file) => api.addFreightAttachmentApi(freightId, {
            fileId: Number(file.id),
            attachmentType: 1,
            sortOrder: index
          }))
      )
    })
    if (this.data.visibilityIndex > 0) {
      this.parseTargetDriverIds().forEach((driverId) => {
        tasks.push(api.addFreightTargetApi(freightId, driverId))
      })
    }
    return Promise.all(tasks)
  },

  handleSaveDraft() {
    this.submit('draft')
  },

  handleSubmit() {
    this.submit('publish')
  },

  resetForm() {
    this.setData({
      step: 1,
      originProvinceIndex: -1,
      originCityIndex: -1,
      originCities: [],
      originAddress: '',
      loadingContactName: '',
      loadingContactPhone: '',
      destProvinceIndex: -1,
      destCityIndex: -1,
      destCities: [],
      destAddress: '',
      unloadingContactName: '',
      unloadingContactPhone: '',
      loadingTimeTypeIndex: 1,
      freightTitle: '',
      titleEdited: false,
      cargoName: '',
      cargoDescription: '',
      weight: '',
      volume: '',
      quantity: '',
      requiredVehicleTypeIndex: -1,
      requiredVehicleTypeText: '不限车型',
      requiredVehicleLength: '',
      pricingType: 3,
      expectedPrice: '',
      expiryDate: '',
      visibilityIndex: 0,
      targetDriverIds: '',
      attachments: []
    })
  }
})
