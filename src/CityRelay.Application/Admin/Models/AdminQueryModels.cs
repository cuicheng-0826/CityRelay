using CityRelay.Domain.Enums;

namespace CityRelay.Application.Admin.Models;

/// <summary>
/// 后台用户列表查询请求。
/// </summary>
public sealed class AdminUserQueryRequest
{
    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>
    /// 每页数量，1 至 100。
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// 关键字：用户编号、昵称，或手机号/邮箱等登录身份的完整值。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 账户状态筛选。
    /// </summary>
    public UserStatus? UserStatus { get; init; }

    /// <summary>
    /// 排序字段：id、userNo、nickname、userStatus、createdAt、lastLoginAt、updatedAt。
    /// 未指定时默认按 id 倒序。
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>
    /// 排序方向：asc 或 desc，默认 desc。
    /// </summary>
    public string? SortOrder { get; init; }
}

/// <summary>
/// 后台用户列表中的登录身份摘要（身份值脱敏展示）。
/// </summary>
public sealed class AdminUserIdentityDto
{
    /// <summary>
    /// 身份提供方编码，如 PHONE、EMAIL。
    /// </summary>
    public string ProviderCode { get; init; } = string.Empty;

    /// <summary>
    /// 身份所属应用范围。
    /// </summary>
    public string ProviderAppScope { get; init; } = string.Empty;

    /// <summary>
    /// 脱敏后的身份值（如 138****8000），不返回明文、密文或摘要。
    /// </summary>
    public string MaskedValue { get; init; } = string.Empty;

    /// <summary>
    /// 是否已验证。
    /// </summary>
    public bool IsVerified { get; init; }
}

/// <summary>
/// 后台用户列表项。
/// </summary>
public sealed class AdminUserListItemDto
{
    public long Id { get; init; }

    public string UserNo { get; init; } = string.Empty;

    public string Nickname { get; init; } = string.Empty;

    /// <summary>
    /// 账户状态：1 正常、2 禁用、3 注销。
    /// </summary>
    public UserStatus UserStatus { get; init; }

    /// <summary>
    /// 已绑定的登录身份（脱敏展示）。
    /// </summary>
    public IReadOnlyList<AdminUserIdentityDto> Identities { get; init; }
        = Array.Empty<AdminUserIdentityDto>();

    /// <summary>
    /// 已分配的后台角色编码（不含业务身份）。
    /// </summary>
    public IReadOnlyList<string> RoleCodes { get; init; }
        = Array.Empty<string>();

    public DateTime CreatedAt { get; init; }

    public DateTime? LastLoginAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// SQL Server ROWVERSION 并发令牌（状态变更请求须原样回传）。
    /// </summary>
    public byte[] RowVersion { get; init; } = Array.Empty<byte>();
}

/// <summary>
/// 后台用户列表分页结果。
/// </summary>
public sealed class AdminUserPageDto
{
    public IReadOnlyList<AdminUserListItemDto> Items { get; init; }
        = Array.Empty<AdminUserListItemDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 后台司机列表查询请求。
/// </summary>
public sealed class AdminDriverQueryRequest
{
    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>
    /// 每页数量，1 至 100。
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// 关键字：司机编号、司机姓名、所属用户编号或昵称。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 司机状态筛选：1 正常、2 禁用、3 注销。
    /// </summary>
    public DriverStatus? DriverStatus { get; init; }

    /// <summary>
    /// 司机审核状态筛选：1 未提交、2 待审核、3 已通过、4 已拒绝。
    /// </summary>
    public DriverAuditStatus? AuditStatus { get; init; }

    /// <summary>
    /// 排序字段：id、driverNo、driverName、driverStatus、auditStatus、updatedAt、createdAt。
    /// 未指定时默认按 id 倒序。
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>
    /// 排序方向：asc 或 desc，默认 desc。
    /// </summary>
    public string? SortOrder { get; init; }
}

/// <summary>
/// 后台司机列表项。
/// </summary>
public sealed class AdminDriverListItemDto
{
    public long Id { get; init; }

    public string DriverNo { get; init; } = string.Empty;

    public long UserId { get; init; }

    public string UserNo { get; init; } = string.Empty;

    public string UserNickname { get; init; } = string.Empty;

    public string DriverName { get; init; } = string.Empty;

    /// <summary>
    /// 当前司机状态：1 正常、2 禁用、3 注销。
    /// </summary>
    public DriverStatus DriverStatus { get; init; }

    /// <summary>
    /// 审核状态：1 未提交、2 待审核、3 已通过、4 已拒绝。
    /// </summary>
    public DriverAuditStatus AuditStatus { get; init; }

    public string? LastAuditRemark { get; init; }

    public DateTime? LastAuditedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// 更新时间（状态变更、资料修改与审核操作均会刷新；后台列表作为「状态更新时间」展示）。
    /// </summary>
    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// 并发令牌；平台侧状态变更时必需。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 后台司机列表分页结果。
/// </summary>
public sealed class AdminDriverPageDto
{
    public IReadOnlyList<AdminDriverListItemDto> Items { get; init; }
        = Array.Empty<AdminDriverListItemDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 后台订单（成交记录）列表查询请求。
/// </summary>
public sealed class AdminDealQueryRequest
{
    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>
    /// 每页数量，1 至 100。
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// 关键字：成交编号、货源编号、货源标题、货物名称、车牌号、货主昵称或司机姓名。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 成交状态筛选：1 生效中、2 解除待确认、3 已取消、4 已关闭。
    /// </summary>
    public FreightDealStatus? DealStatus { get; init; }

    /// <summary>
    /// 排序字段：id、dealNo、dealAmount、dealStatus、acceptedAt、createdAt、updatedAt。
    /// 未指定时默认按 id 倒序。
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>
    /// 排序方向：asc 或 desc，默认 desc。
    /// </summary>
    public string? SortOrder { get; init; }
}

/// <summary>
/// 后台订单（成交记录）列表项。
/// </summary>
public sealed class AdminDealListItemDto
{
    public long Id { get; init; }

    public string DealNo { get; init; } = string.Empty;

    public long FreightId { get; init; }

    public string FreightNo { get; init; } = string.Empty;

    public string FreightTitleSnapshot { get; init; } = string.Empty;

    public string CargoNameSnapshot { get; init; } = string.Empty;

    public long PublisherUserId { get; init; }

    public string PublisherNickname { get; init; } = string.Empty;

    public long DriverId { get; init; }

    public long DriverUserId { get; init; }

    public string DriverName { get; init; } = string.Empty;

    public long VehicleId { get; init; }

    public string VehiclePlateNumberSnapshot { get; init; } = string.Empty;

    public VehicleType VehicleTypeSnapshot { get; init; }

    public decimal DealAmount { get; init; }

    public string CurrencyCode { get; init; } = "CNY";

    /// <summary>
    /// 成交状态：1 生效中、2 解除待确认、3 已取消、4 已关闭。
    /// </summary>
    public FreightDealStatus DealStatus { get; init; }

    /// <summary>
    /// 当前解除申请提交人用户 ID；无解除申请时为空。
    /// </summary>
    public long? CloseRequestedByUserId { get; init; }

    /// <summary>
    /// 当前解除申请提交人昵称；无解除申请时为空。
    /// </summary>
    public string? CloseRequestedByNickname { get; init; }

    /// <summary>
    /// 当前解除申请提交时间。
    /// </summary>
    public DateTime? CloseRequestedAt { get; init; }

    /// <summary>
    /// 当前解除申请原因。
    /// </summary>
    public string? CloseRequestReason { get; init; }

    public DateTime AcceptedAt { get; init; }

    public DateTime? ClosedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

/// <summary>
/// 后台订单（成交记录）列表分页结果。
/// </summary>
public sealed class AdminDealPageDto
{
    public IReadOnlyList<AdminDealListItemDto> Items { get; init; }
        = Array.Empty<AdminDealListItemDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 后台司机详情中的关联证件项（不含证件号码明文、密文与摘要）。
/// </summary>
public sealed class AdminDriverCertificateDto
{
    public long Id { get; init; }

    /// <summary>
    /// 证件业务编号。
    /// </summary>
    public string CertificateNo { get; init; } = string.Empty;

    /// <summary>
    /// 所属司机 ID（与本详情请求的司机一致）。
    /// </summary>
    public long DriverId { get; init; }

    /// <summary>
    /// 证件类型：1 身份证、2 驾驶证、3 从业资格证。
    /// </summary>
    public DriverCertificateType CertificateType { get; init; }

    /// <summary>
    /// 是否已设置证件号码。
    /// </summary>
    public bool HasCertificateNumber { get; init; }

    public long? FrontFileId { get; init; }

    public long? BackFileId { get; init; }

    /// <summary>
    /// 签发日期。
    /// </summary>
    public DateOnly? IssueDate { get; init; }

    /// <summary>
    /// 到期日期（有效期至）。
    /// </summary>
    public DateOnly? ExpiryDate { get; init; }

    /// <summary>
    /// 是否为当前版本。
    /// </summary>
    public bool IsCurrent { get; init; }

    /// <summary>
    /// 证件状态：1 未提交、2 待审核、3 已通过、4 已拒绝、5 已过期。
    /// </summary>
    public DriverCertificateStatus CertificateStatus { get; init; }

    public long? AuditedByUserId { get; init; }

    public DateTime? AuditedAt { get; init; }

    public string? AuditRemark { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

/// <summary>
/// 后台司机证件审核列表查询请求。
/// </summary>
public sealed class AdminDriverCertificateQueryRequest
{
    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>
    /// 每页数量，1 至 100。
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// 司机姓名（模糊匹配）。
    /// </summary>
    public string? DriverName { get; init; }

    /// <summary>
    /// 手机号（登录身份密文保存，仅支持按完整号码精确匹配）。
    /// </summary>
    public string? Phone { get; init; }

    /// <summary>
    /// 证件审核状态筛选：1 未提交、2 待审核、3 已通过、4 已拒绝、5 已过期。
    /// 未指定时返回全部状态。
    /// </summary>
    public DriverCertificateStatus? CertificateStatus { get; init; }

    /// <summary>
    /// 时间范围起点（含），按证件更新时间（提交/审核动作时间）过滤。
    /// </summary>
    public DateTime? UpdatedFrom { get; init; }

    /// <summary>
    /// 时间范围终点（含），按证件更新时间（提交/审核动作时间）过滤。
    /// </summary>
    public DateTime? UpdatedTo { get; init; }

    /// <summary>
    /// 排序字段：id、driverNo、driverName、certificateType、certificateStatus、updatedAt、createdAt。
    /// 未指定时默认按 id 倒序。
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>
    /// 排序方向：asc 或 desc，默认 desc。
    /// </summary>
    public string? SortOrder { get; init; }
}

/// <summary>
/// 后台司机证件审核列表项（含司机与所属用户摘要；不含证件号码明文、密文与摘要）。
/// </summary>
public sealed class AdminDriverCertificateListItemDto
{
    public long Id { get; init; }

    public string CertificateNo { get; init; } = string.Empty;

    public long DriverId { get; init; }

    public string DriverNo { get; init; } = string.Empty;

    public string DriverName { get; init; } = string.Empty;

    /// <summary>
    /// 司机所属用户 ID。
    /// </summary>
    public long DriverUserId { get; init; }

    public string UserNo { get; init; } = string.Empty;

    public string UserNickname { get; init; } = string.Empty;

    /// <summary>
    /// 所属用户手机号（脱敏展示，如 138****8000；未登记时为 null）。
    /// </summary>
    public string? MaskedPhone { get; init; }

    /// <summary>
    /// 证件类型：1 身份证、2 驾驶证、3 从业资格证。
    /// </summary>
    public DriverCertificateType CertificateType { get; init; }

    /// <summary>
    /// 是否已设置证件号码。
    /// </summary>
    public bool HasCertificateNumber { get; init; }

    public long? FrontFileId { get; init; }

    public long? BackFileId { get; init; }

    public DateOnly? IssueDate { get; init; }

    public DateOnly? ExpiryDate { get; init; }

    /// <summary>
    /// 是否为当前版本。
    /// </summary>
    public bool IsCurrent { get; init; }

    /// <summary>
    /// 证件审核状态：1 未提交、2 待审核、3 已通过、4 已拒绝、5 已过期。
    /// </summary>
    public DriverCertificateStatus CertificateStatus { get; init; }

    /// <summary>
    /// 最近审核意见（证件行仅保留最近一条审核信息）。
    /// </summary>
    public string? AuditRemark { get; init; }

    public long? AuditedByUserId { get; init; }

    public DateTime? AuditedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// 并发令牌；审核通过/拒绝请求须原样回传。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 后台司机证件审核列表分页结果。
/// </summary>
public sealed class AdminDriverCertificatePageDto
{
    public IReadOnlyList<AdminDriverCertificateListItemDto> Items { get; init; }
        = Array.Empty<AdminDriverCertificateListItemDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 后台司机详情（司机档案、所属用户摘要与关联证件列表）。
/// </summary>
public sealed class AdminDriverDetailDto
{
    public long Id { get; init; }

    public string DriverNo { get; init; } = string.Empty;

    public long UserId { get; init; }

    public string UserNo { get; init; } = string.Empty;

    public string UserNickname { get; init; } = string.Empty;

    /// <summary>
    /// 所属用户账户状态：1 正常、2 禁用、3 注销。
    /// </summary>
    public UserStatus UserStatus { get; init; }

    /// <summary>
    /// 所属用户已绑定的登录身份（脱敏展示）。
    /// </summary>
    public IReadOnlyList<AdminUserIdentityDto> UserIdentities { get; init; }
        = Array.Empty<AdminUserIdentityDto>();

    public string DriverName { get; init; } = string.Empty;

    /// <summary>
    /// 当前司机状态：1 正常、2 禁用、3 注销。
    /// </summary>
    public DriverStatus DriverStatus { get; init; }

    /// <summary>
    /// 审核状态：1 未提交、2 待审核、3 已通过、4 已拒绝。
    /// </summary>
    public DriverAuditStatus AuditStatus { get; init; }

    public string? LastAuditRemark { get; init; }

    public long? LastAuditedByUserId { get; init; }

    public DateTime? LastAuditedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// 更新时间（状态变更、资料修改与审核操作均会刷新；后台作为「状态更新时间」展示）。
    /// </summary>
    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// 并发令牌；平台侧状态变更时必需。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>
    /// 该司机档案名下全部证件（当前版本在前、历史版本在后；无证件时为空列表）。
    /// </summary>
    public IReadOnlyList<AdminDriverCertificateDto> Certificates { get; init; }
        = Array.Empty<AdminDriverCertificateDto>();
}
/// <summary>
/// 后台货源列表查询请求。
/// </summary>
public sealed class AdminFreightQueryRequest
{
    /// <summary>
    /// 页码，从 1 开始。
    /// </summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>
    /// 每页数量，1 至 100。
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// 关键字：货源编号、货源标题、货物名称或货主昵称。
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// 货源状态筛选：1 草稿、2 待审核、3 招募中、4 已暂停、5 已下架、6 已过期、7 已成交。
    /// </summary>
    public FreightStatus? FreightStatus { get; init; }

    /// <summary>
    /// 货源审核状态筛选：1 未提交、2 待审核、3 已通过、4 已拒绝。
    /// </summary>
    public FreightAuditStatus? AuditStatus { get; init; }

    /// <summary>
    /// 排序字段：id、freightNo、freightStatus、auditStatus、freightVersion、publishedAt、createdAt、updatedAt。
    /// 未指定时默认按 id 倒序。
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>
    /// 排序方向：asc 或 desc，默认 desc。
    /// </summary>
    public string? SortOrder { get; init; }
}

/// <summary>
/// 后台货源列表项（不返回地址、联系人、联系电话等敏感信息；RowVersion 仅用于状态变更并发控制）。
/// </summary>
public sealed class AdminFreightListItemDto
{
    public long Id { get; init; }

    public string FreightNo { get; init; } = string.Empty;

    public long PublisherUserId { get; init; }

    public string PublisherNickname { get; init; } = string.Empty;

    public string FreightTitle { get; init; } = string.Empty;

    public string CargoName { get; init; } = string.Empty;

    public string? CargoType { get; init; }

    public decimal? Weight { get; init; }

    public byte? WeightUnit { get; init; }

    public decimal? Volume { get; init; }

    public byte? VolumeUnit { get; init; }

    public decimal? Quantity { get; init; }

    public byte? QuantityUnit { get; init; }

    /// <summary>
    /// 起点省编码（6 位行政区划代码）。
    /// </summary>
    public string OriginProvinceCode { get; init; } = string.Empty;

    /// <summary>
    /// 起点市编码（6 位行政区划代码）。
    /// </summary>
    public string OriginCityCode { get; init; } = string.Empty;

    public string? OriginDistrictCode { get; init; }

    /// <summary>
    /// 终点省编码（6 位行政区划代码）。
    /// </summary>
    public string DestinationProvinceCode { get; init; } = string.Empty;

    /// <summary>
    /// 终点市编码（6 位行政区划代码）。
    /// </summary>
    public string DestinationCityCode { get; init; } = string.Empty;

    public string? DestinationDistrictCode { get; init; }

    /// <summary>
    /// 装货时间类型：1 指定时间段、2 可协商、3 尽快装货。
    /// </summary>
    public FreightLoadingTimeType LoadingTimeType { get; init; }

    public DateTime? LoadingStartAt { get; init; }

    public DateTime? LoadingEndAt { get; init; }

    /// <summary>
    /// 计价方式：1 固定价格、2 司机报价、3 固定价格可议价。
    /// </summary>
    public FreightPricingType PricingType { get; init; }

    public decimal? ExpectedPrice { get; init; }

    public string CurrencyCode { get; init; } = "CNY";

    /// <summary>
    /// 可见范围：1 公开、2 仅指定司机可见、3 公开且指定司机优先。
    /// </summary>
    public FreightVisibilityType VisibilityType { get; init; }

    /// <summary>
    /// 货源状态：1 草稿、2 待审核、3 招募中、4 已暂停、5 已下架、6 已过期、7 已成交。
    /// </summary>
    public FreightStatus FreightStatus { get; init; }

    /// <summary>
    /// 审核状态：1 未提交、2 待审核、3 已通过、4 已拒绝。
    /// </summary>
    public FreightAuditStatus AuditStatus { get; init; }

    public int FreightVersion { get; init; }

    public string? LastAuditRemark { get; init; }

    public DateTime? LastAuditedAt { get; init; }

    public DateTime? PublishedAt { get; init; }

    public DateTime? ExpiresAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// 并发令牌：后台执行上架/下架时须原样携带。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 后台货源列表分页结果。
/// </summary>
public sealed class AdminFreightPageDto
{
    public IReadOnlyList<AdminFreightListItemDto> Items { get; init; }
        = Array.Empty<AdminFreightListItemDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}
