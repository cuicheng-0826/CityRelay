using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Files;

[TestClass]
public sealed class FileRulesTests
{
    [TestMethod]
    public void EnsureOpenCategory_ShouldAllow1To5_AndRejectReserved6To9()
    {
        for (var value = 1; value <= 5; value++)
        {
            var category = (FileCategory)value;
            Assert.IsTrue(FileRules.IsOpenCategory(category), $"分类 {value} 应开放。");
            FileRules.EnsureOpenCategory(category);
        }

        for (var value = 6; value <= 9; value++)
        {
            var category = (FileCategory)value;
            Assert.IsFalse(FileRules.IsOpenCategory(category), $"分类 {value} 不应开放。");
            Assert.ThrowsException<ArgumentException>(
                () => FileRules.EnsureOpenCategory(category));
        }

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureOpenCategory((FileCategory)0));
    }

    [TestMethod]
    public void DetectContentType_ShouldIdentifySupportedFormats()
    {
        Assert.AreEqual(
            FileRules.ContentTypeJpeg,
            FileRules.DetectContentType(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));

        Assert.AreEqual(
            FileRules.ContentTypePng,
            FileRules.DetectContentType(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));

        var webp = new byte[12];
        "RIFF"u8.CopyTo(webp);
        "WEBP"u8.CopyTo(webp.AsSpan(8));
        Assert.AreEqual(FileRules.ContentTypeWebp, FileRules.DetectContentType(webp));

        Assert.AreEqual(
            FileRules.ContentTypePdf,
            FileRules.DetectContentType("%PDF-1.4"u8));

        Assert.IsNull(FileRules.DetectContentType("hello world"u8));
        Assert.IsNull(FileRules.DetectContentType(ReadOnlySpan<byte>.Empty));
    }

    [TestMethod]
    public void EnsureDeclaredContentTypeMatches_ShouldRejectMissingOrForged()
    {
        FileRules.EnsureDeclaredContentTypeMatches("image/jpeg", FileRules.ContentTypeJpeg);
        FileRules.EnsureDeclaredContentTypeMatches("IMAGE/JPEG", FileRules.ContentTypeJpeg);
        FileRules.EnsureDeclaredContentTypeMatches(
            "image/jpeg; charset=binary",
            FileRules.ContentTypeJpeg);

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureDeclaredContentTypeMatches(
                "image/png",
                FileRules.ContentTypeJpeg));

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureDeclaredContentTypeMatches(
                null,
                FileRules.ContentTypeJpeg));

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureDeclaredContentTypeMatches(
                "application/octet-stream",
                FileRules.ContentTypeJpeg));
    }

    [TestMethod]
    public void IsContentTypeAllowed_ShouldEnforceCategoryWhitelist()
    {
        Assert.IsTrue(FileRules.IsContentTypeAllowed(
            FileCategory.UserAvatar,
            FileRules.ContentTypePng));
        Assert.IsFalse(FileRules.IsContentTypeAllowed(
            FileCategory.UserAvatar,
            FileRules.ContentTypePdf));
        Assert.IsTrue(FileRules.IsContentTypeAllowed(
            FileCategory.DriverCertificate,
            FileRules.ContentTypePdf));
        Assert.IsFalse(FileRules.IsContentTypeAllowed(
            FileCategory.DriverCertificate,
            FileRules.ContentTypeWebp));
        Assert.IsFalse(FileRules.IsContentTypeAllowed(
            FileCategory.FreightImage,
            FileRules.ContentTypePdf));
        Assert.IsTrue(FileRules.IsContentTypeAllowed(
            FileCategory.FreightAttachment,
            FileRules.ContentTypePdf));
        Assert.IsFalse(FileRules.IsContentTypeAllowed(
            FileCategory.Reserved6,
            FileRules.ContentTypeJpeg));
        Assert.IsFalse(FileRules.IsContentTypeAllowed(
            FileCategory.UserAvatar,
            null));
    }

    [TestMethod]
    public void NormalizeOriginalFileName_ShouldStripClientPathAndRejectInvalid()
    {
        Assert.AreEqual(
            "photo.png",
            FileRules.NormalizeOriginalFileName(@"C:\fakepath\photo.png"));
        Assert.AreEqual(
            "photo.png",
            FileRules.NormalizeOriginalFileName("  /a/b/photo.png  "));

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeOriginalFileName(null));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeOriginalFileName("   "));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeOriginalFileName("../"));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeOriginalFileName("."));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeOriginalFileName(new string('a', 256)));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeOriginalFileName("bad\nname.png"));
    }

    [TestMethod]
    public void Extension_ShouldBeNormalizedAndMatchedWithContentType()
    {
        var extension = FileRules.NormalizeExtension("PHOTO.JPG");
        Assert.AreEqual(".jpg", extension);

        FileRules.EnsureExtensionMatchesContentType(extension, FileRules.ContentTypeJpeg);
        FileRules.EnsureExtensionMatchesContentType(".jpeg", FileRules.ContentTypeJpeg);
        FileRules.EnsureExtensionMatchesContentType(".pdf", FileRules.ContentTypePdf);

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureExtensionMatchesContentType(
                ".png",
                FileRules.ContentTypeJpeg));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.NormalizeExtension("noextension"));
    }

    [TestMethod]
    public void EnsureFileSize_ShouldEnforcePositiveAndMaximum()
    {
        FileRules.EnsureFileSize(1, 100);
        FileRules.EnsureFileSize(100, 100);

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureFileSize(0, 100));
        Assert.ThrowsException<ArgumentException>(
            () => FileRules.EnsureFileSize(101, 100));
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => FileRules.EnsureFileSize(1, 0));
    }

    [TestMethod]
    public void BuildStoragePath_ShouldUseCategoryFolderAndUtcDate()
    {
        var now = new DateTime(2026, 12, 31, 8, 30, 0, DateTimeKind.Utc);
        var storedFileName = FileRules.GetStoredFileName("F20261231083000ABC", ".png");

        Assert.AreEqual("F20261231083000ABC.png", storedFileName);
        Assert.AreEqual(
            "avatars/2026/12/F20261231083000ABC.png",
            FileRules.BuildStoragePath(FileCategory.UserAvatar, now, storedFileName));
        Assert.AreEqual(
            "freight-attachments/2026/12/F20261231083000ABC.png",
            FileRules.BuildStoragePath(
                FileCategory.FreightAttachment,
                now,
                storedFileName));

        Assert.ThrowsException<ArgumentException>(
            () => FileRules.GetCategoryFolder(FileCategory.Reserved9));
    }
}
