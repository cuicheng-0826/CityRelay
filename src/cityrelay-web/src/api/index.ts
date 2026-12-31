import { get, post, put, del } from './http'
import type {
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
  QuotationDto,
  QuotationRecordDto,
  RegisterRequest,
  UpdateDriverCertificateRequest,
  UpdateProfileRequest,
  UserIdentityDto,
  UserProfileDto,
  VehicleAuditHistoryDto,
  VehicleDto,
  VehiclePageDto
} from '@/types/models'
import type {
  AddFreightAttachmentRequest,
  CreateDriverCertificateRequest,
  CreateDriverRequest,
  CreateVehicleRequest,
  DealReasonRequest,
  ModifyQuotationAmountRequest,
  ProposeNegotiationRequest,
  RejectQuotationRequest,
  SubmitQuotationRequest,
  UpdateDriverRequest,
  UpdateVehicleRequest
} from '@/types/models'

// ===== 认证 =====

export function registerApi(payload: RegisterRequest): Promise<AuthTokenResponse> {
  return post<AuthTokenResponse>('/api/auth/register', payload)
}

export function loginApi(payload: LoginRequest): Promise<AuthTokenResponse> {
  return post<AuthTokenResponse>('/api/auth/login', payload)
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

export function getDriverCertificateApi(certificateId: number): Promise<DriverCertificateDto> {
  return get<DriverCertificateDto>(`/api/driver-certificates/${certificateId}`)
}

export function getDriverCertificatesApi(driverId: number): Promise<DriverCertificateListDto> {
  return get<DriverCertificateListDto>(`/api/driver-certificates/drivers/${driverId}`)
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

export function submitFreightAuditApi(freightId: number, rowVersion: string): Promise<void> {
  return post<void>(`/api/freight-audits/${freightId}/submit`, { rowVersion })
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
