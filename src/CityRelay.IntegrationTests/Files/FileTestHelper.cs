using CityRelay.Application.Common;
using CityRelay.Application.Files;
using CityRelay.Application.Files.Models;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Files;
using CityRelay.Infrastructure.Storage;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.IntegrationTests.Files;

/// <summary>
/// 文件管理集成测试共享辅助方法。
/// </summary>
internal static class FileTestHelper
{
    public const string Container = "cityrelay-test-files";
    public const string TraceId = "trace-file-test";
    public const string ClientIp = "10.1.2.3";
    public const string UserAgent = "CityRelay-Test-Agent";

    public static readonly byte[] PngBytes =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52];

    public static readonly byte[] JpegBytes =
        [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

    public static readonly byte[] PdfBytes =
        [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34, 0x0A, 0x25];

    public static Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "文件测试用户",
        UserStatus userStatus = UserStatus.Normal)
    {
        return FreightTestHelper.CreateUserAsync(dbContext, nickname, userStatus);
    }

    public static Task AssignRoleAsync(
        CityRelayDbContext dbContext,
        long userId,
        string roleCode,
        bool enabled = true)
    {
        // 统一走 RBAC 种子 + 角色分配，保证默认权限映射同步写入。
        return Rbac.RbacTestHelper.AssignRoleAsync(
            dbContext,
            userId,
            roleCode,
            enabled);
    }

    public static FileStorageOptions CreateOptions(
        string rootPath,
        long maxSizeBytes = 1024 * 1024)
    {
        return new FileStorageOptions
        {
            LocalRoot = rootPath,
            Container = Container,
            MaxFileSizeBytes = maxSizeBytes
        };
    }

    public static IFileService CreateFileService(
        CityRelayDbContext dbContext,
        FileStorageOptions options,
        IRequestContext? requestContext = null)
    {
        var context = requestContext ?? new TestRequestContext(
            TraceId,
            ClientIp,
            UserAgent);

        return new FileService(
            dbContext,
            new LocalFileStorage(options),
            options,
            new AuditLogWriter(dbContext, context));
    }

    public static UploadFileRequest CreateUploadRequest(
        byte[] content,
        FileCategory category = FileCategory.UserAvatar,
        string fileName = "photo.png",
        string declaredContentType = "image/png")
    {
        return new UploadFileRequest
        {
            OriginalFileName = fileName,
            DeclaredContentType = declaredContentType,
            FileCategory = category,
            DeclaredLength = content.LongLength,
            Content = new MemoryStream(content, writable: false)
        };
    }

    public static string GetPhysicalPath(
        FileStorageOptions options,
        FileRecord file)
    {
        return Path.Combine(
            options.LocalRoot,
            file.StorageContainer,
            file.StoragePath.Replace('/', Path.DirectorySeparatorChar));
    }

    public static string CreateTempRoot()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "CityRelay_FileTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);
        return root;
    }

    public static void CleanupTempRoot(string root)
    {
        try
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
        catch
        {
            // 测试临时目录清理失败不影响断言结果。
        }
    }
}
