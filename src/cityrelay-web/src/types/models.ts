// 后端 DTO 类型定义（与 CityRelay.Application 各模块模型保持一致）。
// 约定：
// - 时间字段为 ISO 字符串（UTC），展示层统一转为本地时间。
// - RowVersion 为 byte[] 的 base64 字符串，客户端只做透传，不做任何解码。

export interface AuthTokenResponse {
  userId: number
  userNo: string
  nickname: string
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
}

export interface RegisterRequest {
  providerCode: string
  providerAppScope: string
  identityValue: string
  nickname: string
  password: string
}

export interface LoginRequest {
  providerCode: string
  providerAppScope: string
  identityValue: string
  password: string
}

// ===== 用户资料 =====

export interface UserProfileDto {
  id: number
  userNo: string
  nickname: string
  avatarFileId: number | null
  userStatus: number
  createdAt: string
  lastLoginAt: string | null
}

export interface UpdateProfileRequest {
  nickname?: string | null
  avatarFileId?: number | null
  removeAvatar?: boolean
}

export interface UserIdentityDto {
  id: number
  providerCode: string
  providerAppScope: string
  isVerified: boolean
  verifiedAt: string | null
  createdAt: string
}

export interface BindIdentityRequest {
  providerCode: string
  providerAppScope: string
  identityValue: string
}

// ===== 司机档案 =====

export interface DriverDto {
  id: number
  driverNo: string
  userId: number
  driverName: string
  driverStatus: number
  auditStatus: number
  lastAuditRemark: string | null
  lastAuditedByUserId: number | null
  lastAuditedAt: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface CreateDriverRequest {
  driverName: string
}

export interface UpdateDriverRequest {
  driverName: string
  rowVersion: string
}

export interface DriverAuditRecordDto {
  id: number
  auditRecordNo: string
  driverId: number
  auditAction: number
  previousAuditStatus: number | null
  currentAuditStatus: number
  auditRemark: string | null
  operatorUserId: number | null
  operatorType: number
  createdAt: string
}

export interface DriverAuditHistoryDto {
  driverId: number
  items: DriverAuditRecordDto[]
}

export interface DriverQualificationCheckDto {
  code: string
  name: string
  passed: boolean
  message: string | null
  guidance: string | null
}

export interface DriverQualificationDto {
  userId: number
  driverId: number | null
  isQualified: boolean
  checks: DriverQualificationCheckDto[]
  failedItems: string[]
  expiringCertificates: string[]
}

// ===== 司机证件 =====

export interface DriverCertificateDto {
  id: number
  certificateNo: string
  driverId: number
  certificateType: number
  hasCertificateNumber: boolean
  frontFileId: number | null
  backFileId: number | null
  issueDate: string | null
  expiryDate: string | null
  isCurrent: boolean
  certificateStatus: number
  auditedByUserId: number | null
  auditedAt: string | null
  auditRemark: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface DriverCertificateListDto {
  driverId: number
  items: DriverCertificateDto[]
}

export interface CreateDriverCertificateRequest {
  certificateType: number
  certificateNumber?: string | null
  frontFileId?: number | null
  backFileId?: number | null
  issueDate?: string | null
  expiryDate?: string | null
}

export interface UpdateDriverCertificateRequest {
  certificateNumber?: string | null
  frontFileId?: number | null
  backFileId?: number | null
  issueDate?: string | null
  expiryDate?: string | null
  rowVersion: string
}

// ===== 车辆 =====

export interface VehicleDto {
  id: number
  vehicleNo: string
  ownerUserId: number
  plateNumber: string
  vehicleType: number
  vehicleLength: number | null
  loadWeight: number | null
  vehicleStatus: number
  auditStatus: number
  lastAuditRemark: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface VehiclePageDto {
  items: VehicleDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export interface CreateVehicleRequest {
  plateNumber: string
  vehicleType: number
  vehicleLength?: number | null
  loadWeight?: number | null
}

export interface UpdateVehicleRequest extends CreateVehicleRequest {
  rowVersion: string
}

export interface VehicleAuditRecordDto {
  id: number
  auditRecordNo: string
  vehicleId: number
  auditAction: number
  previousAuditStatus: number | null
  currentAuditStatus: number
  auditRemark: string | null
  operatorUserId: number | null
  operatorType: number
  createdAt: string
}

export interface VehicleAuditHistoryDto {
  vehicleId: number
  items: VehicleAuditRecordDto[]
}

// ===== 车辆证件 =====

export interface VehicleCertificateDto {
  id: number
  certificateNo: string
  vehicleId: number
  certificateType: number
  hasCertificateNumber: boolean
  fileId: number | null
  issueDate: string | null
  expiryDate: string | null
  isCurrent: boolean
  certificateStatus: number
  auditedByUserId: number | null
  auditedAt: string | null
  auditRemark: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface VehicleCertificateListDto {
  vehicleId: number
  items: VehicleCertificateDto[]
}

export interface CreateVehicleCertificateRequest {
  certificateType: number
  certificateNumber?: string | null
  fileId?: number | null
  issueDate?: string | null
  expiryDate?: string | null
}

export interface UpdateVehicleCertificateRequest {
  certificateNumber?: string | null
  fileId?: number | null
  issueDate?: string | null
  expiryDate?: string | null
  rowVersion: string
}

export interface PendingVehicleCertificateAuditItemDto {
  id: number
  certificateNo: string
  vehicleId: number
  vehicleNo: string
  plateNumber: string
  ownerUserId: number
  certificateType: number
  hasCertificateNumber: boolean
  issueDate: string | null
  expiryDate: string | null
  certificateStatus: number
  updatedAt: string
  rowVersion: string
}

export interface PendingVehicleCertificateAuditPageDto {
  items: PendingVehicleCertificateAuditItemDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

// ===== 后台司机证件审核列表 =====

export interface AdminDriverCertificateListItemDto {
  id: number
  certificateNo: string
  driverId: number
  driverNo: string
  driverName: string
  driverUserId: number
  userNo: string
  userNickname: string
  maskedPhone: string | null
  certificateType: number
  hasCertificateNumber: boolean
  frontFileId: number | null
  backFileId: number | null
  issueDate: string | null
  expiryDate: string | null
  isCurrent: boolean
  certificateStatus: number
  auditRemark: string | null
  auditedByUserId: number | null
  auditedAt: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface AdminDriverCertificatePageDto {
  items: AdminDriverCertificateListItemDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

// ===== 货源 =====

export interface FreightDto {
  id: number
  freightNo: string
  publisherUserId: number
  freightTitle: string
  cargoName: string
  cargoDescription: string | null
  cargoType: string | null
  weight: number | null
  weightUnit: number | null
  volume: number | null
  volumeUnit: number | null
  quantity: number | null
  quantityUnit: number | null
  originProvinceCode: string
  originCityCode: string
  originDistrictCode: string | null
  originAddress: string | null
  destinationProvinceCode: string
  destinationCityCode: string
  destinationDistrictCode: string | null
  destinationAddress: string | null
  loadingContactName: string | null
  loadingContactPhone: string | null
  unloadingContactName: string | null
  unloadingContactPhone: string | null
  loadingTimeType: number
  loadingStartAt: string | null
  loadingEndAt: string | null
  requiredVehicleType: number | null
  requiredVehicleLength: number | null
  requiredLoadWeight: number | null
  pricingType: number
  expectedPrice: number | null
  currencyCode: string
  visibilityType: number
  freightStatus: number
  auditStatus: number
  freightVersion: number
  lastAuditRemark: string | null
  lastAuditedByUserId: number | null
  lastAuditedAt: string | null
  publishedAt: string | null
  expiresAt: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface FreightListItemDto {
  id: number
  freightNo: string
  freightTitle: string
  cargoName: string
  originProvinceCode: string
  originCityCode: string
  destinationProvinceCode: string
  destinationCityCode: string
  loadingTimeType: number
  pricingType: number
  expectedPrice: number | null
  currencyCode: string
  visibilityType: number
  freightStatus: number
  auditStatus: number
  freightVersion: number
  publishedAt: string | null
  expiresAt: string | null
  isAssignedDriver: boolean
}

export interface FreightPageDto {
  items: FreightListItemDto[]
  totalCount: number
  pageIndex: number
  pageSize: number
}

export interface FreightFormModel {
  freightTitle: string
  cargoName: string
  cargoDescription?: string | null
  cargoType?: string | null
  weight?: number | null
  weightUnit?: number | null
  volume?: number | null
  volumeUnit?: number | null
  quantity?: number | null
  quantityUnit?: number | null
  originProvinceCode: string
  originCityCode: string
  originDistrictCode?: string | null
  originAddress?: string | null
  destinationProvinceCode: string
  destinationCityCode: string
  destinationDistrictCode?: string | null
  destinationAddress?: string | null
  loadingContactName?: string | null
  loadingContactPhone?: string | null
  unloadingContactName?: string | null
  unloadingContactPhone?: string | null
  loadingTimeType: number
  loadingStartAt?: string | null
  loadingEndAt?: string | null
  requiredVehicleType?: number | null
  requiredVehicleLength?: number | null
  requiredLoadWeight?: number | null
  pricingType: number
  expectedPrice?: number | null
  currencyCode?: string | null
  visibilityType: number
  expiresAt?: string | null
}

export interface UpdateFreightRequest extends FreightFormModel {
  rowVersion: string
}

export interface FreightAuditRecordDto {
  id: number
  auditRecordNo: string
  freightId: number
  freightVersion: number
  auditAction: number
  previousAuditStatus: number | null
  currentAuditStatus: number
  auditRemark: string | null
  operatorUserId: number | null
  operatorType: number
  createdAt: string
}

export interface FreightAttachmentDto {
  id: number
  freightId: number
  fileId: number
  attachmentType: number
  sortOrder: number
  createdAt: string
  originalFileName: string | null
  contentType: string | null
  fileSize: number
}

export interface AddFreightAttachmentRequest {
  fileId: number
  attachmentType: number
  sortOrder: number
}

export interface FreightTargetDto {
  id: number
  freightId: number
  targetDriverId: number
  targetDriverName: string | null
  createdByUserId: number
  createdAt: string
}

// ===== 报价与议价 =====

export interface QuotationDto {
  id: number
  quotationNo: string
  freightId: number
  driverId: number
  vehicleId: number
  freightVersion: number
  quotationAmount: number
  currencyCode: string
  quotationRemark: string | null
  quotationStatus: number
  negotiationRound: number
  isActive: boolean
  submittedAt: string
  lastNegotiatedAt: string | null
  acceptedAt: string | null
  rejectedAt: string | null
  withdrawnAt: string | null
  invalidatedAt: string | null
  vehiclePlateNumberSnapshot: string
  vehicleTypeSnapshot: number
  vehicleLengthSnapshot: number | null
  vehicleLoadWeightSnapshot: number | null
  createdAt: string
  updatedAt: string
}

export interface QuotationRecordDto {
  id: number
  recordNo: string
  quotationId: number
  sequenceNumber: number
  freightVersion: number
  actionType: number
  previousAmount: number | null
  currentAmount: number | null
  previousStatus: number | null
  currentStatus: number | null
  operatorUserId: number | null
  operatorType: number
  remark: string | null
  createdAt: string
}

export interface SubmitQuotationRequest {
  freightId: number
  vehicleId: number
  quotationAmount: number
  quotationRemark?: string | null
}

export interface ModifyQuotationAmountRequest {
  quotationAmount: number
  remark?: string | null
}

export interface ProposeNegotiationRequest {
  proposedAmount: number
  remark?: string | null
}

export interface CounterOfferRequest {
  proposedAmount: number
  remark?: string | null
}

export interface RejectQuotationRequest {
  reason?: string | null
}

// ===== 成交 =====

export interface FreightDealDto {
  id: number
  dealNo: string
  freightId: number
  quotationId: number
  publisherUserId: number
  driverId: number
  vehicleId: number
  freightVersion: number
  dealAmount: number
  currencyCode: string
  dealStatus: number
  dealRemark: string | null
  acceptedAt: string
  closeRequestedByUserId: number | null
  closeRequestedAt: string | null
  closeRequestReason: string | null
  closedAt: string | null
  closedByUserId: number | null
  closeReason: string | null
  freightTitleSnapshot: string
  cargoNameSnapshot: string
  cargoDescriptionSnapshot: string | null
  weightSnapshot: number | null
  weightUnitSnapshot: number | null
  volumeSnapshot: number | null
  volumeUnitSnapshot: number | null
  quantitySnapshot: number | null
  quantityUnitSnapshot: number | null
  originProvinceCodeSnapshot: string
  originCityCodeSnapshot: string
  originDistrictCodeSnapshot: string | null
  destinationProvinceCodeSnapshot: string
  destinationCityCodeSnapshot: string
  destinationDistrictCodeSnapshot: string | null
  loadingTimeTypeSnapshot: number
  loadingStartAtSnapshot: string | null
  loadingEndAtSnapshot: string | null
  requiredVehicleTypeSnapshot: number | null
  vehiclePlateNumberSnapshot: string
  vehicleTypeSnapshot: number
  vehicleLengthSnapshot: number | null
  vehicleLoadWeightSnapshot: number | null
  createdAt: string
  updatedAt: string
}

export interface FreightDealRecordDto {
  id: number
  recordNo: string
  dealId: number
  sequenceNumber: number
  actionType: number
  previousDealStatus: number | null
  currentDealStatus: number
  operatorUserId: number | null
  operatorType: number
  reason: string | null
  remark: string | null
  createdAt: string
}

export interface DealReasonRequest {
  reason?: string | null
  remark?: string | null
}

// ===== 文件 =====

export interface FileMetadataDto {
  id: number
  fileNo: string
  originalFileName: string
  fileExtension: string | null
  contentType: string
  fileSize: number
  fileCategory: number
  fileStatus: number
  uploadedByUserId: number | null
  uploadedAt: string
  deletedAt: string | null
  createdAt: string
}

export interface FilePageDto {
  items: FileMetadataDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

// ===== 通用分页 =====

export interface PageQuery {
  pageIndex?: number
  pageSize?: number
}

// ===== 后台审核 =====

export interface PendingVehicleAuditPageDto {
  items: VehicleDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export interface PendingDriverAuditPageDto {
  items: DriverDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

/** 司机档案人工审核开关状态（false 表示自动审核通过，默认状态）。 */
export interface DriverAuditToggleStateDto {
  manualAuditEnabled: boolean
}

/** 一键自动通过存量待审核司机档案结果。 */
export interface AutoApprovePendingResultDto {
  approvedCount: number
}

/** 司机证件人工审核开关状态（false 表示自动审核通过，默认状态）。 */
export interface DriverCertificateToggleStateDto {
  manualAuditEnabled: boolean
  pendingCount: number
}

/** 一键自动通过存量待审核司机证件结果。 */
export interface AutoApprovePendingCertificatesResultDto {
  approvedCount: number
}

/** 车辆资料人工审核开关状态（false 表示自动审核通过，默认状态）。 */
export interface VehicleAuditToggleStateDto {
  manualAuditEnabled: boolean
}

/** 一键自动通过存量待审核车辆结果。 */
export interface AutoApprovePendingVehiclesResultDto {
  approvedCount: number
}

/** 车辆证件人工审核开关状态（false 表示自动审核通过，默认状态）。 */
export interface VehicleCertificateToggleStateDto {
  manualAuditEnabled: boolean
  pendingCount: number
}

/** 一键自动通过存量待审核车辆证件结果。 */
export interface AutoApprovePendingVehicleCertificatesResultDto {
  approvedCount: number
}

/** 车辆/司机审核处理请求（审核拒绝时 auditRemark 必填）。 */
export interface ReviewRequest {
  rowVersion: string
  auditRemark?: string | null
}

// ===== 后台角色权限（RBAC） =====

export interface RoleDto {
  id: number
  roleCode: string
  roleName: string
  description: string | null
  isSystem: boolean
  /** 后台角色状态：0 禁用、1 启用（后端 BackendRoleStatus）。 */
  isEnabled: number
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface CreateRoleRequest {
  roleCode: string
  roleName: string
  description?: string | null
}

export interface UpdateRoleRequest {
  roleName: string
  description?: string | null
  rowVersion: string
}

export interface UpdateRoleStatusRequest {
  status: number
  rowVersion: string
}

export interface PermissionDto {
  id: number
  permissionCode: string
  permissionName: string
  moduleCode: string
  description: string | null
  isEnabled: boolean
  createdAt: string
}

export interface CreatePermissionRequest {
  permissionCode: string
  permissionName: string
  moduleCode: string
  description?: string | null
}

export interface UpdatePermissionRequest {
  permissionName: string
  description?: string | null
}

export interface RolePermissionDto {
  roleId: number
  permissionId: number
  permissionCode: string
  permissionName: string
  moduleCode: string
  isPermissionEnabled: boolean
  createdAt: string
}

export interface UserRoleDto {
  userId: number
  roleId: number
  roleCode: string
  roleName: string
  roleStatus: number
  assignedByUserId: number | null
  assignedAt: string
}

export interface MyPermissionsDto {
  permissionCodes: string[]
  roleCodes: string[]
}

// ===== 系统配置 =====

export interface SystemConfigurationDto {
  id: number
  configKey: string
  configValue: string | null
  configGroup: string
  configDescription: string | null
  isEnabled: boolean
  createdAt: string
  updatedAt: string
  updatedByUserId: number | null
  rowVersion: string
}

export interface SystemConfigurationPageDto {
  items: SystemConfigurationDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export interface CreateSystemConfigurationRequest {
  configKey: string
  configValue?: string | null
  configGroup: string
  configDescription?: string | null
  isEnabled: boolean
}

export interface UpdateSystemConfigurationRequest {
  rowVersion: string
  configValue?: string | null
  configGroup: string
  configDescription?: string | null
  isEnabled: boolean
}

// ===== 审计日志 =====

export interface AuditLogDto {
  id: number
  traceId: string
  actorUserId: number | null
  /** 1 普通用户、2 平台后台管理员、3 系统（后端 AuditOperatorType）。 */
  actorType: number
  moduleCode: string
  actionCode: string
  resourceType: string | null
  resourceId: string | null
  /** 1 成功、2 失败（后端 AuditActionResult）。 */
  actionResult: number
  clientIp: string | null
  userAgent: string | null
  actionSummary: string | null
  createdAt: string
}

export interface AuditLogPageDto {
  items: AuditLogDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

// ===== 后台数据列表（用户 / 司机 / 订单） =====

export interface AdminUserIdentityDto {
  providerCode: string
  providerAppScope: string
  /** 脱敏后的身份值（如 138****8000）。 */
  maskedValue: string
  isVerified: boolean
}

export interface AdminUserListItemDto {
  id: number
  userNo: string
  nickname: string
  userStatus: number
  identities: AdminUserIdentityDto[]
  roleCodes: string[]
  createdAt: string
  lastLoginAt: string | null
  updatedAt: string
  rowVersion: string
}

export interface AdminUserPageDto {
  items: AdminUserListItemDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export interface AdminDriverListItemDto {
  id: number
  driverNo: string
  userId: number
  userNo: string
  userNickname: string
  driverName: string
  driverStatus: number
  auditStatus: number
  lastAuditRemark: string | null
  lastAuditedAt: string | null
  createdAt: string
  /** 更新时间：状态变更、资料修改与审核操作均会刷新，后台作为状态更新时间展示。 */
  updatedAt: string
  rowVersion: string
}

export interface AdminDriverPageDto {
  items: AdminDriverListItemDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export interface AdminDriverCertificateDto {
  id: number
  certificateNo: string
  driverId: number
  certificateType: number
  hasCertificateNumber: boolean
  frontFileId: number | null
  backFileId: number | null
  issueDate: string | null
  expiryDate: string | null
  isCurrent: boolean
  certificateStatus: number
  auditedByUserId: number | null
  auditedAt: string | null
  auditRemark: string | null
  createdAt: string
  updatedAt: string
}

export interface AdminDriverDetailDto extends AdminDriverListItemDto {
  userStatus: number
  userIdentities: AdminUserIdentityDto[]
  lastAuditedByUserId: number | null
  certificates: AdminDriverCertificateDto[]
}

export interface AdminDealListItemDto {
  id: number
  dealNo: string
  freightId: number
  freightNo: string
  freightTitleSnapshot: string
  cargoNameSnapshot: string
  publisherUserId: number
  publisherNickname: string
  driverId: number
  driverUserId: number
  driverName: string
  vehicleId: number
  vehiclePlateNumberSnapshot: string
  vehicleTypeSnapshot: number
  dealAmount: number
  currencyCode: string
  dealStatus: number
  closeRequestedByUserId: number | null
  closeRequestedByNickname: string | null
  closeRequestedAt: string | null
  closeRequestReason: string | null
  acceptedAt: string
  closedAt: string | null
  createdAt: string
  updatedAt: string
}

export interface AdminDealPageDto {
  items: AdminDealListItemDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

/** 成交解除人工审核开关状态（false 表示申请后自动确认解除，默认状态）。 */
export interface DealCloseAuditToggleStateDto {
  manualAuditEnabled: boolean
  pendingCount: number
}

/** 一键自动确认待审核成交解除申请结果。 */
export interface AutoConfirmPendingDealsResultDto {
  confirmedCount: number
}

export interface AdminFreightListItemDto {
  id: number
  freightNo: string
  publisherUserId: number
  publisherNickname: string
  freightTitle: string
  cargoName: string
  cargoType: string | null
  weight: number | null
  weightUnit: number | null
  volume: number | null
  volumeUnit: number | null
  quantity: number | null
  quantityUnit: number | null
  originProvinceCode: string
  originCityCode: string
  originDistrictCode: string | null
  destinationProvinceCode: string
  destinationCityCode: string
  destinationDistrictCode: string | null
  loadingTimeType: number
  loadingStartAt: string | null
  loadingEndAt: string | null
  pricingType: number
  expectedPrice: number | null
  currencyCode: string
  visibilityType: number
  freightStatus: number
  auditStatus: number
  freightVersion: number
  lastAuditRemark: string | null
  lastAuditedAt: string | null
  publishedAt: string | null
  expiresAt: string | null
  createdAt: string
  updatedAt: string
  rowVersion: string
}

export interface AdminFreightPageDto {
  items: AdminFreightListItemDto[]
  pageNumber: number
  pageSize: number
  totalCount: number
}
