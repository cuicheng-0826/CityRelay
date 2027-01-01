// 发布货源（TabBar 页，货主）。
// 表单字段与校验口径对齐后端 FreightFormModel；首期仅支持公开发布。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')

Page({
  data: {
    isLoggedIn: false,
    submitting: false,
    // 表单
    freightTitle: '',
    cargoName: '',
    cargoDescription: '',
    weight: '',
    volume: '',
    quantity: '',
    originProvinceIndex: -1,
    originCityIndex: -1,
    originCities: [],
    destProvinceIndex: -1,
    destCityIndex: -1,
    destCities: [],
    loadingTimeTypeIndex: 1, // 默认可协商
    pricingTypeIndex: 1, // 默认司机报价
    expectedPrice: '',
    expiryDate: '',
    provinces: [],
    provincesRaw: [],
    loadingTimeTypes: [],
    pricingTypes: []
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
      pricingTypes: [
        enums.PricingTypeLabels[1],
        enums.PricingTypeLabels[2],
        enums.PricingTypeLabels[3]
      ]
    })
  },

  onShow() {
    this.setData({ isLoggedIn: token.isLoggedIn() })
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  // ===== 输入 =====

  onTitleInput(e) { this.setData({ freightTitle: e.detail.value }) },
  onCargoNameInput(e) { this.setData({ cargoName: e.detail.value }) },
  onDescriptionInput(e) { this.setData({ cargoDescription: e.detail.value }) },
  onWeightInput(e) { this.setData({ weight: e.detail.value }) },
  onVolumeInput(e) { this.setData({ volume: e.detail.value }) },
  onQuantityInput(e) { this.setData({ quantity: e.detail.value }) },
  onExpectedPriceInput(e) { this.setData({ expectedPrice: e.detail.value }) },

  onOriginProvinceChange(e) {
    const index = Number(e.detail.value)
    this.setData({
      originProvinceIndex: index,
      originCityIndex: -1,
      originCities: regions.CityOptionsByProvince[regions.ProvinceOptions[index].code] || []
    })
  },

  onOriginCityChange(e) {
    this.setData({ originCityIndex: Number(e.detail.value) })
  },

  onDestProvinceChange(e) {
    const index = Number(e.detail.value)
    this.setData({
      destProvinceIndex: index,
      destCityIndex: -1,
      destCities: regions.CityOptionsByProvince[regions.ProvinceOptions[index].code] || []
    })
  },

  onDestCityChange(e) {
    this.setData({ destCityIndex: Number(e.detail.value) })
  },

  onLoadingTimeTypeChange(e) {
    this.setData({ loadingTimeTypeIndex: Number(e.detail.value) })
  },

  onPricingTypeChange(e) {
    this.setData({ pricingTypeIndex: Number(e.detail.value) })
  },

  onExpectedPriceChange() {
    // 价格输入占位，保持结构一致。
  },

  onExpiryDateChange(e) {
    this.setData({ expiryDate: e.detail.value })
  },

  // ===== 提交 =====

  validate() {
    if (!this.data.freightTitle.trim()) {
      return '请输入货源标题'
    }
    if (this.data.freightTitle.trim().length > 50) {
      return '货源标题不能超过 50 字'
    }
    if (!this.data.cargoName.trim()) {
      return '请输入货物名称'
    }
    if (this.data.originProvinceIndex < 0 || this.data.originCityIndex < 0) {
      return '请选择起点省与市'
    }
    if (this.data.destProvinceIndex < 0 || this.data.destCityIndex < 0) {
      return '请选择终点省与市'
    }
    if (this.data.weight && (isNaN(Number(this.data.weight)) || Number(this.data.weight) <= 0)) {
      return '重量需为大于 0 的数字'
    }
    if (this.data.volume && (isNaN(Number(this.data.volume)) || Number(this.data.volume) <= 0)) {
      return '体积需为大于 0 的数字'
    }
    if (this.data.quantity && (isNaN(Number(this.data.quantity)) || Number(this.data.quantity) <= 0)) {
      return '件数需为大于 0 的整数'
    }
    // 定价类型为固定价（1/3）时必须填写期望价格。
    const pricingTypeValue = this.data.pricingTypeIndex + 1
    if (pricingTypeValue !== 2 && (!this.data.expectedPrice || isNaN(Number(this.data.expectedPrice)) || Number(this.data.expectedPrice) <= 0)) {
      return '一口价货源需填写有效的期望价格'
    }
    return null
  },

  handleSubmit() {
    if (!this.data.isLoggedIn) {
      this.goLogin()
      return
    }
    if (this.data.submitting) {
      return
    }

    const error = this.validate()
    if (error) {
      wx.showToast({ title: error, icon: 'none' })
      return
    }

    const originProvince = this.data.provincesRaw[this.data.originProvinceIndex]
    const originCity = this.data.originCities[this.data.originCityIndex]
    const destProvince = this.data.provincesRaw[this.data.destProvinceIndex]
    const destCity = this.data.destCities[this.data.destCityIndex]

    const payload = {
      freightTitle: this.data.freightTitle.trim(),
      cargoName: this.data.cargoName.trim(),
      cargoDescription: this.data.cargoDescription.trim() || null,
      weightUnit: this.data.weight ? 1 : null,
      weight: this.data.weight ? Number(this.data.weight) : null,
      volumeUnit: this.data.volume ? 1 : null,
      volume: this.data.volume ? Number(this.data.volume) : null,
      quantity: this.data.quantity ? Number(this.data.quantity) : null,
      originProvinceCode: originProvince.code,
      originCityCode: originCity.code,
      destinationProvinceCode: destProvince.code,
      destinationCityCode: destCity.code,
      loadingTimeType: this.data.loadingTimeTypeIndex + 1,
      pricingType: this.data.pricingTypeIndex + 1,
      expectedPrice: this.data.expectedPrice ? Number(this.data.expectedPrice) : null,
      currencyCode: 'CNY',
      visibilityType: 1,
      expiresAt: this.data.expiryDate ? this.data.expiryDate + 'T23:59:59+08:00' : null
    }

    this.setData({ submitting: true })
    api.createFreightApi(payload)
      .then(() => {
        wx.showToast({ title: '发布成功，等待审核', icon: 'success' })
        this.resetForm()
        setTimeout(() => wx.redirectTo({ url: '/pages/profile/profile' }), 1200)
      })
      .catch(() => {})
      .then(() => {
        this.setData({ submitting: false })
      })
  },

  resetForm() {
    this.setData({
      freightTitle: '',
      cargoName: '',
      cargoDescription: '',
      weight: '',
      volume: '',
      quantity: '',
      expectedPrice: '',
      expiryDate: ''
    })
  }
})
