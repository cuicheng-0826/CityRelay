// 业务接口清单（与后端 API 契约一一对应）。
// DTO 结构与 Web 端 src/cityrelay-web/src/types/models.ts 保持一致。

const { request } = require('./request')

// ===== 认证 =====

// 手机号密码注册（scope 与 Web 端区分，账号体系互通）。
function registerApi(data) {
  return request({
    path: '/api/auth/register',
    method: 'POST',
    data: Object.assign({ providerCode: 'PHONE', providerAppScope: 'CITYRELAY_MINI' }, data)
  })
}

// 手机号密码登录。
function loginApi(data) {
  return request({
    path: '/api/auth/login',
    method: 'POST',
    data: Object.assign({ providerCode: 'PHONE', providerAppScope: 'CITYRELAY_MINI' }, data)
  })
}

// 微信一键登录（code 换取身份，自动注册）。
function wechatLoginApi(code, nickname) {
  return request({
    path: '/api/auth/wechat/login',
    method: 'POST',
    data: { code, nickname: nickname || null }
  })
}

function logoutApi(refreshToken) {
  return request({
    path: '/api/auth/logout',
    method: 'POST',
    data: { refreshToken: refreshToken || null }
  })
}

// ===== 用户资料 =====

function getProfileApi() {
  return request({ path: '/api/users/me' })
}

function updateProfileApi(data) {
  return request({ path: '/api/users/me', method: 'PUT', data })
}

// 本人已绑定的登录身份（不含敏感身份值）。
function getUserIdentitiesApi() {
  return request({ path: '/api/users/me/identities' })
}

// 注销本人账户。
function deactivateAccountApi() {
  return request({ path: '/api/users/me/deactivate', method: 'POST' })
}

// ===== 文件 =====

// 本人上传文件列表（分类/状态筛选，仅本人数据）。
function getFilesApi(query) {
  const q = query || {}
  const data = { pageNumber: q.pageNumber || 1, pageSize: q.pageSize || 20 }
  if (q.category != null) data.category = q.category
  if (q.status != null) data.status = q.status
  return request({ path: '/api/files', data })
}

// 逻辑删除本人文件（存在业务引用时后端拒绝）。
function deleteFileApi(fileId) {
  return request({ path: '/api/files/' + fileId, method: 'DELETE' })
}

// ===== 货源 =====

// 司机浏览可报价货源（需登录）；支持省市级筛选与快捷筛选（装货时间类型、车型要求）。
function browseFreightsApi(query) {
  const data = {
    pageIndex: (query && query.pageIndex) || 1,
    pageSize: (query && query.pageSize) || 10
  }
  if (query && query.originProvinceCode) data.originProvinceCode = query.originProvinceCode
  if (query && query.originCityCode) data.originCityCode = query.originCityCode
  if (query && query.destinationProvinceCode) data.destinationProvinceCode = query.destinationProvinceCode
  if (query && query.destinationCityCode) data.destinationCityCode = query.destinationCityCode
  if (query && query.loadingTimeType) data.loadingTimeType = query.loadingTimeType
  if (query && query.requiredVehicleType) data.requiredVehicleType = query.requiredVehicleType
  return request({ path: '/api/freight-browse', data })
}

function getFreightDetailApi(freightId, options) {
  return request({
    path: '/api/freights/' + freightId,
    silent: !!(options && options.silent)
  })
}

// 货源浏览详情（司机/发布人通用）：发布人可见全部敏感信息，
// 司机仅可见招募中且审核通过的货源并脱敏返回。
function getFreightBrowseDetailApi(freightId, options) {
  return request({
    path: '/api/freight-browse/' + freightId,
    silent: !!(options && options.silent)
  })
}

// 货主：发布货源。
function createFreightApi(data) {
  return request({ path: '/api/freights', method: 'POST', data })
}

// 货主：修改货源（携带 rowVersion）。
function updateFreightApi(freightId, data) {
  return request({ path: '/api/freights/' + freightId, method: 'PUT', data })
}

// 货主：货源上下架（targetStatus: 2 上架 / 3 下架，携带 rowVersion）。
function updateFreightStatusApi(freightId, targetStatus, rowVersion) {
  return request({ path: '/api/freights/' + freightId + '/status', method: 'PUT', data: { targetStatus, rowVersion } })
}

// 货主：我的货源列表。
function getMyFreightsApi(pageIndex) {
  return request({ path: '/api/freights/mine', data: { pageIndex: pageIndex || 1, pageSize: 10 } })
}

// ===== 货源附件 =====

// 查询本人货源的附件列表。
function getFreightAttachmentsApi(freightId) {
  return request({ path: '/api/freight-attachments/' + freightId })
}

// 添加货源附件（fileId 来自 POST /api/files，分类 4 货源图片 / 5 货源其他资料）。
function addFreightAttachmentApi(freightId, data) {
  return request({ path: '/api/freight-attachments/' + freightId, method: 'POST', data })
}

// 移除货源附件关联（不删除文件记录）。
function removeFreightAttachmentApi(freightId, attachmentId) {
  return request({ path: '/api/freight-attachments/' + freightId + '/' + attachmentId, method: 'DELETE' })
}

// ===== 指定司机名单 =====

function getFreightTargetsApi(freightId) {
  return request({ path: '/api/freight-targets/' + freightId })
}

function addFreightTargetApi(freightId, targetDriverId) {
  return request({ path: '/api/freight-targets/' + freightId, method: 'POST', data: { targetDriverId } })
}

function removeFreightTargetApi(freightId, targetDriverId) {
  return request({ path: '/api/freight-targets/' + freightId, method: 'DELETE', data: { targetDriverId } })
}

// ===== 报价 =====

// 司机提交报价。
function submitQuotationApi(data) {
  return request({ path: '/api/quotations', method: 'POST', data })
}

// 货源下的报价列表（司机看自己的，货主看全部）。
function getQuotationsByFreightApi(freightId) {
  return request({ path: '/api/quotations/by-freight/' + freightId })
}

// 货主：还价（司机提交的报价）。
function proposeNegotiationApi(quotationId, data) {
  return request({ path: '/api/quotations/' + quotationId + '/negotiation', method: 'POST', data })
}

// 司机：接受货主还价。
function acceptShipperProposalApi(quotationId) {
  return request({ path: '/api/quotations/' + quotationId + '/accept-shipper-proposal', method: 'POST' })
}

// 货主：接受报价（即成交）。
function acceptQuotationApi(quotationId) {
  return request({ path: '/api/quotations/' + quotationId + '/accept', method: 'POST' })
}

// 货主：拒绝报价。
function rejectQuotationApi(quotationId, data) {
  return request({ path: '/api/quotations/' + quotationId + '/reject', method: 'POST', data })
}

// 司机：撤回报价。
function withdrawQuotationApi(quotationId) {
  return request({ path: '/api/quotations/' + quotationId + '/withdraw', method: 'POST' })
}

// 司机：修改报价金额。
function modifyQuotationAmountApi(quotationId, data) {
  return request({ path: '/api/quotations/' + quotationId + '/amount', method: 'POST', data })
}

// 司机：提出新金额（议价中再次还价）。
function counterOfferQuotationApi(quotationId, data) {
  return request({ path: '/api/quotations/' + quotationId + '/counter-offer', method: 'POST', data })
}

// 本人全部司机档案的报价分页列表（含货源摘要与最新议价提示）。
// options.silent 为 true 时失败不弹全局提示。
function getMyQuotationsApi(pageIndex, options) {
  return request({
    path: '/api/quotations/mine',
    data: { pageIndex: pageIndex || 1, pageSize: 10 },
    silent: !!(options && options.silent)
  })
}

// 报价详情与议价历史（用于判断最新议价归属）。
function getQuotationDetailApi(quotationId) {
  return request({ path: '/api/quotations/' + quotationId })
}

function getQuotationHistoryApi(quotationId) {
  return request({ path: '/api/quotations/' + quotationId + '/history' })
}

// ===== 成交 =====

// 我的成交列表（作为货主或司机参与，分页；dealStatus 可选 1/2/3/4）。
// options.silent 为 true 时失败不弹全局提示。
// 兼容旧调用 getMyDealsApi(pageIndex, { silent: true })：第二参数为对象时视为请求选项，不写入 dealStatus。
function getMyDealsApi(pageIndex, dealStatus, options) {
  if (dealStatus && typeof dealStatus === 'object') {
    options = dealStatus
    dealStatus = null
  }
  const data = { pageIndex: pageIndex || 1, pageSize: 10 }
  if (dealStatus != null && dealStatus !== '') data.dealStatus = dealStatus
  return request({
    path: '/api/deals/mine',
    data,
    silent: !!(options && options.silent)
  })
}

function getDealDetailApi(dealId) {
  return request({ path: '/api/deals/' + dealId })
}

function getDealByFreightApi(freightId) {
  return request({ path: '/api/deals/by-freight/' + freightId })
}

function getDealRecordsApi(dealId) {
  return request({ path: '/api/deals/' + dealId + '/records' })
}

// 申请解除成交。
function requestDealCloseApi(dealId, data) {
  return request({ path: '/api/deals/' + dealId + '/close-request', method: 'POST', data })
}

// ===== 司机档案 =====

function getCurrentDriverApi() {
  return request({ path: '/api/drivers/current', silent: true })
}

function createDriverApi(data) {
  return request({ path: '/api/drivers', method: 'POST', data })
}

function updateDriverApi(driverId, data) {
  return request({ path: '/api/drivers/' + driverId, method: 'PUT', data })
}

// 司机报价资格检查（报价前调用）。
function getDriverQualificationApi() {
  return request({ path: '/api/drivers/qualification' })
}

// 司机本人注销档案（自助注销允许）。
function deactivateDriverApi(driverId, rowVersion) {
  return request({
    path: '/api/drivers/' + driverId + '/status?targetStatus=3&rowVersion=' + encodeURIComponent(rowVersion),
    method: 'PUT'
  })
}

// 提交司机资料审核。
function submitDriverAuditApi(driverId, rowVersion) {
  return request({ path: '/api/driver-audits/' + driverId + '/submit', method: 'POST', data: { rowVersion } })
}

// ===== 车辆 =====

function getMyVehiclesApi(pageIndex) {
  return request({ path: '/api/vehicles', data: { pageIndex: pageIndex || 1, pageSize: 20 } })
}

function getVehicleDetailApi(vehicleId) {
  return request({ path: '/api/vehicles/' + vehicleId })
}

function createVehicleApi(data) {
  return request({ path: '/api/vehicles', method: 'POST', data })
}

function updateVehicleApi(vehicleId, data) {
  return request({ path: '/api/vehicles/' + vehicleId, method: 'PUT', data })
}

// 提交车辆资料审核（rowVersion 做乐观并发校验；未提交或已拒绝且未注销可送审）。
function submitVehicleAuditApi(vehicleId, rowVersion) {
  return request({
    path: '/api/vehicles/' + vehicleId + '/audit',
    method: 'POST',
    data: { rowVersion }
  })
}

// ===== 司机证件 =====

function getDriverCertificatesApi(driverId) {
  return request({ path: '/api/driver-certificates/drivers/' + driverId })
}

function createDriverCertificateApi(driverId, data) {
  return request({ path: '/api/driver-certificates/drivers/' + driverId, method: 'POST', data })
}

function updateDriverCertificateApi(certificateId, data) {
  return request({ path: '/api/driver-certificates/' + certificateId, method: 'PUT', data })
}

// 司机证件审核开关。
function getDriverCertificateToggleApi() {
  return request({ path: '/api/driver-certificates/toggle' })
}

// 提交司机证件审核：未提交或审核拒绝的当前版本可送审。
// rowVersion 以 Base64 查询参数传递（与 Web 端契约一致），服务端做乐观并发校验。
function submitDriverCertificateAuditApi(certificateId, rowVersion) {
  return request({
    path: '/api/driver-certificates/' + certificateId + '/audit?rowVersion=' + encodeURIComponent(rowVersion || ''),
    method: 'POST'
  })
}

// ===== 车辆证件 =====

function getVehicleCertificatesApi(vehicleId) {
  return request({ path: '/api/vehicle-certificates/vehicles/' + vehicleId })
}

function createVehicleCertificateApi(vehicleId, data) {
  return request({ path: '/api/vehicle-certificates/vehicles/' + vehicleId, method: 'POST', data })
}

function updateVehicleCertificateApi(certificateId, data) {
  return request({ path: '/api/vehicle-certificates/' + certificateId, method: 'PUT', data })
}

// 车辆证件审核开关。
function getVehicleCertificateToggleApi() {
  return request({ path: '/api/vehicle-certificates/toggle' })
}

module.exports = {
  registerApi,
  loginApi,
  wechatLoginApi,
  logoutApi,
  getProfileApi,
  updateProfileApi,
  getUserIdentitiesApi,
  deactivateAccountApi,
  getFilesApi,
  deleteFileApi,
  browseFreightsApi,
  getFreightDetailApi,
  getFreightBrowseDetailApi,
  createFreightApi,
  updateFreightApi,
  updateFreightStatusApi,
  getMyFreightsApi,
  getFreightAttachmentsApi,
  addFreightAttachmentApi,
  removeFreightAttachmentApi,
  getFreightTargetsApi,
  addFreightTargetApi,
  removeFreightTargetApi,
  submitQuotationApi,
  getQuotationsByFreightApi,
  proposeNegotiationApi,
  acceptShipperProposalApi,
  acceptQuotationApi,
  rejectQuotationApi,
  withdrawQuotationApi,
  modifyQuotationAmountApi,
  counterOfferQuotationApi,
  getMyQuotationsApi,
  getQuotationDetailApi,
  getQuotationHistoryApi,
  getMyDealsApi,
  getDealDetailApi,
  getDealByFreightApi,
  getDealRecordsApi,
  requestDealCloseApi,
  getCurrentDriverApi,
  createDriverApi,
  updateDriverApi,
  getDriverQualificationApi,
  deactivateDriverApi,
  submitDriverAuditApi,
  getMyVehiclesApi,
  getVehicleDetailApi,
  createVehicleApi,
  updateVehicleApi,
  submitVehicleAuditApi,
  getDriverCertificatesApi,
  createDriverCertificateApi,
  updateDriverCertificateApi,
  getDriverCertificateToggleApi,
  submitDriverCertificateAuditApi,
  getVehicleCertificatesApi,
  createVehicleCertificateApi,
  updateVehicleCertificateApi,
  getVehicleCertificateToggleApi
}
