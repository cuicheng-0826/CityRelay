// 货源卡片展示格式化：货主工作台「招募中货源」与「我的货源」列表共用。
// 路线（城市 + 区县）、规格行、期望运价（简短定价方式）与装货时间口径保持一致。
const enums = require('./enums')
const regions = require('./regions')
const fmt = require('./format')

// 卡片底部空间有限，定价方式使用简短口径（与设计图一致）。
const PRICING_SHORT_LABELS = { 1: '固定价格', 2: '司机报价', 3: '固定可议价' }

// 运价卡片格式：千分位、整数不带小数；空值显示「面议」。
function formatCardAmount(value, currencyCode) {
  if (value == null) return '面议'
  const num = Number(value)
  if (isNaN(num)) return String(value)
  const symbol = !currencyCode || currencyCode === 'CNY' ? '¥' : currencyCode
  const fixed = num % 1 === 0 ? String(num) : num.toFixed(2)
  const parts = fixed.split('.')
  parts[0] = parts[0].replace(/\B(?=(\d{3})+(?!\d))/g, ',')
  return symbol + parts.join('.')
}

// 装货时间：有开始时间时显示「今日/明日 HH:mm」或「M月D日 HH:mm」，否则回退装货时间类型标签。
function buildLoadingText(freight) {
  const value = freight && freight.loadingStartAt
  const m = value ? String(value).match(/^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2}))?/) : null
  if (m) {
    const d = new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]), Number(m[4] || 0), Number(m[5] || 0))
    const now = new Date()
    const today = new Date(now.getFullYear(), now.getMonth(), now.getDate())
    const target = new Date(d.getFullYear(), d.getMonth(), d.getDate())
    const dayDiff = Math.round((target - today) / 86400000)
    const hm = fmt.pad(d.getHours()) + ':' + fmt.pad(d.getMinutes())
    if (dayDiff === 0) return '今日 ' + hm
    if (dayDiff === 1) return '明日 ' + hm
    return (d.getMonth() + 1) + '月' + d.getDate() + '日 ' + hm
  }
  return enums.labelOf(enums.LoadingTimeTypeLabels, freight && freight.loadingTimeType)
}

// 规格行：货物名称 · 重量 · 体积 · 需车长车型，空项省略。
function buildSpecText(freight) {
  const d = freight || {}
  const specParts = []
  if (d.cargoName) specParts.push(d.cargoName)
  if (d.weight != null) {
    specParts.push(String(d.weight) + (Number(d.weightUnit) === 2 ? '千克' : '吨'))
  }
  if (d.volume != null) {
    specParts.push(String(d.volume) + (Number(d.volumeUnit) === 2 ? '升' : '立方'))
  }
  const vehicleTypeLabel = d.requiredVehicleType
    ? enums.labelOf(enums.VehicleTypeLabels, d.requiredVehicleType)
    : ''
  if (d.requiredVehicleLength != null || vehicleTypeLabel) {
    specParts.push(
      '需' +
      (d.requiredVehicleLength != null ? String(d.requiredVehicleLength) + '米' : '') +
      (vehicleTypeLabel || '货车')
    )
  }
  return specParts.join(' · ')
}

// 卡片公共字段：详情优先，缺省回退列表项字段。
function buildCardView(freight, detail) {
  const d = detail || freight
  const originCity = regions.cityNameOf(d.originCityCode)
  const destCity = regions.cityNameOf(d.destinationCityCode)
  const originDistrict = (d.originDistrictCode || '').trim()
  const destDistrict = (d.destinationDistrictCode || '').trim()
  const pricingLabel = d.pricingType
    ? PRICING_SHORT_LABELS[d.pricingType] || enums.labelOf(enums.PricingTypeLabels, d.pricingType)
    : ''
  const amountText = formatCardAmount(d.expectedPrice, d.currencyCode)
  const pricingText = d.expectedPrice != null && pricingLabel ? '（' + pricingLabel + '）' : ''

  return {
    id: freight.id,
    originText: originDistrict ? originCity + ' ' + originDistrict : originCity,
    destText: destDistrict ? destCity + ' ' + destDistrict : destCity,
    specText: buildSpecText(d),
    amountText,
    pricingText,
    loadingText: buildLoadingText(d)
  }
}

// 逐条静默查询详情补全区县、规格与装货时间；单条失败回退列表字段，不抛出异常。
// getDetail(freightId) 返回 Promise<detail>；返回与入参顺序一致的 [{ view, rowVersion }]。
function enrichFreightCards(freights, getDetail) {
  if (!freights || !freights.length) return Promise.resolve([])
  return Promise.all(freights.map((freight) => {
    return getDetail(freight.id)
      .then((detail) => ({
        view: buildCardView(freight, detail),
        rowVersion: detail && detail.rowVersion != null ? detail.rowVersion : null
      }))
      .catch(() => ({
        view: buildCardView(freight, null),
        rowVersion: null
      }))
  }))
}

module.exports = {
  PRICING_SHORT_LABELS,
  formatCardAmount,
  buildLoadingText,
  buildSpecText,
  buildCardView,
  enrichFreightCards
}
