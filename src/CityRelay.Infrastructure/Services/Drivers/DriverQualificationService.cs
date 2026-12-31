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
                    : "用户账户已被禁用或注销。"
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
            Message = driver is null ? "尚未建立司机档案。" : null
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
                    : "司机档案已被禁用或注销。"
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
                    : "司机资料尚未审核通过。"
        });

        // 证件维度：只有审核通过且在有效期内的当前版本才算有效证件。
        var certificatePassed = false;
        string? certificateMessage = null;

        if (driver is null)
        {
            certificateMessage = "尚未建立司机档案。";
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

            foreach (var requiredType in
                     DriverQualificationRules.RequiredCertificateTypes)
            {
                var certificate = currentCertificates.FirstOrDefault(
                    x => x.CertificateType == requiredType);

                if (certificate is null)
                {
                    missingTypes.Add(DescribeCertificateType(requiredType));

                    continue;
                }

                if (!DriverQualificationRules.IsCertificateEffective(
                        certificate.CertificateStatus,
                        certificate.ExpiryDate,
                        today))
                {
                    missingTypes.Add(
                        $"{DescribeCertificateType(requiredType)}未审核通过或已过期");
                }
            }

            certificatePassed = missingTypes.Count == 0;

            certificateMessage = certificatePassed
                ? null
                : $"缺少有效证件：{string.Join("、", missingTypes)}。";
        }

        checks.Add(new DriverQualificationCheckDto
        {
            Code = "Certificates",
            Name = "必要证件有效",
            Passed = certificatePassed,
            Message = certificateMessage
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
            FailedItems = failedItems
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
