// 领域枚举与中文标签（数值与后端 CityRelay.Domain.Enums 保持一致）。
// 仅包含小程序端用到的枚举。

const FreightStatus = { Draft: 1, PendingAudit: 2, Recruiting: 3, Paused: 4, Offline: 5, Expired: 6, Dealed: 7 }
const FreightStatusLabels = { 1: '草稿', 2: '待审核', 3: '招募中', 4: '已暂停', 5: '已下架', 6: '已过期', 7: '已成交' }

const FreightAuditStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4 }
const FreightAuditStatusLabels = { 1: '未提交', 2: '待审核', 3: '审核通过', 4: '已拒绝' }

const LoadingTimeType = { SpecifiedRange: 1, Negotiable: 2, AsSoonAsPossible: 3 }
const LoadingTimeTypeLabels = { 1: '指定时间段', 2: '可协商', 3: '尽快装货' }

const PricingType = { Fixed: 1, DriverQuotation: 2, FixedNegotiable: 3 }
const PricingTypeLabels = { 1: '固定价格', 2: '司机报价', 3: '固定价格可议价' }

const VisibilityType = { Public: 1, AssignedDriversOnly: 2, PublicWithAssignedDriversPriority: 3 }
const VisibilityTypeLabels = { 1: '公开可见', 2: '仅指定司机可见', 3: '公开并指定司机优先' }

const QuotationStatus = { PendingShipperConfirmation: 1, Negotiating: 2, Accepted: 3, Rejected: 4, Withdrawn: 5, Invalidated: 6, Dealed: 7 }
const QuotationStatusLabels = { 1: '待货主确认', 2: '议价中', 3: '已接受', 4: '已拒绝', 5: '已撤回', 6: '已失效', 7: '已成交' }

// 报价历史动作类型（1/2/4 为司机方出价，3 为货主方出价）。
const QuotationActionTypeLabels = {
  1: '司机提交报价',
  2: '司机修改报价',
  3: '货主发起议价',
  4: '司机提出新金额',
  5: '货主接受报价',
  6: '货主拒绝报价',
  7: '司机撤回报价',
  8: '系统使报价失效',
  9: '系统完成成交',
  10: '司机接受货主议价'
}

const FreightAttachmentType = { CargoImage: 1, OtherAttachment: 2 }
const FreightAttachmentTypeLabels = { 1: '货物图片', 2: '其他资料' }

const DealStatus = { Active: 1, ClosePending: 2, Cancelled: 3, Closed: 4 }
const DealStatusLabels = { 1: '生效中', 2: '解除待确认', 3: '已取消', 4: '已关闭' }

const DriverAuditStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4 }
const DriverAuditStatusLabels = { 1: '未提交', 2: '待审核', 3: '已通过', 4: '已拒绝' }

const VehicleAuditStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4 }
const VehicleAuditStatusLabels = { 1: '未提交', 2: '待审核', 3: '已通过', 4: '已拒绝' }

const VehicleType = { Flatbed: 1, HighSided: 2, Van: 3, Fence: 4, DumpTruck: 5, Refrigerated: 6, Tractor: 7, Other: 8 }
const VehicleTypeLabels = { 1: '平板车', 2: '高栏车', 3: '厢式车', 4: '栅栏车', 5: '自卸车', 6: '冷藏车', 7: '牵引车', 8: '其他' }

const VehicleLengthLabels = { 1: '4.2米', 2: '5.2米', 3: '6.8米', 4: '7.7米', 5: '9.6米', 6: '13米', 7: '17.5米' }

const DriverCertificateType = { IdentityCard: 1, DrivingLicense: 2, QualificationCertificate: 3 }
const DriverCertificateTypeLabels = { 1: '身份证', 2: '驾驶证', 3: '从业资格证' }

const DriverCertificateStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4, Expired: 5 }
const DriverCertificateStatusLabels = { 1: '未提交', 2: '待审核', 3: '已通过', 4: '已拒绝', 5: '已过期' }

const VehicleCertificateType = {
  MotorVehicleRegistrationCertificate: 1,
  VehicleLicense: 2,
  RoadTransportCertificate: 3,
  InsuranceCertificate: 4
}
const VehicleCertificateTypeLabels = { 1: '机动车登记证书', 2: '行驶证', 3: '道路运输证', 4: '保险凭证' }

const VehicleCertificateStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4, Expired: 5 }
const VehicleCertificateStatusLabels = { 1: '未提交', 2: '待审核', 3: '已通过', 4: '已拒绝', 5: '已过期' }

const FileCategoryLabels = { 1: '用户头像', 2: '司机证件', 3: '车辆证件', 4: '货源图片', 5: '货源其他资料' }
const FileStatusLabels = { 1: '正常', 2: '已删除', 3: '存储异常' }

function labelOf(labels, value) {
  return labels[value] || String(value == null ? '-' : value)
}

module.exports = {
  FreightStatus,
  FreightStatusLabels,
  FreightAuditStatus,
  FreightAuditStatusLabels,
  LoadingTimeType,
  LoadingTimeTypeLabels,
  PricingType,
  PricingTypeLabels,
  VisibilityType,
  VisibilityTypeLabels,
  QuotationStatus,
  QuotationStatusLabels,
  QuotationActionTypeLabels,
  FreightAttachmentType,
  FreightAttachmentTypeLabels,
  DealStatus,
  DealStatusLabels,
  DriverAuditStatus,
  DriverAuditStatusLabels,
  VehicleAuditStatus,
  VehicleAuditStatusLabels,
  VehicleType,
  VehicleTypeLabels,
  VehicleLengthLabels,
  DriverCertificateType,
  DriverCertificateTypeLabels,
  DriverCertificateStatus,
  DriverCertificateStatusLabels,
  VehicleCertificateType,
  VehicleCertificateTypeLabels,
  VehicleCertificateStatus,
  VehicleCertificateStatusLabels,
  FileCategoryLabels,
  FileStatusLabels,
  labelOf
}
