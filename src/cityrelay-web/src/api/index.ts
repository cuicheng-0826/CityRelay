import { get, post, put, del } from './http'
import type {
  AdminDealPageDto,
  AutoConfirmPendingDealsResultDto,
  DealCloseAuditToggleStateDto,
  AdminFreightPageDto,
  AdminDriverDetailDto,
  AdminDriverCertificatePageDto,
  AdminDriverPageDto,
  AdminUserPageDto,
  AuditLogPageDto,
  AuthTokenResponse,
  BindIdentityRequest,
  DriverAuditHistoryDto,
  DriverCertificateDto,
  DriverCertificateListDto,
  DriverDto,
  DriverQualificationDto,
  FileMetadataDto,
  FilePageDto,
  FreightAttachmentDto,
  FreightAuditRecordDto,
  FreightDealDto,
  FreightDealRecordDto,
  FreightDto,
  FreightPageDto,
  FreightTargetDto,
  LoginRequest,
  MyPermissionsDto,
  PendingDriverAuditPageDto,
  DriverAuditToggleStateDto,
  AutoApprovePendingResultDto,
  DriverCertificateToggleStateDto,
  AutoApprovePendingCertificatesResultDto,
  PendingVehicleAuditPageDto,
  VehicleAuditToggleStateDto,
  AutoApprovePendingVehiclesResultDto,
  PendingVehicleCertificateAuditPageDto,
  VehicleCertificateToggleStateDto,
  AutoApprovePendingVehicleCertificatesResultDto,
  VehicleCertificateDto,
  VehicleCertificateListDto,
  PermissionDto,
  QuotationDto,
  QuotationRecordDto,
  RegisterRequest,
  RoleDto,
  RolePermissionDto,
  SystemConfigurationDto,
  SystemConfigurationPageDto,
  UpdateDriverCertificateRequest,
  UpdateProfileRequest,
  UserIdentityDto,
  UserProfileDto,
  UserRoleDto,
  VehicleAuditHistoryDto,
  VehicleDto,
  VehiclePageDto
} from '@/types/models'
import type {
  AddFreightAttachmentRequest,
  CreateDriverCertificateRequest,
  CreateDriverRequest,
  CreatePermissionRequest,
  CreateRoleRequest,
  CreateSystemConfigurationRequest,
  CreateVehicleCertificateRequest,
  CreateVehicleRequest,
  DealReasonRequest,
  ModifyQuotationAmountRequest,
  ProposeNegotiationRequest,
  RejectQuotationRequest,
  ReviewRequest,
  SubmitQuotationRequest,
  UpdateDriverRequest,
  UpdatePermissionRequest,
  UpdateRoleRequest,
  UpdateRoleStatusRequest,
  UpdateSystemConfigurationRequest,
  UpdateVehicleCertificateRequest,
  UpdateVehicleRequest
} from '@/types/models'

// ===== 认证 =====

export function registerApi(payload: RegisterRequest): Promise<AuthTokenResponse> {
  return post<AuthTokenResponse>('/api/auth/register', payload)
}

export function loginApi(payload: LoginRequest): Promise<AuthTokenResponse> {
  return post<AuthTokenResponse>('/api/auth/login', payload)
}

// 后台管理专用登录：后端校验账号具备后台权限，否则返回 403。
export function adminLoginApi(payload: LoginRequest): Promise<AuthTokenResponse> {
  return post<AuthTokenResponse>('/api/auth/admin/login', payload)
}

export function logoutApi(refreshToken?: string | null): Promise<void> {
  return post<void>('/api/auth/logout', { refreshToken: refreshToken ?? null })
}

// ===== 用户资料 =====

export function getProfileApi(): Promise<UserProfileDto> {
  return get<UserProfileDto>('/api/users/me')
}

export function updateProfileApi(payload: UpdateProfileRequest): Promise<UserProfileDto> {
  return put<UserProfileDto>('/api/users/me', payload)
}

export function getIdentitiesApi(): Promise<UserIdentityDto[]> {
  return get<UserIdentityDto[]>('/api/users/me/identities')
}

export function bindIdentityApi(payload: BindIdentityRequest): Promise<UserIdentityDto> {
  return post<UserIdentityDto>('/api/users/me/identities', payload)
}

export function unbindIdentityApi(identityId: number): Promise<void> {
  return del<void>(`/api/users/me/identities/${identityId}`)
}

export function deactivateAccountApi(): Promise<void> {
  return post<void>('/api/users/me/deactivate')
}

// ===== 司机档案 =====

export function createDriverApi(payload: CreateDriverRequest): Promise<number> {
  return post<number>('/api/drivers', payload)
}

export function getCurrentDriverApi(): Promise<DriverDto> {
  // 未建档时后端返回 404，属于正常业务态，静默处理不弹提示。
  return get<DriverDto>('/api/drivers/current', undefined, { silent: true })
}

export function getDriverApi(driverId: number): Promise<DriverDto> {
  return get<DriverDto>(`/api/drivers/${driverId}`)
}

// 本人全部司机档案（含已注销历史档案），最新在前；用于司机证件页选择所属司机。
export function getMyDriversApi(): Promise<DriverDto[]> {
  return get<DriverDto[]>('/api/drivers/mine')
}

export function updateDriverApi(driverId: number, payload: UpdateDriverRequest): Promise<void> {
  return put<void>(`/api/drivers/${driverId}`, payload)
}

export function changeDriverStatusApi(
  driverId: number,
  targetStatus: number,
  rowVersion: string
): Promise<void> {
  return put<void>(`/api/drivers/${driverId}/status`, undefined, {
    targetStatus,
    rowVersion
  })
}

export function getDriverQualificationApi(): Promise<DriverQualificationDto> {
  return get<DriverQualificationDto>('/api/drivers/qualification')
}

export function submitDriverAuditApi(driverId: number, rowVersion: string): Promise<void> {
  return post<void>(`/api/driver-audits/${driverId}/submit`, { rowVersion })
}

export function getDriverAuditHistoryApi(driverId: number): Promise<DriverAuditHistoryDto> {
  return get<DriverAuditHistoryDto>(`/api/driver-audits/${driverId}/history`)
}

// ===== 司机证件 =====

export function createDriverCertificateApi(
  driverId: number,
  payload: CreateDriverCertificateRequest
): Promise<number> {
  return post<number>(`/api/driver-certificates/drivers/${driverId}`, payload)
}

export function updateDriverCertificateApi(
  certificateId: number,
  payload: UpdateDriverCertificateRequest
): Promise<void> {
  return put<void>(`/api/driver-certificates/${certificateId}`, payload)
}

export function createDriverCertificateVersionApi(
  certificateId: number,
  payload: CreateDriverCertificateRequest
): Promise<number> {
  return post<number>(`/api/driver-certificates/${certificateId}/versions`, payload)
}

export function submitDriverCertificateAuditApi(
  certificateId: number,
  rowVersion: string
): Promise<void> {
  return post<void>(`/api/driver-certificates/${certificateId}/audit`, undefined, {
    params: { rowVersion }
  })
}

// 后台司机证件审核（要求 DRIVER_AUDIT 权限）。
export function approveDriverCertificateAuditApi(
  certificateId: number,
  payload: ReviewRequest
): Promise<void> {
  return post<void>(`/api/driver-certificates/${certificateId}/approve`, payload)
}

export function rejectDriverCertificateAuditApi(
  certificateId: number,
  payload: ReviewRequest
): Promise<void> {
  return post<void>(`/api/driver-certificates/${certificateId}/reject`, payload)
}

export function getDriverCertificateApi(certificateId: number): Promise<DriverCertificateDto> {
  return get<DriverCertificateDto>(`/api/driver-certificates/${certificateId}`)
}

export function getDriverCertificatesApi(driverId: number): Promise<DriverCertificateListDto> {
  return get<DriverCertificateListDto>(`/api/driver-certificates/drivers/${driverId}`)
}

export function getDriverCertificateAuditToggleApi(): Promise<DriverCertificateToggleStateDto> {
  return get<DriverCertificateToggleStateDto>('/api/driver-certificates/toggle')
}

export function autoApprovePendingDriverCertificatesApi(): Promise<AutoApprovePendingCertificatesResultDto> {
  return post<AutoApprovePendingCertificatesResultDto>(
    '/api/driver-certificates/auto-approve-pending'
  )
}

// ===== 车辆 =====

export function createVehicleApi(payload: CreateVehicleRequest): Promise<number> {
  return post<number>('/api/vehicles', payload)
}

export function updateVehicleApi(vehicleId: number, payload: UpdateVehicleRequest): Promise<void> {
  return put<void>(`/api/vehicles/${vehicleId}`, payload)
}

export function getVehicleApi(vehicleId: number): Promise<VehicleDto> {
  return get<VehicleDto>(`/api/vehicles/${vehicleId}`)
}

export function getVehiclePageApi(pageNumber: number, pageSize: number): Promise<VehiclePageDto> {
  return get<VehiclePageDto>('/api/vehicles', { pageNumber, pageSize })
}

export function changeVehicleStatusApi(
  vehicleId: number,
  targetStatus: number,
  rowVersion: string
): Promise<void> {
  return put<void>(`/api/vehicles/${vehicleId}/status`, undefined, {
    targetStatus,
    rowVersion
  })
}

export function submitVehicleAuditApi(vehicleId: number, rowVersion: string): Promise<void> {
  return post<void>(`/api/vehicles/${vehicleId}/audit`, { rowVersion })
}

export function getVehicleAuditHistoryApi(vehicleId: number): Promise<VehicleAuditHistoryDto> {
  return get<VehicleAuditHistoryDto>(`/api/vehicles/${vehicleId}/audit-history`)
}

// ===== 车辆证件 =====

export function createVehicleCertificateApi(
  vehicleId: number,
  payload: CreateVehicleCertificateRequest
): Promise<number> {
  return post<number>(`/api/vehicle-certificates/vehicles/${vehicleId}`, payload)
}

export function updateVehicleCertificateApi(
  certificateId: number,
  payload: UpdateVehicleCertificateRequest
): Promise<void> {
  return put<void>(`/api/vehicle-certificates/${certificateId}`, payload)
}

export function createVehicleCertificateVersionApi(
  certificateId: number,
  payload: CreateVehicleCertificateRequest
): Promise<number> {
  return post<number>(`/api/vehicle-certificates/${certificateId}/versions`, payload)
}

export function submitVehicleCertificateAuditApi(
  certificateId: number,
  rowVersion: string
): Promise<void> {
  return post<void>(`/api/vehicle-certificates/${certificateId}/audit`, undefined, {
    params: { rowVersion }
  })
}

export function getVehicleCertificateApi(certificateId: number): Promise<VehicleCertificateDto> {
  return get<VehicleCertificateDto>(`/api/vehicle-certificates/${certificateId}`)
}

export function getVehicleCertificatesApi(vehicleId: number): Promise<VehicleCertificateListDto> {
  return get<VehicleCertificateListDto>(`/api/vehicle-certificates/vehicles/${vehicleId}`)
}

// ===== 货源 =====

export function createFreightApi(payload: Record<string, unknown>): Promise<number> {
  return post<number>('/api/freights', payload)
}

export function updateFreightApi(
  freightId: number,
  payload: Record<string, unknown>
): Promise<void> {
  return put<void>(`/api/freights/${freightId}`, payload)
}

export function getFreightApi(freightId: number): Promise<FreightDto> {
  return get<FreightDto>(`/api/freights/${freightId}`)
}

/**
 * 静默读取货源详情：非发布人调用时返回 null，不弹出错误提示。
 * 用于在报价/成交页面判断当前用户是否为货源发布人。
 */
export async function tryGetFreightApi(freightId: number): Promise<FreightDto | null> {
  try {
    return await get<FreightDto>(`/api/freights/${freightId}`, undefined, { silent: true })
  } catch {
    return null
  }
}

export function changeFreightStatusApi(
  freightId: number,
  targetStatus: number,
  rowVersion: string
): Promise<void> {
  return put<void>(`/api/freights/${freightId}/status`, { targetStatus, rowVersion })
}

export function getMyFreightsApi(pageIndex: number, pageSize: number): Promise<FreightPageDto> {
  return get<FreightPageDto>('/api/freights/mine', { pageIndex, pageSize })
}

export function browseFreightsApi(params: {
  originProvinceCode?: string
  originCityCode?: string
  destinationProvinceCode?: string
  destinationCityCode?: string
  pageIndex?: number
  pageSize?: number
}): Promise<FreightPageDto> {
  return get<FreightPageDto>('/api/freight-browse', params)
}

export function getBrowseFreightDetailApi(freightId: number): Promise<FreightDto> {
  return get<FreightDto>(`/api/freight-browse/${freightId}`)
}

export function getFreightAuditHistoryApi(freightId: number): Promise<FreightAuditRecordDto[]> {
  return get<FreightAuditRecordDto[]>(`/api/freight-audits/${freightId}/history`)
}

export function getFreightAttachmentsApi(freightId: number): Promise<FreightAttachmentDto[]> {
  return get<FreightAttachmentDto[]>(`/api/freight-attachments/${freightId}`)
}

export function addFreightAttachmentApi(
  freightId: number,
  payload: AddFreightAttachmentRequest
): Promise<number> {
  return post<number>(`/api/freight-attachments/${freightId}`, payload)
}

export function removeFreightAttachmentApi(freightId: number, attachmentId: number): Promise<void> {
  return del<void>(`/api/freight-attachments/${freightId}/${attachmentId}`)
}

export function getFreightTargetsApi(freightId: number): Promise<FreightTargetDto[]> {
  return get<FreightTargetDto[]>(`/api/freight-targets/${freightId}`)
}

export function addFreightTargetApi(freightId: number, targetDriverId: number): Promise<number> {
  return post<number>(`/api/freight-targets/${freightId}`, { targetDriverId })
}

export function removeFreightTargetApi(freightId: number, targetDriverId: number): Promise<void> {
  return del<void>(`/api/freight-targets/${freightId}`, { targetDriverId })
}

// ===== 报价与议价 =====

export function submitQuotationApi(payload: SubmitQuotationRequest): Promise<QuotationDto> {
  return post<QuotationDto>('/api/quotations', payload)
}

export function modifyQuotationAmountApi(
  quotationId: number,
  payload: ModifyQuotationAmountRequest
): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/amount`, payload)
}

export function proposeNegotiationApi(
  quotationId: number,
  payload: ProposeNegotiationRequest
): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/negotiation`, payload)
}

export function counterOfferApi(
  quotationId: number,
  payload: ProposeNegotiationRequest
): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/counter-offer`, payload)
}

export function acceptShipperProposalApi(quotationId: number): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/accept-shipper-proposal`)
}

export function acceptQuotationApi(quotationId: number): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/accept`)
}

export function rejectQuotationApi(
  quotationId: number,
  payload: RejectQuotationRequest
): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/reject`, payload)
}

export function withdrawQuotationApi(quotationId: number): Promise<QuotationDto> {
  return post<QuotationDto>(`/api/quotations/${quotationId}/withdraw`)
}

export function getQuotationApi(quotationId: number): Promise<QuotationDto> {
  return get<QuotationDto>(`/api/quotations/${quotationId}`)
}

export function getQuotationsByFreightApi(freightId: number): Promise<QuotationDto[]> {
  return get<QuotationDto[]>(`/api/quotations/by-freight/${freightId}`)
}

export function getQuotationHistoryApi(quotationId: number): Promise<QuotationRecordDto[]> {
  return get<QuotationRecordDto[]>(`/api/quotations/${quotationId}/history`)
}

// ===== 成交 =====

export function getDealApi(dealId: number): Promise<FreightDealDto> {
  return get<FreightDealDto>(`/api/deals/${dealId}`)
}

export function getDealsByFreightApi(freightId: number): Promise<FreightDealDto[]> {
  return get<FreightDealDto[]>(`/api/deals/by-freight/${freightId}`)
}

export function getDealRecordsApi(dealId: number): Promise<FreightDealRecordDto[]> {
  return get<FreightDealRecordDto[]>(`/api/deals/${dealId}/records`)
}

export function requestDealCloseApi(dealId: number, payload: DealReasonRequest): Promise<FreightDealDto> {
  return post<FreightDealDto>(`/api/deals/${dealId}/close-request`, payload)
}

export function confirmDealCloseApi(dealId: number, payload: DealReasonRequest): Promise<FreightDealDto> {
  return post<FreightDealDto>(`/api/deals/${dealId}/close-confirm`, payload)
}

export function rejectDealCloseApi(dealId: number, payload: DealReasonRequest): Promise<FreightDealDto> {
  return post<FreightDealDto>(`/api/deals/${dealId}/close-reject`, payload)
}

export function cancelDealApi(dealId: number, payload: DealReasonRequest): Promise<FreightDealDto> {
  return post<FreightDealDto>(`/api/deals/${dealId}/cancel`, payload)
}

export function getDealCloseReviewToggleApi(): Promise<DealCloseAuditToggleStateDto> {
  return get<DealCloseAuditToggleStateDto>('/api/deals/close-review/toggle')
}

export function autoConfirmPendingDealCloseApi(): Promise<AutoConfirmPendingDealsResultDto> {
  return post<AutoConfirmPendingDealsResultDto>('/api/deals/close-review/auto-confirm-pending')
}

// ===== 文件 =====

export function uploadFileApi(file: File, fileCategory: number): Promise<FileMetadataDto> {
  const formData = new FormData()
  formData.append('file', file)
  formData.append('fileCategory', String(fileCategory))
  return post<FileMetadataDto>('/api/files', formData, {
    headers: { 'Content-Type': 'multipart/form-data' }
  })
}

export function getFileApi(fileId: number): Promise<FileMetadataDto> {
  return get<FileMetadataDto>(`/api/files/${fileId}`)
}

export function getFilePageApi(params: {
  category?: number | null
  status?: number | null
  uploadedByUserId?: number | null
  pageNumber: number
  pageSize: number
}): Promise<FilePageDto> {
  return get<FilePageDto>('/api/files', {
    category: params.category ?? undefined,
    status: params.status ?? undefined,
    uploadedByUserId: params.uploadedByUserId ?? undefined,
    pageNumber: params.pageNumber,
    pageSize: params.pageSize
  })
}

export function deleteFileApi(fileId: number): Promise<void> {
  return del<void>(`/api/files/${fileId}`)
}

// ===== 平台侧司机状态处置 =====

export function changeDriverPlatformStatusApi(
  driverId: number,
  targetStatus: number,
  rowVersion: string
): Promise<void> {
  return put<void>(`/api/drivers/${driverId}/platform-status`, undefined, {
    targetStatus,
    rowVersion
  })
}

// ===== 后台审核（车辆/司机/货源待审核列表与处理） =====

export function getPendingVehicleAuditsApi(
  pageNumber: number,
  pageSize: number
): Promise<PendingVehicleAuditPageDto> {
  return get<PendingVehicleAuditPageDto>('/api/vehicle-audits/pending', {
    pageNumber,
    pageSize
  })
}

export function getVehicleAuditToggleApi(): Promise<VehicleAuditToggleStateDto> {
  return get<VehicleAuditToggleStateDto>('/api/vehicle-audits/toggle')
}

export function autoApprovePendingVehiclesApi(): Promise<AutoApprovePendingVehiclesResultDto> {
  return post<AutoApprovePendingVehiclesResultDto>('/api/vehicle-audits/auto-approve-pending')
}

export function approveVehicleAuditApi(vehicleId: number, payload: ReviewRequest): Promise<void> {
  return post<void>(`/api/vehicle-audits/${vehicleId}/approve`, payload)
}

export function rejectVehicleAuditApi(vehicleId: number, payload: ReviewRequest): Promise<void> {
  return post<void>(`/api/vehicle-audits/${vehicleId}/reject`, payload)
}

export function getPendingDriverAuditsApi(
  pageNumber: number,
  pageSize: number
): Promise<PendingDriverAuditPageDto> {
  return get<PendingDriverAuditPageDto>('/api/driver-audits/pending', {
    pageNumber,
    pageSize
  })
}

export function approveDriverAuditApi(driverId: number, payload: ReviewRequest): Promise<void> {
  return post<void>(`/api/driver-audits/${driverId}/approve`, payload)
}

export function rejectDriverAuditApi(driverId: number, payload: ReviewRequest): Promise<void> {
  return post<void>(`/api/driver-audits/${driverId}/reject`, payload)
}

export function getDriverAuditToggleApi(): Promise<DriverAuditToggleStateDto> {
  return get<DriverAuditToggleStateDto>('/api/driver-audits/toggle')
}

export function autoApprovePendingDriversApi(): Promise<AutoApprovePendingResultDto> {
  return post<AutoApprovePendingResultDto>('/api/driver-audits/auto-approve-pending')
}

export function getPendingVehicleCertificateAuditsApi(
  pageNumber: number,
  pageSize: number
): Promise<PendingVehicleCertificateAuditPageDto> {
  return get<PendingVehicleCertificateAuditPageDto>('/api/vehicle-certificates/pending', {
    pageNumber,
    pageSize
  })
}

export function approveVehicleCertificateAuditApi(
  certificateId: number,
  payload: ReviewRequest
): Promise<void> {
  return post<void>(`/api/vehicle-certificates/${certificateId}/approve`, payload)
}

export function rejectVehicleCertificateAuditApi(
  certificateId: number,
  payload: ReviewRequest
): Promise<void> {
  return post<void>(`/api/vehicle-certificates/${certificateId}/reject`, payload)
}

export function getVehicleCertificateAuditToggleApi(): Promise<VehicleCertificateToggleStateDto> {
  return get<VehicleCertificateToggleStateDto>('/api/vehicle-certificates/toggle')
}

export function autoApprovePendingVehicleCertificatesApi(): Promise<AutoApprovePendingVehicleCertificatesResultDto> {
  return post<AutoApprovePendingVehicleCertificatesResultDto>(
    '/api/vehicle-certificates/auto-approve-pending'
  )
}

// ===== 后台角色权限（RBAC） =====

export function getMyPermissionsApi(): Promise<MyPermissionsDto> {
  // 权限码仅用于前端入口可见性，失败不弹全局提示；真实授权由后端接口判定。
  return get<MyPermissionsDto>('/api/rbac/me/permissions', undefined, { silent: true })
}

export function getRolesApi(): Promise<RoleDto[]> {
  return get<RoleDto[]>('/api/rbac/roles')
}

export function createRoleApi(payload: CreateRoleRequest): Promise<RoleDto> {
  return post<RoleDto>('/api/rbac/roles', payload)
}

export function updateRoleApi(roleId: number, payload: UpdateRoleRequest): Promise<RoleDto> {
  return put<RoleDto>(`/api/rbac/roles/${roleId}`, payload)
}

export function updateRoleStatusApi(
  roleId: number,
  payload: UpdateRoleStatusRequest
): Promise<RoleDto> {
  return put<RoleDto>(`/api/rbac/roles/${roleId}/status`, payload)
}

export function getRolePermissionsApi(roleId: number): Promise<RolePermissionDto[]> {
  return get<RolePermissionDto[]>(`/api/rbac/roles/${roleId}/permissions`)
}

export function assignRolePermissionApi(
  roleId: number,
  permissionId: number
): Promise<RolePermissionDto> {
  return post<RolePermissionDto>(`/api/rbac/roles/${roleId}/permissions`, { permissionId })
}

export function revokeRolePermissionApi(roleId: number, permissionId: number): Promise<void> {
  return del<void>(`/api/rbac/roles/${roleId}/permissions/${permissionId}`)
}

export function getPermissionsApi(moduleCode?: string): Promise<PermissionDto[]> {
  return get<PermissionDto[]>('/api/rbac/permissions', { moduleCode })
}

export function createPermissionApi(payload: CreatePermissionRequest): Promise<PermissionDto> {
  return post<PermissionDto>('/api/rbac/permissions', payload)
}

export function updatePermissionApi(
  permissionId: number,
  payload: UpdatePermissionRequest
): Promise<PermissionDto> {
  return put<PermissionDto>(`/api/rbac/permissions/${permissionId}`, payload)
}

export function updatePermissionStatusApi(
  permissionId: number,
  isEnabled: boolean
): Promise<PermissionDto> {
  return put<PermissionDto>(`/api/rbac/permissions/${permissionId}/status`, { isEnabled })
}

export function getUserRolesApi(userId: number): Promise<UserRoleDto[]> {
  return get<UserRoleDto[]>(`/api/rbac/users/${userId}/roles`)
}

export function assignUserRoleApi(userId: number, roleId: number): Promise<UserRoleDto> {
  return post<UserRoleDto>(`/api/rbac/users/${userId}/roles`, { roleId })
}

export function revokeUserRoleApi(userId: number, roleId: number): Promise<void> {
  return del<void>(`/api/rbac/users/${userId}/roles/${roleId}`)
}

// ===== 系统配置 =====

export function getSystemConfigsApi(params: {
  configGroup?: string
  isEnabled?: boolean | null
  keyword?: string
  pageNumber: number
  pageSize: number
}): Promise<SystemConfigurationPageDto> {
  return get<SystemConfigurationPageDto>('/api/system-configs', {
    configGroup: params.configGroup || undefined,
    isEnabled: params.isEnabled ?? undefined,
    keyword: params.keyword || undefined,
    pageNumber: params.pageNumber,
    pageSize: params.pageSize
  })
}

export function createSystemConfigApi(
  payload: CreateSystemConfigurationRequest
): Promise<SystemConfigurationDto> {
  return post<SystemConfigurationDto>('/api/system-configs', payload)
}

export function updateSystemConfigApi(
  configurationId: number,
  payload: UpdateSystemConfigurationRequest
): Promise<SystemConfigurationDto> {
  return put<SystemConfigurationDto>(`/api/system-configs/${configurationId}`, payload)
}

// ===== 审计日志 =====

export function getAuditLogsApi(params: {
  traceId?: string
  actorUserId?: number | null
  actorType?: number | null
  moduleCode?: string
  actionCode?: string
  resourceType?: string
  resourceId?: string
  actionResult?: number | null
  createdFrom?: string | null
  createdTo?: string | null
  pageNumber: number
  pageSize: number
}): Promise<AuditLogPageDto> {
  return get<AuditLogPageDto>('/api/audit-logs', {
    traceId: params.traceId || undefined,
    actorUserId: params.actorUserId ?? undefined,
    actorType: params.actorType ?? undefined,
    moduleCode: params.moduleCode || undefined,
    actionCode: params.actionCode || undefined,
    resourceType: params.resourceType || undefined,
    resourceId: params.resourceId || undefined,
    actionResult: params.actionResult ?? undefined,
    createdFrom: params.createdFrom ?? undefined,
    createdTo: params.createdTo ?? undefined,
    pageNumber: params.pageNumber,
    pageSize: params.pageSize
  })
}

// ===== 后台数据列表（用户 / 司机 / 货源 / 订单） =====

export function getAdminUsersApi(params: {
  pageNumber: number
  pageSize: number
  keyword?: string
  userStatus?: number | null
  sortBy?: string
  sortOrder?: string
}): Promise<AdminUserPageDto> {
  return get<AdminUserPageDto>('/api/admin/users', {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    keyword: params.keyword || undefined,
    userStatus: params.userStatus ?? undefined,
    sortBy: params.sortBy || undefined,
    sortOrder: params.sortOrder || undefined
  })
}

export function getAdminDriversApi(params: {
  pageNumber: number
  pageSize: number
  keyword?: string
  driverStatus?: number | null
  auditStatus?: number | null
  sortBy?: string
  sortOrder?: string
}): Promise<AdminDriverPageDto> {
  return get<AdminDriverPageDto>('/api/admin/drivers', {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    keyword: params.keyword || undefined,
    driverStatus: params.driverStatus ?? undefined,
    auditStatus: params.auditStatus ?? undefined,
    sortBy: params.sortBy || undefined,
    sortOrder: params.sortOrder || undefined
  })
}

export function getAdminDriverDetailApi(driverId: number): Promise<AdminDriverDetailDto> {
  return get<AdminDriverDetailDto>(`/api/admin/drivers/${driverId}`)
}

export function getAdminDriverCertificatesApi(params: {
  pageNumber: number
  pageSize: number
  driverName?: string
  phone?: string
  certificateStatus?: number | null
  updatedFrom?: string | null
  updatedTo?: string | null
  sortBy?: string
  sortOrder?: string
}): Promise<AdminDriverCertificatePageDto> {
  return get<AdminDriverCertificatePageDto>('/api/admin/driver-certificates', {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    driverName: params.driverName || undefined,
    phone: params.phone || undefined,
    certificateStatus: params.certificateStatus ?? undefined,
    updatedFrom: params.updatedFrom || undefined,
    updatedTo: params.updatedTo || undefined,
    sortBy: params.sortBy || undefined,
    sortOrder: params.sortOrder || undefined
  })
}

export function changeUserStatusApi(
  userId: number,
  targetStatus: number,
  rowVersion: string
): Promise<void> {
  return put<void>(`/api/admin/users/${userId}/status`, undefined, {
    targetStatus,
    rowVersion
  })
}

export function getAdminDealsApi(params: {
  pageNumber: number
  pageSize: number
  keyword?: string
  dealStatus?: number | null
  sortBy?: string
  sortOrder?: string
}): Promise<AdminDealPageDto> {
  return get<AdminDealPageDto>('/api/admin/deals', {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    keyword: params.keyword || undefined,
    dealStatus: params.dealStatus ?? undefined,
    sortBy: params.sortBy || undefined,
    sortOrder: params.sortOrder || undefined
  })
}

export function getAdminFreightsApi(params: {
  pageNumber: number
  pageSize: number
  keyword?: string
  freightStatus?: number | null
  auditStatus?: number | null
  sortBy?: string
  sortOrder?: string
}): Promise<AdminFreightPageDto> {
  return get<AdminFreightPageDto>('/api/admin/freights', {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    keyword: params.keyword || undefined,
    freightStatus: params.freightStatus ?? undefined,
    auditStatus: params.auditStatus ?? undefined,
    sortBy: params.sortBy || undefined,
    sortOrder: params.sortOrder || undefined
  })
}

export function changeAdminFreightStatusApi(
  freightId: number,
  targetStatus: number,
  rowVersion: string
): Promise<void> {
  return put<void>(`/api/admin/freights/${freightId}/status`, undefined, {
    targetStatus,
    rowVersion
  })
}
