// 展示格式化工具。

// 金额（元，两位小数）。空值显示「面议」。
function formatAmount(value, currencyCode) {
  if (value == null) {
    return '面议'
  }
  var symbol = currencyCode === 'CNY' ? '¥' : currencyCode || ''
  return symbol + Number(value).toFixed(2)
}

// 时间：yyyy-MM-dd HH:mm。
function formatDateTime(value) {
  if (!value) {
    return '-'
  }
  var d = new Date(value.replace ? value.replace(/-/g, '/') : value)
  if (isNaN(d.getTime())) {
    return value
  }
  return (
    d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()) +
    ' ' + pad(d.getHours()) + ':' + pad(d.getMinutes())
  )
}

// 时间：yyyy-MM-dd。
function formatDate(value) {
  if (!value) {
    return '-'
  }
  var d = new Date(value.replace ? value.replace(/-/g, '/') : value)
  if (isNaN(d.getTime())) {
    return value
  }
  return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate())
}

// 地区编码展示：编码值本身即面向用户的行政区划码，拼接起止即可。
function formatRoute(originProvinceCode, originCityCode, destProvinceCode, destCityCode) {
  return (originProvinceCode || '-') + ' ' + (originCityCode || '') +
    ' → ' + (destProvinceCode || '-') + ' ' + (destCityCode || '')
}

function pad(n) {
  return n < 10 ? '0' + n : '' + n
}

module.exports = {
  formatAmount,
  formatDateTime,
  formatDate,
  formatRoute,
  pad
}
