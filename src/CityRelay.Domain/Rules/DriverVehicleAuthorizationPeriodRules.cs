namespace CityRelay.Domain.Rules;

/// <summary>
/// 司机与车辆授权时间区间规则。
/// 时间区间采用半开区间 [StartAt, EndAt)。
/// </summary>
public static class DriverVehicleAuthorizationPeriodRules
{
    /// <summary>
    /// 判断两个授权时间区间是否重叠。
    /// EndAt 为 null 表示没有预设结束时间。
    /// </summary>
    public static bool IsOverlapping(
        DateTime firstStartAt,
        DateTime? firstEndAt,
        DateTime secondStartAt,
        DateTime? secondEndAt)
    {
        ValidateRange(firstStartAt, firstEndAt);
        ValidateRange(secondStartAt, secondEndAt);

        // 半开区间：
        // A.Start < B.End && B.Start < A.End
        // End 为 null 时视为正无穷。
        var firstStartsBeforeSecondEnds =
            !secondEndAt.HasValue ||
            firstStartAt < secondEndAt.Value;

        var secondStartsBeforeFirstEnds =
            !firstEndAt.HasValue ||
            secondStartAt < firstEndAt.Value;

        return firstStartsBeforeSecondEnds &&
               secondStartsBeforeFirstEnds;
    }

    /// <summary>
    /// 验证授权区间。
    /// </summary>
    public static void ValidateRange(
        DateTime startAt,
        DateTime? endAt)
    {
        if (startAt.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "授权开始时间必须为 UTC 时间。",
                nameof(startAt));
        }

        if (endAt.HasValue &&
            endAt.Value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "授权结束时间必须为 UTC 时间。",
                nameof(endAt));
        }

        if (endAt.HasValue && endAt.Value <= startAt)
        {
            throw new ArgumentException(
                "授权结束时间必须晚于开始时间。",
                nameof(endAt));
        }
    }
}