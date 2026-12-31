using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Infrastructure.Security;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源实体到 DTO 的映射器。
/// 由货源档案管理与货源浏览两个服务共享，避免服务之间出现具体类依赖。
/// </summary>
internal static class FreightDtoMapper
{
    /// <summary>
    /// 将货源实体映射为 DTO。
    /// </summary>
    /// <param name="freight">货源实体。</param>
    /// <param name="includeAllSensitive">
    /// 是否返回终点详细地址、卸货联系人与卸货联系电话。
    /// </param>
    /// <param name="cryptoService">敏感字段解密服务。</param>
    public static FreightDto Map(
        Freight freight,
        bool includeAllSensitive,
        SecurityCryptoService cryptoService)
    {
        ArgumentNullException.ThrowIfNull(freight);
        ArgumentNullException.ThrowIfNull(cryptoService);

        return new FreightDto
        {
            Id = freight.Id,
            FreightNo = freight.FreightNo,
            PublisherUserId = freight.PublisherUserId,
            FreightTitle = freight.FreightTitle,
            CargoName = freight.CargoName,
            CargoDescription = freight.CargoDescription,
            CargoType = freight.CargoType,
            Weight = freight.Weight,
            WeightUnit = freight.WeightUnit,
            Volume = freight.Volume,
            VolumeUnit = freight.VolumeUnit,
            Quantity = freight.Quantity,
            QuantityUnit = freight.QuantityUnit,
            OriginProvinceCode = freight.OriginProvinceCode,
            OriginCityCode = freight.OriginCityCode,
            OriginDistrictCode = freight.OriginDistrictCode,
            OriginAddress = Decrypt(cryptoService, freight.OriginAddressCiphertext),
            DestinationProvinceCode = freight.DestinationProvinceCode,
            DestinationCityCode = freight.DestinationCityCode,
            DestinationDistrictCode = freight.DestinationDistrictCode,

            // 终点详细地址与卸货联系电话始终不向司机展示。
            DestinationAddress = includeAllSensitive
                ? Decrypt(cryptoService, freight.DestinationAddressCiphertext)
                : null,
            LoadingContactName = freight.LoadingContactName,
            LoadingContactPhone = Decrypt(
                cryptoService,
                freight.LoadingContactPhoneCiphertext),
            UnloadingContactName = includeAllSensitive
                ? freight.UnloadingContactName
                : null,
            UnloadingContactPhone = includeAllSensitive
                ? Decrypt(cryptoService, freight.UnloadingContactPhoneCiphertext)
                : null,
            LoadingTimeType = freight.LoadingTimeType,
            LoadingStartAt = freight.LoadingStartAt,
            LoadingEndAt = freight.LoadingEndAt,
            RequiredVehicleType = freight.RequiredVehicleType,
            RequiredVehicleLength = freight.RequiredVehicleLength,
            RequiredLoadWeight = freight.RequiredLoadWeight,
            PricingType = freight.PricingType,
            ExpectedPrice = freight.ExpectedPrice,
            CurrencyCode = freight.CurrencyCode,
            VisibilityType = freight.VisibilityType,
            FreightStatus = freight.FreightStatus,
            AuditStatus = freight.AuditStatus,
            FreightVersion = freight.FreightVersion,
            LastAuditRemark = freight.LastAuditRemark,
            LastAuditedByUserId = freight.LastAuditedByUserId,
            LastAuditedAt = freight.LastAuditedAt,
            PublishedAt = freight.PublishedAt,
            ExpiresAt = freight.ExpiresAt,
            CreatedAt = freight.CreatedAt,
            UpdatedAt = freight.UpdatedAt,
            RowVersion = freight.RowVersion
        };
    }

    private static string? Decrypt(
        SecurityCryptoService cryptoService,
        byte[]? ciphertext)
    {
        if (ciphertext is null || ciphertext.Length == 0)
        {
            return null;
        }

        return cryptoService.DecryptSensitive(ciphertext);
    }
}
