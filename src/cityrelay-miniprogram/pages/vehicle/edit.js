// 车辆新增 / 编辑。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')

Page({
  data: {
    vehicleId: 0,
    loading: false,
    plateNumber: '',
    typeIndex: 0,
    types: [],
    lengthIndex: -1,
    lengths: [],
    lengthsRaw: [],
    loadWeight: '',
    submitting: false
  },

  onLoad(query) {
    const lengthsRaw = [1, 2, 3, 4, 5, 6, 7]
    this.setData({
      vehicleId: Number(query.id) || 0,
      types: [
        enums.VehicleTypeLabels[1],
        enums.VehicleTypeLabels[2],
        enums.VehicleTypeLabels[3],
        enums.VehicleTypeLabels[4],
        enums.VehicleTypeLabels[5],
        enums.VehicleTypeLabels[6],
        enums.VehicleTypeLabels[7],
        enums.VehicleTypeLabels[8]
      ],
      lengths: lengthsRaw.map((code) => enums.VehicleLengthLabels[code]),
      lengthsRaw: lengthsRaw
    })

    if (this.data.vehicleId) {
      this.loadVehicle()
    }
  },

  loadVehicle() {
    this.setData({ loading: true })
    api.getVehicleDetailApi(this.data.vehicleId)
      .then((v) => {
        const lengthIndex = v.vehicleLength ? this.data.lengthsRaw.indexOf(v.vehicleLength) : -1
        this.setData({
          plateNumber: v.plateNumber,
          typeIndex: v.vehicleType - 1,
          lengthIndex: lengthIndex,
          loadWeight: v.loadWeight == null ? '' : String(v.loadWeight),
          loading: false
        })
      })
      .catch(() => {
        wx.showToast({ title: '车辆加载失败', icon: 'none' })
        this.setData({ loading: false })
      })
  },

  onPlateInput(e) { this.setData({ plateNumber: e.detail.value }) },
  onTypeChange(e) { this.setData({ typeIndex: Number(e.detail.value) }) },
  onLengthChange(e) { this.setData({ lengthIndex: Number(e.detail.value) }) },
  onLoadWeightInput(e) { this.setData({ loadWeight: e.detail.value }) },

  handleSubmit() {
    if (this.data.submitting) {
      return
    }
    const plate = this.data.plateNumber.trim().toUpperCase()
    if (!/^[京津沪渝冀豫云辽黑湘皖鲁新苏浙赣鄂桂甘晋蒙陕吉闽贵粤青藏川宁琼使领][A-HJ-NP-Z][A-HJ-NP-Z0-9]{4,5}[A-HJ-NP-Z0-9挂学警港澳]$/.test(plate)) {
      wx.showToast({ title: '请输入正确的车牌号', icon: 'none' })
      return
    }
    if (this.data.loadWeight && (isNaN(Number(this.data.loadWeight)) || Number(this.data.loadWeight) <= 0)) {
      wx.showToast({ title: '载重需为大于 0 的数字', icon: 'none' })
      return
    }

    const payload = {
      plateNumber: plate,
      vehicleType: this.data.typeIndex + 1,
      vehicleLength: this.data.lengthIndex >= 0 ? this.data.lengthsRaw[this.data.lengthIndex] : null,
      loadWeight: this.data.loadWeight ? Number(this.data.loadWeight) : null
    }

    this.setData({ submitting: true })

    const finish = () => {
      wx.showToast({ title: '提交成功', icon: 'success' })
      setTimeout(() => wx.navigateBack(), 1000)
    }

    if (this.data.vehicleId) {
      api.getVehicleDetailApi(this.data.vehicleId)
        .then((v) => {
          return api.updateVehicleApi(this.data.vehicleId, Object.assign(payload, { rowVersion: v.rowVersion }))
        })
        .then(finish)
        .catch(() => {})
        .then(() => this.setData({ submitting: false }))
    } else {
      api.createVehicleApi(payload)
        .then(finish)
        .catch(() => {})
        .then(() => this.setData({ submitting: false }))
    }
  }
})
