using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 货源信息校验规则集合。
/// 纯业务规则，不依赖数据库。
/// </summary>
public static class FreightValidationRules
{
    /// <summary>
    /// 校验数值与单位的成对关系。
    /// 数值与单位必须同时为空或同时非空，且非空数值必须大于零。
    /// </summary>
    /// <param name="fieldName">字段中文名，用于生成可读错误。</param>
    /// <param name="value">数值，可为空。</param>
    /// <param name="unit">单位，可为空。</param>
    public static void ValidateQuantityPair(
        string fieldName,
        decimal? value,
        byte? unit)
    {
        if (value.HasValue && !unit.HasValue)
        {
            throw new ArgumentException(
                $"{fieldName}已填写数值，必须同时填写单位。");
        }

        if (!value.HasValue && unit.HasValue)
        {
            throw new ArgumentException(
                $"{fieldName}已填写单位，必须同时填写数值。");
        }

        if (value.HasValue && value.Value <= 0)
        {
            throw new ArgumentException($"{fieldName}必须大于零。");
        }
    }

    /// <summary>
    /// 校验装货时间类型与起止时间的联动关系。
    /// 指定时间段要求起止时间均非空且结束不早于开始；
    /// 可协商与尽快要求起止时间均为空。
    /// </summary>
    public static void ValidateLoadingTimeRange(
        FreightLoadingTimeType loadingTimeType,
        DateTime? loadingStartAt,
        DateTime? loadingEndAt)
    {
        switch (loadingTimeType)
        {
            case FreightLoadingTimeType.SpecifiedRange:
                if (!loadingStartAt.HasValue || !loadingEndAt.HasValue)
                {
                    throw new ArgumentException(
                        "指定时间段模式下必须同时填写装货开始时间与结束时间。");
                }

                if (loadingEndAt.Value < loadingStartAt.Value)
                {
                    throw new ArgumentException(
                        "装货结束时间不能早于开始时间。");
                }

                break;

            case FreightLoadingTimeType.Negotiable:
            case FreightLoadingTimeType.AsSoonAsPossible:
                if (loadingStartAt.HasValue || loadingEndAt.HasValue)
                {
                    throw new ArgumentException(
                        "可协商或尽快装货模式下不能填写装货起止时间。");
                }

                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(loadingTimeType),
                    loadingTimeType,
                    "装货时间类型取值非法。");
        }
    }

    /// <summary>
    /// 校验定价模式与预期价格的联动关系。
    /// 固定价格与固定价格可议价要求预期价格大于零；
    /// 自由报价要求预期价格为空。
    /// </summary>
    public static void ValidatePricing(
        FreightPricingType pricingType,
        decimal? expectedPrice)
    {
        switch (pricingType)
        {
            case FreightPricingType.Fixed:
            case FreightPricingType.FixedNegotiable:
                if (!expectedPrice.HasValue)
                {
                    throw new ArgumentException(
                        "固定价格模式下必须填写预期价格。");
                }

                if (expectedPrice.Value <= 0)
                {
                    throw new ArgumentException("预期价格必须大于零。");
                }

                break;

            case FreightPricingType.DriverQuotation:
                if (expectedPrice.HasValue)
                {
                    throw new ArgumentException(
                        "自由报价模式下不能填写预期价格。");
                }

                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(pricingType),
                    pricingType,
                    "定价模式取值非法。");
        }
    }

    /// <summary>
    /// 校验起点或终点的地区编码。
    /// 省份与城市必填且非空，区县允许为空。
    /// </summary>
    /// <param name="regionName">区域名称，用于生成可读错误。</param>
    /// <param name="provinceCode">省份编码。</param>
    /// <param name="cityCode">城市编码。</param>
    public static void ValidateRegion(
        string regionName,
        string? provinceCode,
        string? cityCode)
    {
        if (string.IsNullOrWhiteSpace(provinceCode))
        {
            throw new ArgumentException($"{regionName}省份编码不能为空。");
        }

        if (string.IsNullOrWhiteSpace(cityCode))
        {
            throw new ArgumentException($"{regionName}城市编码不能为空。");
        }
    }

    /// <summary>
    /// 判断被修改的字段是否影响报价条件。
    /// 影响报价条件的字段变更时必须递增货源版本并失效旧版本报价。
    /// </summary>
    /// <param name="changedFields">发生变化的字段名集合。</param>
    public static bool RequiresVersionIncrement(
        IReadOnlyCollection<string> changedFields)
    {
        ArgumentNullException.ThrowIfNull(changedFields);

        return changedFields.Any(QuoteConditionFields.Contains);
    }

    /// <summary>
    /// 影响报价条件的字段名集合。
    /// </summary>
    public static IReadOnlySet<string> QuoteConditionFields { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            nameof(Freight.CargoName),
            nameof(Freight.CargoDescription),
            nameof(Freight.CargoType),
            nameof(Freight.Weight),
            nameof(Freight.WeightUnit),
            nameof(Freight.Volume),
            nameof(Freight.VolumeUnit),
            nameof(Freight.Quantity),
            nameof(Freight.QuantityUnit),
            nameof(Freight.OriginProvinceCode),
            nameof(Freight.OriginCityCode),
            nameof(Freight.OriginDistrictCode),
            nameof(Freight.DestinationProvinceCode),
            nameof(Freight.DestinationCityCode),
            nameof(Freight.DestinationDistrictCode),
            nameof(Freight.LoadingTimeType),
            nameof(Freight.LoadingStartAt),
            nameof(Freight.LoadingEndAt),
            nameof(Freight.RequiredVehicleType),
            nameof(Freight.RequiredVehicleLength),
            nameof(Freight.RequiredLoadWeight),
            nameof(Freight.PricingType),
            nameof(Freight.ExpectedPrice),
            nameof(Freight.CurrencyCode)
        };

    /// <summary>
    /// 校验币种代码。
    /// 必须是长度为 3 的字母数字组合。
    /// </summary>
    public static string NormalizeCurrencyCode(string? currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            return "CNY";
        }

        var trimmed = currencyCode.Trim().ToUpperInvariant();

        if (trimmed.Length != 3
            || !trimmed.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException("币种代码必须是 3 位字母数字组合。");
        }

        return trimmed;
    }
}
