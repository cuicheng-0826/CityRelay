using CityRelay.Application.Admin;
using CityRelay.Application.Admin.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Admin;

/// <summary>
/// 平台后台数据列表查询服务实现。
/// 用户列表要求 RBAC_MANAGE，司机列表与司机证件列表要求 DRIVER_AUDIT，
/// 货源列表要求 FREIGHT_AUDIT（沿用既有货源权限码），订单（成交记录）列表要求 DEAL_MANAGE。
/// 被拒绝的查询写入失败审计后抛出 <see cref="UnauthorizedAccessException"/>。
/// </summary>
public sealed class AdminQueryService : IAdminQueryService
{
    private const int MaxPageSize = 100;
    private const int MaxKeywordLength = 100;

    private static readonly string[] UserSortFields =
    [
        "id", "userNo", "nickname", "userStatus", "createdAt", "lastLoginAt", "updatedAt"
    ];

    private static readonly string[] DriverSortFields =
    [
        "id", "driverNo", "driverName", "driverStatus", "auditStatus", "updatedAt", "createdAt"
    ];

    private static readonly string[] DealSortFields =
    [
        "id", "dealNo", "dealAmount", "dealStatus", "acceptedAt", "createdAt", "updatedAt"
    ];

    private static readonly string[] FreightSortFields =
    [
        "id", "freightNo", "freightStatus", "auditStatus", "freightVersion", "publishedAt", "createdAt", "updatedAt"
    ];

    private static readonly string[] DriverCertificateSortFields =
    [
        "id", "driverNo", "driverName", "certificateType", "certificateStatus", "updatedAt", "createdAt"
    ];

    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;
    private readonly SecurityCryptoService _crypto;

    public AdminQueryService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter,
        SecurityCryptoService crypto)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
        _crypto = crypto;
    }

    public async Task<AdminUserPageDto> GetUsersPageAsync(
        long operatorUserId,
        AdminUserQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(request.PageNumber, request.PageSize);
        ValidateOptionalEnum(request.UserStatus);
        var (sortField, descending) = ResolveSort(
            request.SortBy,
            request.SortOrder,
            UserSortFields,
            "id");

        await EnsureQueryPermissionAsync(
            operatorUserId,
            PlatformPermissionCodes.RbacManage,
            AuditLogCodes.Modules.Rbac,
            AuditLogCodes.ResourceTypes.User,
            "无权查询后台用户列表。",
            "无权查询后台用户列表，已拒绝。",
            cancellationToken);

        var query = _dbContext.Users.AsNoTracking();

        var keyword = NormalizeKeyword(request.Keyword);
        if (keyword is not null)
        {
            // 登录身份原值以密文保存，仅支持按完整值计算 HMAC 摘要后精确检索。
            var identityHash = ComputeIdentityHash(keyword);

            query = query.Where(x =>
                x.UserNo.Contains(keyword)
                || x.Nickname.Contains(keyword)
                || (identityHash != null
                    && x.Identities.Any(i => i.IdentityValueHash == identityHash)));
        }

        if (request.UserStatus.HasValue)
        {
            var status = request.UserStatus.Value;
            query = query.Where(x => x.UserStatus == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = ApplyUserSort(query, sortField, descending);

        var rows = await ordered
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Id,
                x.UserNo,
                x.Nickname,
                x.UserStatus,
                x.CreatedAt,
                x.LastLoginAt,
                x.UpdatedAt,
                x.RowVersion
            })
            .ToListAsync(cancellationToken);

        var userIds = rows.Select(x => x.Id).ToList();

        var identitiesByUser = new Dictionary<long, List<AdminUserIdentityDto>>();
        var roleCodesByUser = new Dictionary<long, List<string>>();

        if (userIds.Count > 0)
        {
            var identities = await _dbContext.UserIdentities
                .AsNoTracking()
                .Where(x => userIds.Contains(x.UserId))
                .OrderBy(x => x.Id)
                .ToListAsync(cancellationToken);

            foreach (var identity in identities)
            {
                if (!identitiesByUser.TryGetValue(identity.UserId, out var list))
                {
                    list = [];
                    identitiesByUser[identity.UserId] = list;
                }

                list.Add(new AdminUserIdentityDto
                {
                    ProviderCode = identity.ProviderCode,
                    ProviderAppScope = identity.ProviderAppScope,
                    MaskedValue = MaskIdentityValue(
                        identity.ProviderCode,
                        identity.IdentityValueCiphertext),
                    IsVerified = identity.IsVerified
                });
            }

            var roles = await (
                    from userRole in _dbContext.UserRoles.AsNoTracking()
                    join role in _dbContext.Roles.AsNoTracking()
                        on userRole.RoleId equals role.Id
                    where userIds.Contains(userRole.UserId)
                    orderby role.Id
                    select new { userRole.UserId, role.RoleCode })
                .ToListAsync(cancellationToken);

            foreach (var role in roles)
            {
                if (!roleCodesByUser.TryGetValue(role.UserId, out var list))
                {
                    list = [];
                    roleCodesByUser[role.UserId] = list;
                }

                if (!list.Contains(role.RoleCode, StringComparer.OrdinalIgnoreCase))
                {
                    list.Add(role.RoleCode);
                }
            }
        }

        var items = rows
            .Select(x => new AdminUserListItemDto
            {
                Id = x.Id,
                UserNo = x.UserNo,
                Nickname = x.Nickname,
                UserStatus = x.UserStatus,
                Identities = identitiesByUser.TryGetValue(x.Id, out var identities)
                    ? identities
                    : [],
                RoleCodes = roleCodesByUser.TryGetValue(x.Id, out var roleCodes)
                    ? roleCodes
                    : [],
                CreatedAt = x.CreatedAt,
                LastLoginAt = x.LastLoginAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToList();

        return new AdminUserPageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AdminDriverPageDto> GetDriversPageAsync(
        long operatorUserId,
        AdminDriverQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(request.PageNumber, request.PageSize);
        ValidateOptionalEnum(request.DriverStatus);
        ValidateOptionalEnum(request.AuditStatus);
        var (sortField, descending) = ResolveSort(
            request.SortBy,
            request.SortOrder,
            DriverSortFields,
            "id");

        await EnsureQueryPermissionAsync(
            operatorUserId,
            PlatformPermissionCodes.DriverAudit,
            AuditLogCodes.Modules.Driver,
            AuditLogCodes.ResourceTypes.Driver,
            "无权查询后台司机列表。",
            "无权查询后台司机列表，已拒绝。",
            cancellationToken);

        var query =
            from driver in _dbContext.Drivers.AsNoTracking()
            join user in _dbContext.Users.AsNoTracking()
                on driver.UserId equals user.Id
            select new DriverProjection
            {
                Driver = driver,
                UserNo = user.UserNo,
                UserNickname = user.Nickname
            };

        var keyword = NormalizeKeyword(request.Keyword);
        if (keyword is not null)
        {
            query = query.Where(x =>
                x.Driver.DriverNo.Contains(keyword)
                || x.Driver.DriverName.Contains(keyword)
                || x.UserNo.Contains(keyword)
                || x.UserNickname.Contains(keyword));
        }

        if (request.DriverStatus.HasValue)
        {
            var status = request.DriverStatus.Value;
            query = query.Where(x => x.Driver.DriverStatus == status);
        }

        if (request.AuditStatus.HasValue)
        {
            var auditStatus = request.AuditStatus.Value;
            query = query.Where(x => x.Driver.AuditStatus == auditStatus);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = ApplyDriverSort(query, sortField, descending);

        var items = await ordered
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new AdminDriverListItemDto
            {
                Id = x.Driver.Id,
                DriverNo = x.Driver.DriverNo,
                UserId = x.Driver.UserId,
                UserNo = x.UserNo,
                UserNickname = x.UserNickname,
                DriverName = x.Driver.DriverName,
                DriverStatus = x.Driver.DriverStatus,
                AuditStatus = x.Driver.AuditStatus,
                LastAuditRemark = x.Driver.LastAuditRemark,
                LastAuditedAt = x.Driver.LastAuditedAt,
                CreatedAt = x.Driver.CreatedAt,
                UpdatedAt = x.Driver.UpdatedAt,
                RowVersion = x.Driver.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new AdminDriverPageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AdminDriverDetailDto> GetDriverDetailAsync(
        long operatorUserId,
        long driverId,
        CancellationToken cancellationToken = default)
    {
        if (driverId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(driverId),
                "司机 ID 必须大于 0。");
        }

        await EnsureQueryPermissionAsync(
            operatorUserId,
            PlatformPermissionCodes.DriverAudit,
            AuditLogCodes.Modules.Driver,
            AuditLogCodes.ResourceTypes.Driver,
            "无权查看后台司机详情。",
            "无权查看后台司机详情，已拒绝。",
            cancellationToken);

        var row = await (
                from driver in _dbContext.Drivers.AsNoTracking()
                join user in _dbContext.Users.AsNoTracking()
                    on driver.UserId equals user.Id
                where driver.Id == driverId
                select new
                {
                    driver.Id,
                    driver.DriverNo,
                    driver.UserId,
                    UserNo = user.UserNo,
                    UserNickname = user.Nickname,
                    user.UserStatus,
                    driver.DriverName,
                    driver.DriverStatus,
                    driver.AuditStatus,
                    driver.LastAuditRemark,
                    driver.LastAuditedByUserId,
                    driver.LastAuditedAt,
                    driver.CreatedAt,
                    driver.UpdatedAt,
                    driver.RowVersion
                })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            throw new KeyNotFoundException("司机档案不存在。");
        }

        var identities = await _dbContext.UserIdentities
            .AsNoTracking()
            .Where(x => x.UserId == row.UserId)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var identityDtos = identities
            .Select(x => new AdminUserIdentityDto
            {
                ProviderCode = x.ProviderCode,
                ProviderAppScope = x.ProviderAppScope,
                MaskedValue = MaskIdentityValue(
                    x.ProviderCode,
                    x.IdentityValueCiphertext),
                IsVerified = x.IsVerified
            })
            .ToList();

        // 证件严格按当前司机 ID 过滤，当前版本在前，其余按创建时间倒序。
        var certificates = await _dbContext.DriverCertificates
            .AsNoTracking()
            .Where(x => x.DriverId == driverId)
            .OrderByDescending(x => x.IsCurrent)
            .ThenByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new AdminDriverCertificateDto
            {
                Id = x.Id,
                CertificateNo = x.CertificateNo,
                DriverId = x.DriverId,
                CertificateType = x.CertificateType,
                HasCertificateNumber =
                    x.CertificateNumberCiphertext != null,
                FrontFileId = x.FrontFileId,
                BackFileId = x.BackFileId,
                IssueDate = x.IssueDate,
                ExpiryDate = x.ExpiryDate,
                IsCurrent = x.IsCurrent,
                CertificateStatus = x.CertificateStatus,
                AuditedByUserId = x.AuditedByUserId,
                AuditedAt = x.AuditedAt,
                AuditRemark = x.AuditRemark,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return new AdminDriverDetailDto
        {
            Id = row.Id,
            DriverNo = row.DriverNo,
            UserId = row.UserId,
            UserNo = row.UserNo,
            UserNickname = row.UserNickname,
            UserStatus = row.UserStatus,
            UserIdentities = identityDtos,
            DriverName = row.DriverName,
            DriverStatus = row.DriverStatus,
            AuditStatus = row.AuditStatus,
            LastAuditRemark = row.LastAuditRemark,
            LastAuditedByUserId = row.LastAuditedByUserId,
            LastAuditedAt = row.LastAuditedAt,
            CreatedAt = row.CreatedAt,
            UpdatedAt = row.UpdatedAt,
            RowVersion = row.RowVersion,
            Certificates = certificates
        };
    }

    public async Task<AdminFreightPageDto> GetFreightsPageAsync(
        long operatorUserId,
        AdminFreightQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(request.PageNumber, request.PageSize);
        ValidateOptionalEnum(request.FreightStatus);
        ValidateOptionalEnum(request.AuditStatus);
        var (sortField, descending) = ResolveSort(
            request.SortBy,
            request.SortOrder,
            FreightSortFields,
            "id");

        await EnsureQueryPermissionAsync(
            operatorUserId,
            PlatformPermissionCodes.FreightAudit,
            AuditLogCodes.Modules.Freight,
            AuditLogCodes.ResourceTypes.Freight,
            "无权查询后台货源列表。",
            "无权查询后台货源列表，已拒绝。",
            cancellationToken);

        var query =
            from freight in _dbContext.Freights.AsNoTracking()
            join publisher in _dbContext.Users.AsNoTracking()
                on freight.PublisherUserId equals publisher.Id
            select new FreightProjection
            {
                Freight = freight,
                PublisherNickname = publisher.Nickname
            };

        var keyword = NormalizeKeyword(request.Keyword);
        if (keyword is not null)
        {
            query = query.Where(x =>
                x.Freight.FreightNo.Contains(keyword)
                || x.Freight.FreightTitle.Contains(keyword)
                || x.Freight.CargoName.Contains(keyword)
                || x.PublisherNickname.Contains(keyword));
        }

        if (request.FreightStatus.HasValue)
        {
            var status = request.FreightStatus.Value;
            query = query.Where(x => x.Freight.FreightStatus == status);
        }

        if (request.AuditStatus.HasValue)
        {
            var auditStatus = request.AuditStatus.Value;
            query = query.Where(x => x.Freight.AuditStatus == auditStatus);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = ApplyFreightSort(query, sortField, descending);

        var items = await ordered
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new AdminFreightListItemDto
            {
                Id = x.Freight.Id,
                FreightNo = x.Freight.FreightNo,
                PublisherUserId = x.Freight.PublisherUserId,
                PublisherNickname = x.PublisherNickname,
                FreightTitle = x.Freight.FreightTitle,
                CargoName = x.Freight.CargoName,
                CargoType = x.Freight.CargoType,
                Weight = x.Freight.Weight,
                WeightUnit = x.Freight.WeightUnit,
                Volume = x.Freight.Volume,
                VolumeUnit = x.Freight.VolumeUnit,
                Quantity = x.Freight.Quantity,
                QuantityUnit = x.Freight.QuantityUnit,
                OriginProvinceCode = x.Freight.OriginProvinceCode,
                OriginCityCode = x.Freight.OriginCityCode,
                OriginDistrictCode = x.Freight.OriginDistrictCode,
                DestinationProvinceCode = x.Freight.DestinationProvinceCode,
                DestinationCityCode = x.Freight.DestinationCityCode,
                DestinationDistrictCode = x.Freight.DestinationDistrictCode,
                LoadingTimeType = x.Freight.LoadingTimeType,
                LoadingStartAt = x.Freight.LoadingStartAt,
                LoadingEndAt = x.Freight.LoadingEndAt,
                PricingType = x.Freight.PricingType,
                ExpectedPrice = x.Freight.ExpectedPrice,
                CurrencyCode = x.Freight.CurrencyCode,
                VisibilityType = x.Freight.VisibilityType,
                FreightStatus = x.Freight.FreightStatus,
                AuditStatus = x.Freight.AuditStatus,
                FreightVersion = x.Freight.FreightVersion,
                LastAuditRemark = x.Freight.LastAuditRemark,
                LastAuditedAt = x.Freight.LastAuditedAt,
                PublishedAt = x.Freight.PublishedAt,
                ExpiresAt = x.Freight.ExpiresAt,
                CreatedAt = x.Freight.CreatedAt,
                UpdatedAt = x.Freight.UpdatedAt,
                RowVersion = x.Freight.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new AdminFreightPageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AdminDealPageDto> GetDealsPageAsync(
        long operatorUserId,
        AdminDealQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(request.PageNumber, request.PageSize);
        ValidateOptionalEnum(request.DealStatus);
        var (sortField, descending) = ResolveSort(
            request.SortBy,
            request.SortOrder,
            DealSortFields,
            "id");

        await EnsureQueryPermissionAsync(
            operatorUserId,
            PlatformPermissionCodes.DealManage,
            AuditLogCodes.Modules.Deal,
            AuditLogCodes.ResourceTypes.Deal,
            "无权查询后台订单列表。",
            "无权查询后台订单列表，已拒绝。",
            cancellationToken);

        var query =
            from deal in _dbContext.FreightDeals.AsNoTracking()
            join freight in _dbContext.Freights.AsNoTracking()
                on deal.FreightId equals freight.Id
            join publisher in _dbContext.Users.AsNoTracking()
                on deal.PublisherUserId equals publisher.Id
            join driver in _dbContext.Drivers.AsNoTracking()
                on deal.DriverId equals driver.Id
            join requester in _dbContext.Users.AsNoTracking()
                on deal.CloseRequestedByUserId equals (long?)requester.Id into requesters
            from requester in requesters.DefaultIfEmpty()
            select new DealProjection
            {
                Deal = deal,
                FreightNo = freight.FreightNo,
                PublisherNickname = publisher.Nickname,
                DriverName = driver.DriverName,
                DriverUserId = driver.UserId,
                RequesterNickname = requester != null ? requester.Nickname : null
            };

        var keyword = NormalizeKeyword(request.Keyword);
        if (keyword is not null)
        {
            query = query.Where(x =>
                x.Deal.DealNo.Contains(keyword)
                || x.FreightNo.Contains(keyword)
                || x.Deal.FreightTitleSnapshot.Contains(keyword)
                || x.Deal.CargoNameSnapshot.Contains(keyword)
                || x.Deal.VehiclePlateNumberSnapshot.Contains(keyword)
                || x.PublisherNickname.Contains(keyword)
                || x.DriverName.Contains(keyword));
        }

        if (request.DealStatus.HasValue)
        {
            var status = request.DealStatus.Value;
            query = query.Where(x => x.Deal.DealStatus == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = ApplyDealSort(query, sortField, descending);

        var items = await ordered
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new AdminDealListItemDto
            {
                Id = x.Deal.Id,
                DealNo = x.Deal.DealNo,
                FreightId = x.Deal.FreightId,
                FreightNo = x.FreightNo,
                FreightTitleSnapshot = x.Deal.FreightTitleSnapshot,
                CargoNameSnapshot = x.Deal.CargoNameSnapshot,
                PublisherUserId = x.Deal.PublisherUserId,
                PublisherNickname = x.PublisherNickname,
                DriverId = x.Deal.DriverId,
                DriverUserId = x.DriverUserId,
                DriverName = x.DriverName,
                VehicleId = x.Deal.VehicleId,
                VehiclePlateNumberSnapshot = x.Deal.VehiclePlateNumberSnapshot,
                VehicleTypeSnapshot = x.Deal.VehicleTypeSnapshot,
                DealAmount = x.Deal.DealAmount,
                CurrencyCode = x.Deal.CurrencyCode,
                DealStatus = x.Deal.DealStatus,
                CloseRequestedByUserId = x.Deal.CloseRequestedByUserId,
                CloseRequestedByNickname = x.RequesterNickname,
                CloseRequestedAt = x.Deal.CloseRequestedAt,
                CloseRequestReason = x.Deal.CloseRequestReason,
                AcceptedAt = x.Deal.AcceptedAt,
                ClosedAt = x.Deal.ClosedAt,
                CreatedAt = x.Deal.CreatedAt,
                UpdatedAt = x.Deal.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return new AdminDealPageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AdminDriverCertificatePageDto> GetDriverCertificatesPageAsync(
        long operatorUserId,
        AdminDriverCertificateQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(request.PageNumber, request.PageSize);
        ValidateOptionalEnum(request.CertificateStatus);
        var (sortField, descending) = ResolveSort(
            request.SortBy,
            request.SortOrder,
            DriverCertificateSortFields,
            "id");

        await EnsureQueryPermissionAsync(
            operatorUserId,
            PlatformPermissionCodes.DriverAudit,
            AuditLogCodes.Modules.Driver,
            AuditLogCodes.ResourceTypes.Driver,
            "无权查询司机证件审核列表。",
            "无权查询司机证件审核列表（缺少 DRIVER_AUDIT 权限），已拒绝。",
            cancellationToken);

        var query =
            from certificate in _dbContext.DriverCertificates.AsNoTracking()
            join driver in _dbContext.Drivers.AsNoTracking()
                on certificate.DriverId equals driver.Id
            join user in _dbContext.Users.AsNoTracking()
                on driver.UserId equals user.Id
            select new DriverCertificateProjection
            {
                Certificate = certificate,
                DriverNo = driver.DriverNo,
                DriverName = driver.DriverName,
                DriverUserId = driver.UserId,
                UserNo = user.UserNo,
                UserNickname = user.Nickname
            };

        var driverName = NormalizeKeyword(request.DriverName);
        if (driverName is not null)
        {
            query = query.Where(x => x.DriverName.Contains(driverName));
        }

        var phone = NormalizeKeyword(request.Phone);
        if (phone is not null)
        {
            // 登录身份原值以密文保存，仅支持按完整号码计算 HMAC 摘要后精确检索。
            var phoneHash = ComputeIdentityHash(phone);

            if (phoneHash is null)
            {
                // 关键字不满足手机号格式时直接返回空集。
                return new AdminDriverCertificatePageDto
                {
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize,
                    TotalCount = 0
                };
            }

            query = query.Where(x => _dbContext.UserIdentities
                .Any(i => i.UserId == x.DriverUserId
                    && i.IdentityValueHash == phoneHash));
        }

        if (request.CertificateStatus.HasValue)
        {
            var status = request.CertificateStatus.Value;
            query = query.Where(x => x.Certificate.CertificateStatus == status);
        }

        if (request.UpdatedFrom.HasValue)
        {
            var from = request.UpdatedFrom.Value;
            query = query.Where(x => x.Certificate.UpdatedAt >= from);
        }

        if (request.UpdatedTo.HasValue)
        {
            var to = request.UpdatedTo.Value;
            query = query.Where(x => x.Certificate.UpdatedAt <= to);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = ApplyDriverCertificateSort(query, sortField, descending);

        var rows = await ordered
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Certificate.Id,
                x.Certificate.CertificateNo,
                x.Certificate.DriverId,
                x.DriverNo,
                x.DriverName,
                x.DriverUserId,
                x.UserNo,
                x.UserNickname,
                x.Certificate.CertificateType,
                HasCertificateNumber = x.Certificate.CertificateNumberCiphertext != null,
                x.Certificate.FrontFileId,
                x.Certificate.BackFileId,
                x.Certificate.IssueDate,
                x.Certificate.ExpiryDate,
                x.Certificate.IsCurrent,
                x.Certificate.CertificateStatus,
                x.Certificate.AuditRemark,
                x.Certificate.AuditedByUserId,
                x.Certificate.AuditedAt,
                x.Certificate.CreatedAt,
                x.Certificate.UpdatedAt,
                x.Certificate.RowVersion
            })
            .ToListAsync(cancellationToken);

        // 批量脱敏所属用户手机号（仅 PHONE 身份）。
        var userIds = rows.Select(x => x.DriverUserId).Distinct().ToList();

        var phoneByUser = new Dictionary<long, string>();
        var phoneIdentities = await _dbContext.UserIdentities
            .AsNoTracking()
            .Where(x => userIds.Contains(x.UserId)
                && x.ProviderCode == "PHONE"
                && x.IdentityValueCiphertext != null)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var identity in phoneIdentities)
        {
            if (!phoneByUser.ContainsKey(identity.UserId))
            {
                phoneByUser[identity.UserId] = MaskIdentityValue(
                    identity.ProviderCode,
                    identity.IdentityValueCiphertext);
            }
        }

        var items = rows
            .Select(x => new AdminDriverCertificateListItemDto
            {
                Id = x.Id,
                CertificateNo = x.CertificateNo,
                DriverId = x.DriverId,
                DriverNo = x.DriverNo,
                DriverName = x.DriverName,
                DriverUserId = x.DriverUserId,
                UserNo = x.UserNo,
                UserNickname = x.UserNickname,
                MaskedPhone = phoneByUser.TryGetValue(x.DriverUserId, out var masked)
                    ? masked
                    : null,
                CertificateType = x.CertificateType,
                HasCertificateNumber = x.HasCertificateNumber,
                FrontFileId = x.FrontFileId,
                BackFileId = x.BackFileId,
                IssueDate = x.IssueDate,
                ExpiryDate = x.ExpiryDate,
                IsCurrent = x.IsCurrent,
                CertificateStatus = x.CertificateStatus,
                AuditRemark = x.AuditRemark,
                AuditedByUserId = x.AuditedByUserId,
                AuditedAt = x.AuditedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToList();

        return new AdminDriverCertificatePageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    private async Task EnsureQueryPermissionAsync(
        long operatorUserId,
        string permissionCode,
        string moduleCode,
        string resourceType,
        string deniedMessage,
        string summary,
        CancellationToken cancellationToken)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            permissionCode,
            cancellationToken);

        if (authorized)
        {
            return;
        }

        await _auditLogWriter.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = moduleCode,
                ActionCode = AuditLogCodes.Actions.AccessDenied,
                ResourceType = resourceType,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = summary
            },
            cancellationToken);

        throw new UnauthorizedAccessException(deniedMessage);
    }

    private static void ValidatePaging(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "页码必须大于等于 1。");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "每页数量必须在 1 到 100 之间。");
        }
    }

    private static void ValidateOptionalEnum<TEnum>(TEnum? value)
        where TEnum : struct, Enum
    {
        if (value.HasValue && !Enum.IsDefined(value.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "筛选取值非法。");
        }
    }

    private static string? NormalizeKeyword(string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return null;
        }

        var trimmed = keyword.Trim();

        return trimmed.Length > MaxKeywordLength
            ? trimmed[..MaxKeywordLength]
            : trimmed;
    }

    private static (string Field, bool Descending) ResolveSort(
        string? sortBy,
        string? sortOrder,
        IReadOnlyList<string> allowedFields,
        string defaultField)
    {
        var field = defaultField;

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            var normalized = sortBy.Trim();
            var matched = allowedFields.FirstOrDefault(
                x => string.Equals(x, normalized, StringComparison.OrdinalIgnoreCase));

            if (matched is null)
            {
                throw new ArgumentException("不支持的排序字段。");
            }

            field = matched;
        }

        var descending = true;

        if (!string.IsNullOrWhiteSpace(sortOrder))
        {
            var normalized = sortOrder.Trim();

            if (string.Equals(normalized, "asc", StringComparison.OrdinalIgnoreCase))
            {
                descending = false;
            }
            else if (string.Equals(normalized, "desc", StringComparison.OrdinalIgnoreCase))
            {
                descending = true;
            }
            else
            {
                throw new ArgumentException("排序方向只支持 asc 或 desc。");
            }
        }

        return (field, descending);
    }

    private static IOrderedQueryable<User> ApplyUserSort(
        IQueryable<User> query,
        string sortField,
        bool descending)
    {
        return sortField switch
        {
            "userNo" => descending
                ? query.OrderByDescending(x => x.UserNo)
                : query.OrderBy(x => x.UserNo),
            "nickname" => descending
                ? query.OrderByDescending(x => x.Nickname)
                : query.OrderBy(x => x.Nickname),
            "userStatus" => descending
                ? query.OrderByDescending(x => x.UserStatus).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.UserStatus).ThenBy(x => x.Id),
            "createdAt" => descending
                ? query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),
            "lastLoginAt" => descending
                ? query.OrderByDescending(x => x.LastLoginAt).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.LastLoginAt).ThenBy(x => x.Id),
            "updatedAt" => descending
                ? query.OrderByDescending(x => x.UpdatedAt).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.UpdatedAt).ThenBy(x => x.Id),
            _ => descending
                ? query.OrderByDescending(x => x.Id)
                : query.OrderBy(x => x.Id)
        };
    }

    private static IOrderedQueryable<DriverProjection> ApplyDriverSort(
        IQueryable<DriverProjection> query,
        string sortField,
        bool descending)
    {
        return sortField switch
        {
            "driverNo" => descending
                ? query.OrderByDescending(x => x.Driver.DriverNo)
                : query.OrderBy(x => x.Driver.DriverNo),
            "driverName" => descending
                ? query.OrderByDescending(x => x.Driver.DriverName).ThenByDescending(x => x.Driver.Id)
                : query.OrderBy(x => x.Driver.DriverName).ThenBy(x => x.Driver.Id),
            "driverStatus" => descending
                ? query.OrderByDescending(x => x.Driver.DriverStatus).ThenByDescending(x => x.Driver.Id)
                : query.OrderBy(x => x.Driver.DriverStatus).ThenBy(x => x.Driver.Id),
            "auditStatus" => descending
                ? query.OrderByDescending(x => x.Driver.AuditStatus).ThenByDescending(x => x.Driver.Id)
                : query.OrderBy(x => x.Driver.AuditStatus).ThenBy(x => x.Driver.Id),
            "updatedAt" => descending
                ? query.OrderByDescending(x => x.Driver.UpdatedAt).ThenByDescending(x => x.Driver.Id)
                : query.OrderBy(x => x.Driver.UpdatedAt).ThenBy(x => x.Driver.Id),
            "createdAt" => descending
                ? query.OrderByDescending(x => x.Driver.CreatedAt).ThenByDescending(x => x.Driver.Id)
                : query.OrderBy(x => x.Driver.CreatedAt).ThenBy(x => x.Driver.Id),
            _ => descending
                ? query.OrderByDescending(x => x.Driver.Id)
                : query.OrderBy(x => x.Driver.Id)
        };
    }

    private static IOrderedQueryable<FreightProjection> ApplyFreightSort(
        IQueryable<FreightProjection> query,
        string sortField,
        bool descending)
    {
        return sortField switch
        {
            "freightNo" => descending
                ? query.OrderByDescending(x => x.Freight.FreightNo)
                : query.OrderBy(x => x.Freight.FreightNo),
            "freightStatus" => descending
                ? query.OrderByDescending(x => x.Freight.FreightStatus).ThenByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.FreightStatus).ThenBy(x => x.Freight.Id),
            "auditStatus" => descending
                ? query.OrderByDescending(x => x.Freight.AuditStatus).ThenByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.AuditStatus).ThenBy(x => x.Freight.Id),
            "freightVersion" => descending
                ? query.OrderByDescending(x => x.Freight.FreightVersion).ThenByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.FreightVersion).ThenBy(x => x.Freight.Id),
            "publishedAt" => descending
                ? query.OrderByDescending(x => x.Freight.PublishedAt).ThenByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.PublishedAt).ThenBy(x => x.Freight.Id),
            "createdAt" => descending
                ? query.OrderByDescending(x => x.Freight.CreatedAt).ThenByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.CreatedAt).ThenBy(x => x.Freight.Id),
            "updatedAt" => descending
                ? query.OrderByDescending(x => x.Freight.UpdatedAt).ThenByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.UpdatedAt).ThenBy(x => x.Freight.Id),
            _ => descending
                ? query.OrderByDescending(x => x.Freight.Id)
                : query.OrderBy(x => x.Freight.Id)
        };
    }

    private static IOrderedQueryable<DealProjection> ApplyDealSort(
        IQueryable<DealProjection> query,
        string sortField,
        bool descending)
    {
        return sortField switch
        {
            "dealNo" => descending
                ? query.OrderByDescending(x => x.Deal.DealNo)
                : query.OrderBy(x => x.Deal.DealNo),
            "dealAmount" => descending
                ? query.OrderByDescending(x => x.Deal.DealAmount).ThenByDescending(x => x.Deal.Id)
                : query.OrderBy(x => x.Deal.DealAmount).ThenBy(x => x.Deal.Id),
            "dealStatus" => descending
                ? query.OrderByDescending(x => x.Deal.DealStatus).ThenByDescending(x => x.Deal.Id)
                : query.OrderBy(x => x.Deal.DealStatus).ThenBy(x => x.Deal.Id),
            "acceptedAt" => descending
                ? query.OrderByDescending(x => x.Deal.AcceptedAt).ThenByDescending(x => x.Deal.Id)
                : query.OrderBy(x => x.Deal.AcceptedAt).ThenBy(x => x.Deal.Id),
            "createdAt" => descending
                ? query.OrderByDescending(x => x.Deal.CreatedAt).ThenByDescending(x => x.Deal.Id)
                : query.OrderBy(x => x.Deal.CreatedAt).ThenBy(x => x.Deal.Id),
            "updatedAt" => descending
                ? query.OrderByDescending(x => x.Deal.UpdatedAt).ThenByDescending(x => x.Deal.Id)
                : query.OrderBy(x => x.Deal.UpdatedAt).ThenBy(x => x.Deal.Id),
            _ => descending
                ? query.OrderByDescending(x => x.Deal.Id)
                : query.OrderBy(x => x.Deal.Id)
        };
    }

    private static IOrderedQueryable<DriverCertificateProjection> ApplyDriverCertificateSort(
        IQueryable<DriverCertificateProjection> query,
        string sortField,
        bool descending)
    {
        return sortField switch
        {
            "driverNo" => descending
                ? query.OrderByDescending(x => x.DriverNo).ThenByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.DriverNo).ThenBy(x => x.Certificate.Id),
            "driverName" => descending
                ? query.OrderByDescending(x => x.DriverName).ThenByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.DriverName).ThenBy(x => x.Certificate.Id),
            "certificateType" => descending
                ? query.OrderByDescending(x => x.Certificate.CertificateType).ThenByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.Certificate.CertificateType).ThenBy(x => x.Certificate.Id),
            "certificateStatus" => descending
                ? query.OrderByDescending(x => x.Certificate.CertificateStatus).ThenByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.Certificate.CertificateStatus).ThenBy(x => x.Certificate.Id),
            "updatedAt" => descending
                ? query.OrderByDescending(x => x.Certificate.UpdatedAt).ThenByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.Certificate.UpdatedAt).ThenBy(x => x.Certificate.Id),
            "createdAt" => descending
                ? query.OrderByDescending(x => x.Certificate.CreatedAt).ThenByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.Certificate.CreatedAt).ThenBy(x => x.Certificate.Id),
            _ => descending
                ? query.OrderByDescending(x => x.Certificate.Id)
                : query.OrderBy(x => x.Certificate.Id)
        };
    }

    private byte[]? ComputeIdentityHash(string keyword)
    {
        try
        {
            return _crypto.ComputeIdentityHmac(keyword);
        }
        catch (ArgumentException)
        {
            // 关键字不满足身份值要求时仅按编号/昵称检索。
            return null;
        }
    }

    private string MaskIdentityValue(string providerCode, byte[]? ciphertext)
    {
        if (ciphertext is null || ciphertext.Length == 0)
        {
            return "(未登记原值)";
        }

        string value;

        try
        {
            value = _crypto.DecryptSensitive(ciphertext);
        }
        catch (Exception)
        {
            return "(无法解密)";
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return "(未登记原值)";
        }

        var trimmed = value.Trim();

        if (trimmed.Length >= 7
            && string.Equals(providerCode, "PHONE", StringComparison.OrdinalIgnoreCase))
        {
            return $"{trimmed[..3]}****{trimmed[^4..]}";
        }

        var atIndex = trimmed.IndexOf('@');

        if (atIndex > 0 && atIndex < trimmed.Length - 1)
        {
            var local = trimmed[..atIndex];
            var domain = trimmed[(atIndex + 1)..];
            var visible = local.Length <= 1 ? "*" : local[..1];
            return $"{visible}***@{domain}";
        }

        if (trimmed.Length <= 2)
        {
            return "***";
        }

        return $"{trimmed[..1]}***{trimmed[^1..]}";
    }

    /// <summary>
    /// 司机列表查询的中间投影（与 EF 查询形状一致，供排序方法复用）。
    /// </summary>
    private sealed class DriverProjection
    {
        public Driver Driver { get; set; } = null!;

        public string UserNo { get; set; } = string.Empty;

        public string UserNickname { get; set; } = string.Empty;
    }

    /// <summary>
    /// 司机证件审核列表查询的中间投影（与 EF 查询形状一致，供排序方法复用）。
    /// </summary>
    private sealed class DriverCertificateProjection
    {
        public DriverCertificate Certificate { get; set; } = null!;

        public string DriverNo { get; set; } = string.Empty;

        public string DriverName { get; set; } = string.Empty;

        public long DriverUserId { get; set; }

        public string UserNo { get; set; } = string.Empty;

        public string UserNickname { get; set; } = string.Empty;
    }

    /// <summary>
    /// 货源列表查询的中间投影（与 EF 查询形状一致，供排序方法复用）。
    /// </summary>
    private sealed class FreightProjection
    {
        public Freight Freight { get; set; } = null!;

        public string PublisherNickname { get; set; } = string.Empty;
    }

    /// <summary>
    /// 订单列表查询的中间投影（与 EF 查询形状一致，供排序方法复用）。
    /// </summary>
    private sealed class DealProjection
    {
        public FreightDeal Deal { get; set; } = null!;

        public string FreightNo { get; set; } = string.Empty;

        public string PublisherNickname { get; set; } = string.Empty;

        public string DriverName { get; set; } = string.Empty;

        public long DriverUserId { get; set; }

        public string? RequesterNickname { get; set; }
    }
}
