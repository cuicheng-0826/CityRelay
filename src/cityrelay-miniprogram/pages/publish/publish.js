// 发布货源（分组表单：路线信息 / 货物与车型要求 / 运费与备注 / 可见性与附件）。
// 定价模式后端无「固定可议价 / 自由竞价 / 一口价」字段，固定 pricingType=3（固定价格可议价）以期望运费降级呈现。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const regions = require('../../utils/regions')
const upload = require('../../utils/upload')

const MAX_ATTACHMENTS = 3

Page({
  data: {
    isLoggedIn: false,
    submitting: false,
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
    cargoName: '',
    cargoDescription: '',
    weight: '',
    volume: '',
    quantity: '',
    requiredVehicleTypeIndex: -1,
    requiredVehicleTypeText: '不限车型',
    requiredVehicleLength: '',
    // 运费与备注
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
    })
  },
  onOriginCityChange(e) { this.setData({ originCityIndex: Number(e.detail.value) }) },
  onDestProvinceChange(e) {
    const index = Number(e.detail.value)
    this.setData({
      destProvinceIndex: index,
      destCityIndex: -1,
      destCities: regions.CityOptionsByProvince[regions.ProvinceOptions[index].code] || []
    })
  },
  onDestCityChange(e) { this.setData({ destCityIndex: Number(e.detail.value) }) },
  onLoadingTimeTypeChange(e) { this.setData({ loadingTimeTypeIndex: Number(e.detail.value) }) },
  onRequiredVehicleTypeChange(e) {
    const index = Number(e.detail.value) - 1
    this.setData({
      requiredVehicleTypeIndex: index,
      requiredVehicleTypeText: index < 0 ? '不限车型' : enums.VehicleTypeLabels[index + 1]
    })
  },
  onVisibilityChange(e) {
    this.setData({ visibilityIndex: Number(e.detail.value) })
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

  // ===== 校验与提交 =====

  validate() {
    if (!this.data.freightTitle.trim()) return '请输入货源标题'
    if (this.data.freightTitle.trim().length > 50) return '货源标题不能超过 50 字'
    if (!this.data.cargoName.trim()) return '请输入货物名称'
    if (this.data.originProvinceIndex < 0 || this.data.originCityIndex < 0) return '请选择起点省与市'
    if (this.data.destProvinceIndex < 0 || this.data.destCityIndex < 0) return '请选择终点省与市'
    if (this.data.weight && (isNaN(Number(this.data.weight)) || Number(this.data.weight) <= 0)) return '重量需为大于 0 的数字'
    if (this.data.volume && (isNaN(Number(this.data.volume)) || Number(this.data.volume) <= 0)) return '体积需为大于 0 的数字'
    if (this.data.quantity && (isNaN(Number(this.data.quantity)) || Number(this.data.quantity) <= 0)) return '件数需为大于 0 的数字'
    if (!this.data.expectedPrice || isNaN(Number(this.data.expectedPrice)) || Number(this.data.expectedPrice) <= 0) {
      return '请输入有效的期望运费'
    }
    if (this.data.requiredVehicleLength && (isNaN(Number(this.data.requiredVehicleLength)) || Number(this.data.requiredVehicleLength) <= 0)) {
      return '要求车长需为大于 0 的数字'
    }
    if (this.data.visibilityIndex > 0) {
      const ids = this.parseTargetDriverIds()
      if (ids.length === 0) return '请填写至少一位指定司机档案 ID'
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
      pricingType: 3, // 固定价格可议价（可议价降级口径）
      expectedPrice: Number(this.data.expectedPrice),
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
    const error = this.validate()
    if (error) {
      wx.showToast({ title: error, icon: 'none' })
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
      freightTitle: '',
      cargoName: '',
      cargoDescription: '',
      weight: '',
      volume: '',
      quantity: '',
      expectedPrice: '',
      expiryDate: '',
      originAddress: '',
      destAddress: '',
      loadingContactName: '',
      loadingContactPhone: '',
      unloadingContactName: '',
      unloadingContactPhone: '',
      requiredVehicleLength: '',
      requiredVehicleTypeIndex: -1,
      requiredVehicleTypeText: '不限车型',
      visibilityIndex: 0,
      targetDriverIds: '',
      attachments: []
    })
  }
})
