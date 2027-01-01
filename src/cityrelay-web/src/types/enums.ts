// 领域枚举（数值与后端 CityRelay.Domain.Enums 保持一致）。
// 后端 JSON 直接输出枚举数值，前端统一通过 labelOf 映射中文标签。

export const UserStatus = { Normal: 1, Disabled: 2, Cancelled: 3 } as const
export const UserStatusLabels: Record<number, string> = { 1: '正常', 2: '禁用', 3: '已注销' }

export const DriverStatus = { Normal: 1, Disabled: 2, Cancelled: 3 } as const
export const DriverStatusLabels: Record<number, string> = { 1: '正常', 2: '禁用', 3: '已注销' }

export const DriverAuditStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4 } as const
export const DriverAuditStatusLabels: Record<number, string> = {
  1: '未提交',
  2: '待审核',
  3: '已通过',
  4: '已拒绝'
}

export const DriverCertificateType = {
  IdentityCard: 1,
  DrivingLicense: 2,
  QualificationCertificate: 3
} as const
export const DriverCertificateTypeLabels: Record<number, string> = {
  1: '身份证',
  2: '驾驶证',
  3: '从业资格证'
}

export const DriverCertificateStatus = {
  NotSubmitted: 1,
  Pending: 2,
  Approved: 3,
  Rejected: 4,
  Expired: 5
} as const
export const DriverCertificateStatusLabels: Record<number, string> = {
  1: '未提交',
  2: '待审核',
  3: '已通过',
  4: '已拒绝',
  5: '已过期'
}

export const VehicleType = {
  Flatbed: 1,
  HighSided: 2,
  Van: 3,
  Fence: 4,
  DumpTruck: 5,
  Refrigerated: 6,
  Tractor: 7,
  Other: 8
} as const
export const VehicleTypeLabels: Record<number, string> = {
  1: '平板车',
  2: '高栏车',
  3: '厢式车',
  4: '栅栏车',
  5: '自卸车',
  6: '冷藏车',
  7: '牵引车',
  8: '其他'
}

export const VehicleStatus = { Normal: 1, Disabled: 2, Cancelled: 3 } as const
export const VehicleStatusLabels: Record<number, string> = { 1: '正常', 2: '禁用', 3: '已注销' }

export const VehicleAuditStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4 } as const
export const VehicleAuditStatusLabels: Record<number, string> = {
  1: '未提交',
  2: '待审核',
  3: '已通过',
  4: '已拒绝'
}

export const VehicleCertificateType = {
  MotorVehicleRegistrationCertificate: 1,
  VehicleLicense: 2,
  RoadTransportCertificate: 3,
  InsuranceCertificate: 4
} as const
export const VehicleCertificateTypeLabels: Record<number, string> = {
  1: '机动车登记证书',
  2: '行驶证',
  3: '道路运输证',
  4: '保险凭证'
}

export const VehicleCertificateStatus = {
  NotSubmitted: 1,
  Pending: 2,
  Approved: 3,
  Rejected: 4,
  Expired: 5
} as const
export const VehicleCertificateStatusLabels: Record<number, string> = {
  1: '未提交',
  2: '待审核',
  3: '已通过',
  4: '已拒绝',
  5: '已过期'
}

export const FileCategory = {
  UserAvatar: 1,
  DriverCertificate: 2,
  VehicleCertificate: 3,
  FreightImage: 4,
  FreightAttachment: 5
} as const
export const FileCategoryLabels: Record<number, string> = {
  1: '用户头像',
  2: '司机证件',
  3: '车辆证件',
  4: '货源图片',
  5: '货源附件'
}
// 可上传分类（6—9 为保留未开放分类，前端不提供上传入口）。
export const UploadableFileCategories = [1, 2, 3, 4, 5]

export const FileStatus = { Active: 1, Deleted: 2, StorageError: 3 } as const
export const FileStatusLabels: Record<number, string> = {
  1: '正常',
  2: '已删除',
  3: '存储异常'
}

export const FreightLoadingTimeType = {
  SpecifiedRange: 1,
  Negotiable: 2,
  AsSoonAsPossible: 3
} as const
export const FreightLoadingTimeTypeLabels: Record<number, string> = {
  1: '指定时间段',
  2: '可协商',
  3: '尽快装货'
}

export const FreightPricingType = { Fixed: 1, DriverQuotation: 2, FixedNegotiable: 3 } as const
export const FreightPricingTypeLabels: Record<number, string> = {
  1: '固定价格',
  2: '司机报价',
  3: '固定价格可议价'
}

export const FreightVisibilityType = {
  Public: 1,
  AssignedDriversOnly: 2,
  PublicWithAssignedDriversPriority: 3
} as const
export const FreightVisibilityTypeLabels: Record<number, string> = {
  1: '公开可见',
  2: '仅指定司机可见',
  3: '公开并指定司机优先'
}

export const FreightStatus = {
  Draft: 1,
  PendingAudit: 2,
  Recruiting: 3,
  Paused: 4,
  Offline: 5,
  Expired: 6,
  Dealed: 7
} as const
export const FreightStatusLabels: Record<number, string> = {
  1: '草稿',
  2: '待审核',
  3: '招募中',
  4: '已暂停',
  5: '已下架',
  6: '已过期',
  7: '已成交'
}

export const FreightAuditStatus = { NotSubmitted: 1, Pending: 2, Approved: 3, Rejected: 4 } as const
export const FreightAuditStatusLabels: Record<number, string> = {
  1: '未提交',
  2: '待审核',
  3: '已通过',
  4: '已拒绝'
}

export const FreightAttachmentType = { CargoImage: 1, OtherAttachment: 2 } as const
export const FreightAttachmentTypeLabels: Record<number, string> = {
  1: '货物图片',
  2: '其他附件'
}

export const QuotationStatus = {
  PendingShipperConfirmation: 1,
  Negotiating: 2,
  Accepted: 3,
  Rejected: 4,
  Withdrawn: 5,
  Invalidated: 6,
  Dealed: 7
} as const
export const QuotationStatusLabels: Record<number, string> = {
  1: '待货主确认',
  2: '议价中',
  3: '已接受',
  4: '已拒绝',
  5: '已撤回',
  6: '已失效',
  7: '已成交'
}

export const QuotationActionType = {
  DriverSubmitted: 1,
  DriverModified: 2,
  ShipperNegotiationProposed: 3,
  DriverCounterOffered: 4,
  ShipperAccepted: 5,
  ShipperRejected: 6,
  DriverWithdrawn: 7,
  SystemInvalidated: 8,
  SystemDealCompleted: 9,
  DriverAcceptedShipperProposal: 10
} as const
export const QuotationActionTypeLabels: Record<number, string> = {
  1: '司机提交报价',
  2: '司机修改报价',
  3: '货主发起议价',
  4: '司机还价',
  5: '货主接受报价',
  6: '货主拒绝报价',
  7: '司机撤回报价',
  8: '系统失效报价',
  9: '系统成交',
  10: '司机接受货主议价'
}

export const FreightDealStatus = { Active: 1, CancellationPending: 2, Cancelled: 3, Closed: 4 } as const
export const FreightDealStatusLabels: Record<number, string> = {
  1: '生效中',
  2: '解除待确认',
  3: '已取消',
  4: '已关闭'
}

export const FreightDealActionType = {
  DealCreated: 1,
  CloseRequested: 2,
  CloseConfirmed: 3,
  CloseRejected: 4,
  AdminCancelled: 5
} as const
export const FreightDealActionTypeLabels: Record<number, string> = {
  1: '成交创建',
  2: '申请解除',
  3: '确认解除',
  4: '拒绝解除',
  5: '管理员取消'
}

export const AuditActionType = { Submitted: 1, Approved: 2, Rejected: 3, Resubmitted: 4 } as const
export const AuditActionTypeLabels: Record<number, string> = {
  1: '提交',
  2: '通过',
  3: '拒绝',
  4: '重新提交'
}

export const AuditOperatorType = { NormalUser: 1, PlatformAdmin: 2, System: 3 } as const
export const AuditOperatorTypeLabels: Record<number, string> = {
  1: '普通用户',
  2: '平台后台管理员',
  3: '系统'
}

export const OperatorType = { Driver: 1, Shipper: 2, System: 3, PlatformAdmin: 4 } as const
export const OperatorTypeLabels: Record<number, string> = {
  1: '司机',
  2: '货主',
  3: '系统',
  4: '平台后台管理员'
}

/** 后台角色状态（对应后端 BackendRoleStatus）。 */
export const BackendRoleStatus = { Disabled: 0, Enabled: 1 } as const
export const BackendRoleStatusLabels: Record<number, string> = {
  0: '禁用',
  1: '启用'
}

/** 审计日志操作结果（对应后端 AuditActionResult）。 */
export const AuditActionResult = { Success: 1, Failure: 2 } as const
export const AuditActionResultLabels: Record<number, string> = {
  1: '成功',
  2: '失败'
}

/**
 * 平台后台权限码（对应后端 PlatformPermissionCodes）。
 * 前端仅用于控制菜单与操作入口的可见性，真实授权始终由后端接口判定。
 */
export const PermissionCodes = {
  VehicleAudit: 'VEHICLE_AUDIT',
  DriverAudit: 'DRIVER_AUDIT',
  FreightAudit: 'FREIGHT_AUDIT',
  DealManage: 'DEAL_MANAGE',
  FileManage: 'FILE_MANAGE',
  SystemConfigManage: 'SYSTEM_CONFIG_MANAGE',
  AuditLogView: 'AUDIT_LOG_VIEW',
  RbacManage: 'RBAC_MANAGE'
} as const

/**
 * 平台后台角色编码（对应后端 PlatformRoleCodes）。
 * 前端仅用于控制操作入口的可用状态，真实授权始终由后端接口判定。
 */
export const RoleCodes = {
  PlatformAdmin: 'PLATFORM_ADMIN',
  PlatformAuditor: 'PLATFORM_AUDITOR'
} as const

// 单位编码字典（后端尚未裁定字典取值，前端暂按常见约定展示；确认后在此统一调整）。
export const WeightUnitOptions = [
  { value: 1, label: '吨' },
  { value: 2, label: '千克' }
]
export const VolumeUnitOptions = [
  { value: 1, label: '立方米' },
  { value: 2, label: '升' }
]
export const QuantityUnitOptions = [
  { value: 1, label: '件' },
  { value: 2, label: '托' },
  { value: 3, label: '箱' }
]

export function labelOf(map: Record<number, string>, value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return '-'
  }
  return map[value] ?? `未知(${value})`
}
