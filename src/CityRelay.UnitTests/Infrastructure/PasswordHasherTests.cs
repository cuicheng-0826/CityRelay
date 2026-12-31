using CityRelay.Infrastructure.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Infrastructure;

/// <summary>
/// 密码摘要工具（PasswordHasher）单元测试。
/// </summary>
[TestClass]
public sealed class PasswordHasherTests
{
    [TestMethod]
    public void Hash_ShouldProduceFixedLengthDigestWithVersionAndIterations()
    {
        var hash = PasswordHasher.Hash("123456");

        Assert.AreEqual(PasswordHasher.HashLength, hash.Length);
        Assert.AreEqual(PasswordHasher.CurrentVersion, hash[0]);
        Assert.IsTrue(PasswordHasher.Verify("123456", hash));
    }

    [TestMethod]
    public void Hash_ShouldUseRandomSalt_SoSamePasswordProducesDifferentDigests()
    {
        var first = PasswordHasher.Hash("123456");
        var second = PasswordHasher.Hash("123456");

        Assert.IsFalse(first.SequenceEqual(second));
        Assert.IsTrue(PasswordHasher.Verify("123456", first));
        Assert.IsTrue(PasswordHasher.Verify("123456", second));
    }

    [TestMethod]
    public void Verify_ShouldReturnFalse_ForWrongPasswordOrInvalidHash()
    {
        var hash = PasswordHasher.Hash("123456");

        Assert.IsFalse(PasswordHasher.Verify("123457", hash));
        Assert.IsFalse(PasswordHasher.Verify("123456", null));
        Assert.IsFalse(PasswordHasher.Verify("123456", Array.Empty<byte>()));
        Assert.IsFalse(PasswordHasher.Verify("123456", new byte[PasswordHasher.HashLength]));
        Assert.IsFalse(PasswordHasher.Verify(null, hash));
        Assert.IsFalse(PasswordHasher.Verify(string.Empty, hash));

        // 篡改版本字节后校验失败。
        var tampered = (byte[])hash.Clone();
        tampered[0] = 99;
        Assert.IsFalse(PasswordHasher.Verify("123456", tampered));
    }

    [TestMethod]
    public void Hash_WhenPasswordEmpty_ShouldThrow()
    {
        Assert.ThrowsException<ArgumentException>(() => PasswordHasher.Hash(string.Empty));
    }
}
