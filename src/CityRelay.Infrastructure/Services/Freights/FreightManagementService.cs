using System.Data;
using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Quotations;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源档案管理服务实现（DB06）。
/// </summary>
public sealed class FreightManagementService : IFreightManagementService
{
    private const int MaxTitleLength = 100;
    private const int MaxCargoNameLength = 100;
    private const int MaxCargoDescriptionLength = 1000;
    private const int MaxCargoTypeLength = 50;
    private const int MaxContactNameLength = 50;
    private const int MaxPageSize = 100;

    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _cryptoService;
    private readonly QuotationRecordWriter _quotationRecordWriter;

    public FreightManagementService(
        CityRelayDbContext dbContext,
        SecurityCryptoService cryptoService,
        QuotationRecordWriter quotationRecordWriter)
    {
        _dbContext = dbContext;
        _cryptoService = cryptoService;
        _quotationRecordWriter = quotationRecordWriter;
    }

    public async Task<long> CreateAsync(
        long publisherUserId,
        CreateFreightRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var publisher = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == publisherUserId, cancellationToken);

        if (publisher is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (publisher.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException(
                "当前账号不可用，不能发布货源。");
        }

        var validated = ValidateRequest(request);

        var now = DateTime.UtcNow;

        var freight = new Freight
        {
            FreightNo = GenerateFreightNo(),
            PublisherUserId = publisherUserId,
            FreightTitle = validated.Title,
            CargoName = validated.CargoName,
            CargoDescription = validated.CargoDescription,
            CargoType = validated.CargoType,
            Weight = request.Weight,
            WeightUnit = request.WeightUnit,
            Volume = request.Volume,
            VolumeUnit = request.VolumeUnit,
            Quantity = request.Quantity,
            QuantityUnit = request.QuantityUnit,
            OriginProvinceCode = validated.OriginProvinceCode,
            OriginCityCode = validated.OriginCityCode,
            OriginDistrictCode = NormalizeOptional(request.OriginDistrictCode),
            OriginAddressCiphertext = EncryptOptional(request.OriginAddress),
            DestinationProvinceCode = validated.DestinationProvinceCode,
            DestinationCityCode = validated.DestinationCityCode,
            DestinationDistrictCode =
                NormalizeOptional(request.DestinationDistrictCode),
            DestinationAddressCiphertext =
                EncryptOptional(request.DestinationAddress),
            LoadingContactName =
                NormalizeOptional(request.LoadingContactName),
            LoadingContactPhoneCiphertext =
                EncryptOptional(request.LoadingContactPhone),
            UnloadingContactName =
                NormalizeOptional(request.UnloadingContactName),
            UnloadingContactPhoneCiphertext =
                EncryptOptional(request.UnloadingContactPhone),
            LoadingTimeType = request.LoadingTimeType,
            LoadingStartAt = request.LoadingStartAt,
            LoadingEndAt = request.LoadingEndAt,
            RequiredVehicleType = request.RequiredVehicleType,
            RequiredVehicleLength = request.RequiredVehicleLength,
            RequiredLoadWeight = request.RequiredLoadWeight,
            PricingType = request.PricingType,
            ExpectedPrice = request.ExpectedPrice,
            CurrencyCode = validated.CurrencyCode,
            VisibilityType = request.VisibilityType,
            FreightStatus = FreightStatus.Draft,
            AuditStatus = FreightAuditStatus.NotSubmitted,
            FreightVersion = 1,
            LastAuditRemark = null,
            LastAuditedByUserId = null,
            LastAuditedAt = null,
            PublishedAt = null,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Freights.Add(freight);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return freight.Id;
    }

    public async Task<FreightDto?> GetOwnFreightAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var freight = await _dbContext.Freights
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            return null;
        }

        return MapToDto(freight, includeAllSensitive: true);
    }

    public async Task UpdateAsync(
        long publisherUserId,
        long freightId,
        UpdateFreightRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var validated = ValidateRequest(request);

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        if (freight.FreightStatus == FreightStatus.Dealed)
        {
            throw new InvalidOperationException(
                "已成交货源不能修改影响成交条件的字段。");
        }

        // 变更字段集合，用于判断是否需要递增业务版本。
        var changedFields = new List<string>();

        if (!string.Equals(
                freight.FreightTitle,
                validated.Title,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.FreightTitle));
        }

        if (!string.Equals(
                freight.CargoName,
                validated.CargoName,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.CargoName));
        }

        if (!string.Equals(
                freight.CargoDescription,
                validated.CargoDescription,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.CargoDescription));
        }

        if (!string.Equals(
                freight.CargoType,
                validated.CargoType,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.CargoType));
        }

        if (freight.Weight != request.Weight)
        {
            changedFields.Add(nameof(Freight.Weight));
        }

        if (freight.WeightUnit != request.WeightUnit)
        {
            changedFields.Add(nameof(Freight.WeightUnit));
        }

        if (freight.Volume != request.Volume)
        {
            changedFields.Add(nameof(Freight.Volume));
        }

        if (freight.VolumeUnit != request.VolumeUnit)
        {
            changedFields.Add(nameof(Freight.VolumeUnit));
        }

        if (freight.Quantity != request.Quantity)
        {
            changedFields.Add(nameof(Freight.Quantity));
        }

        if (freight.QuantityUnit != request.QuantityUnit)
        {
            changedFields.Add(nameof(Freight.QuantityUnit));
        }

        if (!string.Equals(
                freight.OriginProvinceCode,
                validated.OriginProvinceCode,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.OriginProvinceCode));
        }

        if (!string.Equals(
                freight.OriginCityCode,
                validated.OriginCityCode,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.OriginCityCode));
        }

        if (!string.Equals(
                freight.OriginDistrictCode,
                NormalizeOptional(request.OriginDistrictCode),
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.OriginDistrictCode));
        }

        if (!string.Equals(
                freight.DestinationProvinceCode,
                validated.DestinationProvinceCode,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.DestinationProvinceCode));
        }

        if (!string.Equals(
                freight.DestinationCityCode,
                validated.DestinationCityCode,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.DestinationCityCode));
        }

        if (!string.Equals(
                freight.DestinationDistrictCode,
                NormalizeOptional(request.DestinationDistrictCode),
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.DestinationDistrictCode));
        }

        if (freight.LoadingTimeType != request.LoadingTimeType
            || freight.LoadingStartAt != request.LoadingStartAt
            || freight.LoadingEndAt != request.LoadingEndAt)
        {
            changedFields.Add(nameof(Freight.LoadingTimeType));
        }

        if (freight.RequiredVehicleType != request.RequiredVehicleType)
        {
            changedFields.Add(nameof(Freight.RequiredVehicleType));
        }

        if (freight.RequiredVehicleLength != request.RequiredVehicleLength)
        {
            changedFields.Add(nameof(Freight.RequiredVehicleLength));
        }

        if (freight.RequiredLoadWeight != request.RequiredLoadWeight)
        {
            changedFields.Add(nameof(Freight.RequiredLoadWeight));
        }

        if (freight.PricingType != request.PricingType
            || freight.ExpectedPrice != request.ExpectedPrice)
        {
            changedFields.Add(nameof(Freight.PricingType));
        }

        if (!string.Equals(
                freight.CurrencyCode,
                validated.CurrencyCode,
                StringComparison.Ordinal))
        {
            changedFields.Add(nameof(Freight.CurrencyCode));
        }

        var requiresVersionIncrement =
            FreightValidationRules.RequiresVersionIncrement(changedFields);

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(
                requiresVersionIncrement
                    ? IsolationLevel.Serializable
                    : IsolationLevel.ReadCommitted,
                cancellationToken);

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(freight)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        freight.FreightTitle = validated.Title;
        freight.CargoName = validated.CargoName;
        freight.CargoDescription = validated.CargoDescription;
        freight.CargoType = validated.CargoType;
        freight.Weight = request.Weight;
        freight.WeightUnit = request.WeightUnit;
        freight.Volume = request.Volume;
        freight.VolumeUnit = request.VolumeUnit;
        freight.Quantity = request.Quantity;
        freight.QuantityUnit = request.QuantityUnit;
        freight.OriginProvinceCode = validated.OriginProvinceCode;
        freight.OriginCityCode = validated.OriginCityCode;
        freight.OriginDistrictCode =
            NormalizeOptional(request.OriginDistrictCode);
        freight.DestinationProvinceCode = validated.DestinationProvinceCode;
        freight.DestinationCityCode = validated.DestinationCityCode;
        freight.DestinationDistrictCode =
            NormalizeOptional(request.DestinationDistrictCode);
        freight.LoadingTimeType = request.LoadingTimeType;
        freight.LoadingStartAt = request.LoadingStartAt;
        freight.LoadingEndAt = request.LoadingEndAt;
        freight.RequiredVehicleType = request.RequiredVehicleType;
        freight.RequiredVehicleLength = request.RequiredVehicleLength;
        freight.RequiredLoadWeight = request.RequiredLoadWeight;
        freight.PricingType = request.PricingType;
        freight.ExpectedPrice = request.ExpectedPrice;
        freight.CurrencyCode = validated.CurrencyCode;
        freight.VisibilityType = request.VisibilityType;
        freight.ExpiresAt = request.ExpiresAt;
        freight.UpdatedAt = DateTime.UtcNow;

        // 敏感字段：请求未提供时保持原值，避免清空已有密文。
        if (request.OriginAddress is not null)
        {
            freight.OriginAddressCiphertext =
                EncryptOptional(request.OriginAddress);
        }

        if (request.DestinationAddress is not null)
        {
            freight.DestinationAddressCiphertext =
                EncryptOptional(request.DestinationAddress);
        }

        if (request.LoadingContactPhone is not null)
        {
            freight.LoadingContactPhoneCiphertext =
                EncryptOptional(request.LoadingContactPhone);
        }

        if (request.UnloadingContactPhone is not null)
        {
            freight.UnloadingContactPhoneCiphertext =
                EncryptOptional(request.UnloadingContactPhone);
        }

        var oldVersion = freight.FreightVersion;

        if (requiresVersionIncrement)
        {
            // FreightVersion 属于唯一键 UQ_Freights_DealMatch，
            // 并被成交记录复合外键 FK_FreightDeals_FreightPublisherVersion 引用，
            // EF Core 的变更跟踪禁止直接修改键属性，
            // 因此版本递增改用带并发谓词的 ExecuteUpdate。
            // 该语句与后续 SaveChanges 处于同一事务，任一环节失败整体回滚。
            await InvalidateActiveQuotationsAsync(
                freight.Id,
                oldVersion,
                cancellationToken);
        }

        // 已取消管理员审核：修改货源不再重置审核状态，已上架货源保持上架；
        // 影响报价条件的字段变更仍按版本机制递增版本并失效旧报价。
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (requiresVersionIncrement)
        {
            // SaveChanges 已推进 rowversion 并刷新跟踪实体，
            // 因此并发谓词必须使用刷新后的令牌。
            var currentRowVersion = freight.RowVersion;

            var affected = await _dbContext.Freights
                .Where(x =>
                    x.Id == freightId
                    && x.RowVersion == currentRowVersion)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.FreightVersion,
                            x => x.FreightVersion + 1)
                        .SetProperty(
                            x => x.UpdatedAt,
                            x => DateTime.UtcNow),
                    cancellationToken);

            if (affected == 0)
            {
                throw new DbUpdateConcurrencyException(
                    "货源已被其他操作修改，请刷新后重试。");
            }

            // ExecuteUpdate 不刷新跟踪实体。
            // 此处不能调用 ReloadAsync：EF 在回填属于唯一键的属性时会触发键保护异常。
            // 分离跟踪实体并同步最新版本号，避免同一请求后续保存覆盖数据库中的版本。
            _dbContext.Entry(freight).State = EntityState.Detached;
            freight.FreightVersion = oldVersion + 1;
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(
        long publisherUserId,
        long freightId,
        ChangeFreightStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        if (!Enum.IsDefined(request.TargetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        if (freight.FreightStatus == request.TargetStatus)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var isPublishing = false;

        switch (request.TargetStatus)
        {
            case FreightStatus.Paused:
                EnsureCurrentStatus(freight, FreightStatus.Recruiting, "暂停");

                break;

            case FreightStatus.Recruiting:
                if (freight.FreightStatus == FreightStatus.Paused)
                {
                    // 暂停后恢复，不改变审核状态与发布时间。
                    break;
                }

                if (freight.FreightStatus is not (FreightStatus.Draft
                    or FreightStatus.Offline
                    or FreightStatus.PendingAudit))
                {
                    throw new InvalidOperationException(
                        "当前货源状态不允许上架或恢复。");
                }

                if (freight.ExpiresAt.HasValue && freight.ExpiresAt.Value <= now)
                {
                    throw new InvalidOperationException(
                        "货源已过期，不能上架。");
                }

                if (freight.VisibilityType == FreightVisibilityType.AssignedDriversOnly)
                {
                    var hasTarget = await _dbContext.FreightTargets
                        .AnyAsync(
                            x => x.FreightId == freightId,
                            cancellationToken);

                    if (!hasTarget)
                    {
                        throw new InvalidOperationException(
                            "指定司机可见的货源必须至少指定一位司机。");
                    }
                }

                isPublishing = true;

                break;

            case FreightStatus.Offline:
                if (freight.FreightStatus is not (FreightStatus.Draft
                    or FreightStatus.PendingAudit
                    or FreightStatus.Recruiting
                    or FreightStatus.Paused))
                {
                    throw new InvalidOperationException(
                        "当前货源状态不允许下架。");
                }

                break;

            case FreightStatus.Expired:
                if (freight.FreightStatus is not (FreightStatus.Recruiting
                    or FreightStatus.Paused))
                {
                    throw new InvalidOperationException(
                        "当前货源状态不允许置为过期。");
                }

                if (!freight.ExpiresAt.HasValue
                    || freight.ExpiresAt.Value > now)
                {
                    throw new InvalidOperationException(
                        "货源有效期尚未到期，不能置为过期。");
                }

                break;

            default:
                throw new InvalidOperationException(
                    "仅支持上架、暂停、恢复、下架与置过期状态变更。");
        }

        _dbContext.Entry(freight)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        freight.FreightStatus = request.TargetStatus;
        freight.UpdatedAt = now;

        if (isPublishing)
        {
            // 取消管理员审核后由发布人自行上架：
            // 审核状态直接视为通过，首次上架写入发布时间，并记录一条上架历史。
            var previousAuditStatus = freight.AuditStatus;

            freight.AuditStatus = FreightAuditStatus.Approved;
            freight.PublishedAt ??= now;

            _dbContext.FreightAuditRecords.Add(
                new FreightAuditRecord
                {
                    AuditRecordNo = GenerateAuditRecordNo(),
                    FreightId = freight.Id,
                    FreightVersion = freight.FreightVersion,
                    AuditAction = AuditActionType.Approved,
                    PreviousAuditStatus = previousAuditStatus,
                    CurrentAuditStatus = FreightAuditStatus.Approved,
                    AuditRemark = "发布人自行上架。",
                    OperatorUserId = publisherUserId,
                    OperatorType = AuditOperatorType.NormalUser,
                    CreatedAt = now
                });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<FreightPageDto> GetOwnFreightsAsync(
        long publisherUserId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        var query = _dbContext.Freights
            .AsNoTracking()
            .Where(x => x.PublisherUserId == publisherUserId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new FreightListItemDto
            {
                Id = x.Id,
                FreightNo = x.FreightNo,
                FreightTitle = x.FreightTitle,
                CargoName = x.CargoName,
                OriginProvinceCode = x.OriginProvinceCode,
                OriginCityCode = x.OriginCityCode,
                DestinationProvinceCode = x.DestinationProvinceCode,
                DestinationCityCode = x.DestinationCityCode,
                LoadingTimeType = x.LoadingTimeType,
                PricingType = x.PricingType,
                ExpectedPrice = x.ExpectedPrice,
                CurrencyCode = x.CurrencyCode,
                VisibilityType = x.VisibilityType,
                FreightStatus = x.FreightStatus,
                AuditStatus = x.AuditStatus,
                FreightVersion = x.FreightVersion,
                PublishedAt = x.PublishedAt,
                ExpiresAt = x.ExpiresAt
            })
            .ToListAsync(cancellationToken);

        return new FreightPageDto
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// 失效旧版本未完成报价并写入报价历史。
    /// </summary>
    private async Task InvalidateActiveQuotationsAsync(
        long freightId,
        int oldVersion,
        CancellationToken cancellationToken)
    {
        var quotations = await _dbContext.Quotations
            .Where(x =>
                x.FreightId == freightId &&
                x.FreightVersion == oldVersion &&
                x.IsActive &&
                (x.QuotationStatus == QuotationStatus.PendingShipperConfirmation
                    || x.QuotationStatus == QuotationStatus.Negotiating))
            .ToListAsync(cancellationToken);

        if (quotations.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;

        foreach (var quotation in quotations)
        {
            // 历史序号必须并发安全：
            // 委托统一写入器锁定报价主记录后分配序号，
            // 不使用无锁的 MAX(SequenceNumber)+1。
            var sequenceNumber =
                await _quotationRecordWriter.AllocateSequenceNumberAsync(
                    quotation.Id,
                    cancellationToken);

            var previousStatus = quotation.QuotationStatus;

            quotation.QuotationStatus = QuotationStatus.Invalidated;
            quotation.InvalidatedAt = now;
            quotation.IsActive = false;
            quotation.UpdatedAt = now;

            _quotationRecordWriter.Write(
                quotation.Id,
                sequenceNumber,
                oldVersion,
                QuotationActionType.SystemInvalidated,
                quotation.QuotationAmount,
                quotation.QuotationAmount,
                (byte)previousStatus,
                (byte)QuotationStatus.Invalidated,
                null,
                OperatorType.System,
                "货源版本变更，报价自动失效。",
                now);
        }
    }

    private static void EnsureCurrentStatus(
        Freight freight,
        FreightStatus expected,
        string actionName)
    {
        if (freight.FreightStatus != expected)
        {
            throw new InvalidOperationException(
                $"只有{expected switch
                {
                    FreightStatus.Recruiting => "招募中",
                    FreightStatus.Paused => "暂停",
                    _ => expected.ToString()
                }}状态的货源才能{actionName}。");
        }
    }

    private static ValidatedFreightRequest ValidateRequest(
        CreateFreightRequest request)
    {
        return ValidateCore(
            request.FreightTitle,
            request.CargoName,
            request.CargoDescription,
            request.CargoType,
            request.LoadingContactName,
            request.UnloadingContactName,
            request.OriginProvinceCode,
            request.OriginCityCode,
            request.DestinationProvinceCode,
            request.DestinationCityCode,
            request.Weight,
            request.WeightUnit,
            request.Volume,
            request.VolumeUnit,
            request.Quantity,
            request.QuantityUnit,
            request.LoadingTimeType,
            request.LoadingStartAt,
            request.LoadingEndAt,
            request.PricingType,
            request.ExpectedPrice,
            request.CurrencyCode,
            request.VisibilityType);
    }

    private static ValidatedFreightRequest ValidateRequest(
        UpdateFreightRequest request)
    {
        return ValidateCore(
            request.FreightTitle,
            request.CargoName,
            request.CargoDescription,
            request.CargoType,
            request.LoadingContactName,
            request.UnloadingContactName,
            request.OriginProvinceCode,
            request.OriginCityCode,
            request.DestinationProvinceCode,
            request.DestinationCityCode,
            request.Weight,
            request.WeightUnit,
            request.Volume,
            request.VolumeUnit,
            request.Quantity,
            request.QuantityUnit,
            request.LoadingTimeType,
            request.LoadingStartAt,
            request.LoadingEndAt,
            request.PricingType,
            request.ExpectedPrice,
            request.CurrencyCode,
            request.VisibilityType);
    }

    private static ValidatedFreightRequest ValidateCore(
        string freightTitle,
        string cargoName,
        string? cargoDescription,
        string? cargoType,
        string? loadingContactName,
        string? unloadingContactName,
        string originProvinceCode,
        string originCityCode,
        string destinationProvinceCode,
        string destinationCityCode,
        decimal? weight,
        byte? weightUnit,
        decimal? volume,
        byte? volumeUnit,
        decimal? quantity,
        byte? quantityUnit,
        FreightLoadingTimeType loadingTimeType,
        DateTime? loadingStartAt,
        DateTime? loadingEndAt,
        FreightPricingType pricingType,
        decimal? expectedPrice,
        string? currencyCode,
        FreightVisibilityType visibilityType)
    {
        var title = RequireText(freightTitle, "货源标题", MaxTitleLength);
        var name = RequireText(cargoName, "货物名称", MaxCargoNameLength);

        // 枚举取值必须落在基线 CHECK 约束允许的范围内，
        // 避免默认值 0 之类的非法取值写入数据库。
        EnsureEnumDefined(
            loadingTimeType,
            nameof(loadingTimeType),
            "装货时间类型",
            "1 指定时间段、2 时间可协商、3 尽快装货");

        EnsureEnumDefined(
            pricingType,
            nameof(pricingType),
            "定价模式",
            "1 固定价格、2 司机自由报价、3 固定价格可议价");

        EnsureEnumDefined(
            visibilityType,
            nameof(visibilityType),
            "货源可见范围",
            "1 公开、2 仅指定司机可见、3 公开并指定司机优先");

        var description = NormalizeOptional(cargoDescription);

        if (description is not null
            && description.Length > MaxCargoDescriptionLength)
        {
            throw new ArgumentException(
                $"货物描述长度不能超过 {MaxCargoDescriptionLength} 个字符。");
        }

        var cargoTypeText = NormalizeOptional(cargoType);

        if (cargoTypeText is not null
            && cargoTypeText.Length > MaxCargoTypeLength)
        {
            throw new ArgumentException(
                $"货物类型长度不能超过 {MaxCargoTypeLength} 个字符。");
        }

        var loadingName = NormalizeOptional(loadingContactName);

        if (loadingName is not null && loadingName.Length > MaxContactNameLength)
        {
            throw new ArgumentException(
                $"装货联系人长度不能超过 {MaxContactNameLength} 个字符。");
        }

        var unloadingName = NormalizeOptional(unloadingContactName);

        if (unloadingName is not null
            && unloadingName.Length > MaxContactNameLength)
        {
            throw new ArgumentException(
                $"卸货联系人长度不能超过 {MaxContactNameLength} 个字符。");
        }

        FreightValidationRules.ValidateQuantityPair("重量", weight, weightUnit);
        FreightValidationRules.ValidateQuantityPair("体积", volume, volumeUnit);
        FreightValidationRules.ValidateQuantityPair("数量", quantity, quantityUnit);

        FreightValidationRules.ValidateRegion(
            "起点",
            originProvinceCode,
            originCityCode);

        FreightValidationRules.ValidateRegion(
            "终点",
            destinationProvinceCode,
            destinationCityCode);

        FreightValidationRules.ValidateLoadingTimeRange(
            loadingTimeType,
            loadingStartAt,
            loadingEndAt);

        FreightValidationRules.ValidatePricing(pricingType, expectedPrice);

        var normalizedCurrency = FreightValidationRules.NormalizeCurrencyCode(
            currencyCode);

        return new ValidatedFreightRequest(
            title,
            name,
            description,
            cargoTypeText,
            loadingName,
            unloadingName,
            originProvinceCode.Trim(),
            originCityCode.Trim(),
            destinationProvinceCode.Trim(),
            destinationCityCode.Trim(),
            normalizedCurrency);
    }

    /// <summary>
    /// 校验枚举取值落在基线 CHECK 约束允许的范围内。
    /// </summary>
    private static void EnsureEnumDefined<TEnum>(
        TEnum value,
        string paramName,
        string fieldName,
        string allowedValues)
        where TEnum : struct, Enum
    {
        if (Enum.IsDefined(value))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            value,
            $"{fieldName}取值非法，允许的取值为：{allowedValues}。");
    }

    private static string RequireText(string value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{fieldName}不能为空。");
        }

        var trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{fieldName}长度不能超过 {maxLength} 个字符。");
        }

        return trimmed;
    }

    private static string? NormalizeOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private byte[]? EncryptOptional(string? plaintext)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            return null;
        }

        return _cryptoService.EncryptSensitive(plaintext.Trim());
    }

    private static string GenerateFreightNo()
    {
        return $"F{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    private static string GenerateRecordNo()
    {
        return $"QR{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    private static string GenerateAuditRecordNo()
    {
        return $"FAR{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    internal FreightDto MapToDto(Freight freight, bool includeAllSensitive)
    {
        return FreightDtoMapper.Map(freight, includeAllSensitive, _cryptoService);
    }

    /// <summary>
    /// 校验后的货源基础字段。
    /// </summary>
    private sealed record ValidatedFreightRequest(
        string Title,
        string CargoName,
        string? CargoDescription,
        string? CargoType,
        string? LoadingContactName,
        string? UnloadingContactName,
        string OriginProvinceCode,
        string OriginCityCode,
        string DestinationProvinceCode,
        string DestinationCityCode,
        string CurrencyCode);
}
