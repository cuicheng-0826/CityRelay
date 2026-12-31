using CityRelay.Domain.Constants;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Rbac;

/// <summary>
/// 后台角色与权限业务规则单元测试（RBAC）。
/// </summary>
[TestClass]
public sealed class RbacRulesTests
{
    [TestMethod]
    public void NormalizeRoleCode_ShouldAcceptValidAndRejectInvalid()
    {
        Assert.AreEqual("OPS_REVIEWER", RbacRules.NormalizeRoleCode("  OPS_REVIEWER  "));
        Assert.AreEqual("PLATFORM_ADMIN", RbacRules.NormalizeRoleCode("PLATFORM_ADMIN"));

        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleCode(null));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleCode("   "));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleCode("ops_reviewer"));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleCode("1OPS"));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleCode("OPS-REVIEWER"));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleCode(new string('A', RbacRules.RoleCodeMaxLength + 1)));
    }

    [TestMethod]
    public void NormalizeRoleNameAndDescription_ShouldTrimAndValidateLength()
    {
        Assert.AreEqual("运营复核员", RbacRules.NormalizeRoleName("  运营复核员  "));
        Assert.IsNull(RbacRules.NormalizeRoleDescription(null));
        Assert.IsNull(RbacRules.NormalizeRoleDescription("   "));
        Assert.AreEqual("负责复核", RbacRules.NormalizeRoleDescription(" 负责复核 "));

        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleName(" "));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleName(new string('角', RbacRules.RoleNameMaxLength + 1)));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeRoleDescription(new string('说', RbacRules.RoleDescriptionMaxLength + 1)));
    }

    [TestMethod]
    public void NormalizePermissionCodeModuleAndName_ShouldValidateFormat()
    {
        Assert.AreEqual("CUSTOM_PERM", RbacRules.NormalizePermissionCode(" CUSTOM_PERM "));
        Assert.AreEqual("REPORT", RbacRules.NormalizeModuleCode(" REPORT "));
        Assert.AreEqual("报表查看", RbacRules.NormalizePermissionName(" 报表查看 "));
        Assert.IsNull(RbacRules.NormalizePermissionDescription(" "));

        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizePermissionCode("custom_perm"));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeModuleCode(""));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizePermissionName(null));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizePermissionCode(new string('P', RbacRules.PermissionCodeMaxLength + 1)));
        Assert.ThrowsException<ArgumentException>(
            () => RbacRules.NormalizeModuleCode(new string('M', RbacRules.ModuleCodeMaxLength + 1)));
    }

    [TestMethod]
    public void DefaultPermissions_ShouldContainEightUniqueCodes()
    {
        var codes = RbacRules.DefaultPermissions.Select(x => x.Code).ToList();

        Assert.AreEqual(8, codes.Count);
        Assert.AreEqual(codes.Count, codes.Distinct().Count());
        CollectionAssert.AreEquivalent(
            PlatformPermissionCodes.All.ToArray(),
            codes.ToArray());
    }

    [TestMethod]
    public void DefaultRoles_ShouldMapAdminAllAndAuditorSubset()
    {
        Assert.AreEqual(8, PlatformPermissionCodes.All.Count);

        var admin = RbacRules.DefaultRoles.Single(x => x.Code == PlatformRoleCodes.PlatformAdmin);
        var auditor = RbacRules.DefaultRoles.Single(x => x.Code == PlatformRoleCodes.PlatformAuditor);

        CollectionAssert.AreEquivalent(
            PlatformPermissionCodes.All.ToArray(),
            admin.PermissionCodes.ToArray());

        CollectionAssert.AreEquivalent(
            new[]
            {
                PlatformPermissionCodes.VehicleAudit,
                PlatformPermissionCodes.DriverAudit,
                PlatformPermissionCodes.FreightAudit,
                PlatformPermissionCodes.DealManage,
                PlatformPermissionCodes.AuditLogView,
                PlatformPermissionCodes.FileManage
            },
            auditor.PermissionCodes.ToArray());

        Assert.IsFalse(auditor.PermissionCodes.Contains(PlatformPermissionCodes.SystemConfigManage));
        Assert.IsFalse(auditor.PermissionCodes.Contains(PlatformPermissionCodes.RbacManage));
    }

    [TestMethod]
    public void GetDefaultPermissionCodes_ShouldReturnEmptyForUnknownRole()
    {
        Assert.AreEqual(
            8,
            RbacRules.GetDefaultPermissionCodes(PlatformRoleCodes.PlatformAdmin).Count);
        Assert.AreEqual(
            0,
            RbacRules.GetDefaultPermissionCodes("UNKNOWN_ROLE").Count);
    }
}
