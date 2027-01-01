using CityRelay.Application.Drivers;
using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Drivers;

/// <summary>
/// 司机报价资格判定服务实现（DB04）。
/// </summary>
/// <remarks>
/// 未审核、已拒绝与已过期的证件一律不参与资格判定，
/// 不能因为证件已提交就把司机判定为具备完整证件资格。
/// </remarks>
public sealed class DriverQualificationService : IDriverQualificationService
{
    private readonly CityRelayDbContext _dbContext;

    public DriverQualificationService(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DriverQualificationDto> EvaluateAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(userId));
        }

        var checks = new List<DriverQualificationCheckDto>();

        var userStatus = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => (UserStatus?)x.UserStatus)
            .SingleOrDefaultAsync(cancellationToken);

        var userPassed = userStatus == UserStatus.Normal;

        checks.Add(new DriverQualificationCheckDto
        {
            Code = "UserStatus",
            Name = "用户账户正常",
            Passed = userPassed,
            Message = userPassed
                ? null
                : userStatus is null
                    ? "用户不存在。"
                    : "用户账户已被禁用或注销。",
            Guidance = userPassed
                ? null
                : "请联系管理员恢复账户后重试。"
        });

        // 当前档案取最新一份：注销后未重建时为已注销档案，重建后取新档案。
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.DriverStatus,
                x.AuditStatus
            })
            .FirstOrDefaultAsync(cancellationToken);

        checks.Add(new DriverQualificationCheckDto
        {
            Code = "DriverProfile",
            Name = "已建立司机档案",
            Passed = driver is not null,
            Message = driver is null ? "尚未建立司机档案。" : null,
            Guidance = driver is null ? "请先在「司机管理」中创建司机档案。" : null
        });

        var driverStatusPassed =
            driver is not null &&
            driver.DriverStatus == DriverStatus.Normal;

        checks.Add(new DriverQualificationCheckDto
        {
            Code = "DriverStatus",
            Name = "司机状态正常",
            Passed = driverStatusPassed,
            Message = driverStatusPassed
                ? null
                : driver is null
                    ? "尚未建立司机档案。"
                    : "司机档案已被禁用或注销。",
            Guidance = driverStatusPassed
                ? null
                : driver is null
                    ? "请先在「司机管理」中创建司机档案。"
                    : "档案被禁用请联系管理员解除；已注销请重新建立司机档案。"
        });

        var auditPassed =
            driver is not null &&
            driver.AuditStatus == DriverAuditStatus.Approved;

        checks.Add(new DriverQualificationCheckDto
        {
            Code = "DriverAuditStatus",
            Name = "司机资料审核通过",
            Passed = auditPassed,
            Message = auditPassed
                ? null
                : driver is null
                    ? "尚未建立司机档案。"
                    : "司机资料尚未审核通过。",
            Guidance = auditPassed
                ? null
                : driver is null
                    ? "请先在「司机管理」中创建司机档案。"
                    : "请完善司机资料并提交审核，等待管理员审核通过。"
        });

        // 证件维度：只有审核通过且在有效期内的当前版本才算有效证件。
        var certificatePassed = false;
        string? certificateMessage = null;
        string? certificateGuidance = null;
        IReadOnlyList<string> expiringCertificates = Array.Empty<string>();

        if (driver is null)
        {
            certificateMessage = "尚未建立司机档案。";
            certificateGuidance = "请先在「司机管理」中创建司机档案。";
        }
        else
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var currentCertificates = await _dbContext.DriverCertificates
                .AsNoTracking()
                .Where(x => x.DriverId == driver.Id && x.IsCurrent)
                .Select(x => new
                {
                    x.CertificateType,
                    x.CertificateStatus,
                    x.ExpiryDate
                })
                .ToListAsync(cancellationToken);

            var missingTypes = new List<string>();
            var guidanceItems = new List<string>();
            var expiringItems = new List<string>();

            foreach (var requiredType in
                     DriverQualificationRules.RequiredCertificateTypes)
            {
                var certificate = currentCertificates.FirstOrDefault(
                    x => x.CertificateType == requiredType);

                if (certificate is null)
                {
                    missingTypes.Add(DescribeCertificateType(requiredType));
                    guidanceItems.Add(
                        $"请在「司机证件」中登记{DescribeCertificateType(requiredType)}"
                        + "并提交审核，管理员审核通过后生效。");

                    continue;
                }

                if (!DriverQualificationRules.IsCertificateEffective(
                        certificate.CertificateStatus,
                        certificate.ExpiryDate,
                        today))
                {
                    missingTypes.Add(
                        $"{DescribeCertificateType(requiredType)}未审核通过或已过期");
                    guidanceItems.Add(
                        $"请在「司机证件」中查看{DescribeCertificateType(requiredType)}："
                        + "待审核请等待审核；已拒绝请修改后重新提交；已过期请换发后重新提交审核。");

                    continue;
                }

                // 30 天内到期的有效证件给出非阻断换发提醒。
                if (certificate.ExpiryDate.HasValue
                    && certificate.ExpiryDate.Value <= today.AddDays(30))
                {
                    expiringItems.Add(
                        $"您的{DescribeCertificateType(requiredType)}"
                        + $"将于 {certificate.ExpiryDate.Value:yyyy-MM-dd} 到期，"
                        + "请及时换发，避免到期后无法报价。");
                }
            }

            certificatePassed = missingTypes.Count == 0;

            certificateMessage = certificatePassed
                ? null
                : $"缺少有效证件：{string.Join("、", missingTypes)}。";
            certificateGuidance = certificatePassed
                ? null
                : string.Join("", guidanceItems);

            expiringCertificates = expiringItems;
        }

        checks.Add(new DriverQualificationCheckDto
        {
            Code = "Certificates",
            Name = "必要证件有效",
            Passed = certificatePassed,
            Message = certificateMessage,
            Guidance = certificateGuidance
        });

        var failedItems = checks
            .Where(x => !x.Passed)
            .Select(x => x.Name)
            .ToList();

        return new DriverQualificationDto
        {
            UserId = userId,
            DriverId = driver?.Id,
            IsQualified = failedItems.Count == 0,
            Checks = checks,
            FailedItems = failedItems,
            ExpiringCertificates = expiringCertificates
        };
    }

    private static string DescribeCertificateType(
        DriverCertificateType certificateType)
    {
        return certificateType switch
        {
            DriverCertificateType.IdentityCard => "身份证",
            DriverCertificateType.DrivingLicense => "驾驶证",
            DriverCertificateType.QualificationCertificate => "从业资格证",
            _ => "未知证件"
        };
    }
}
