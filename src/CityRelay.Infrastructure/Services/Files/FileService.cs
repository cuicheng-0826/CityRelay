using System.Security.Cryptography;
using CityRelay.Application.Files;
using CityRelay.Application.Files.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Files;

/// <summary>
/// 文件管理服务实现（DB13）。
/// </summary>
/// <remarks>
/// 访问授权口径：上传者本人始终可访问；
/// 非上传者访问（元数据、内容、列表）要求持有 FILE_MANAGE 权限；
/// 非上传者删除要求同时具备平台管理员角色与 FILE_MANAGE 权限。
/// 其他用户一律拒绝。
/// </remarks>
public sealed class FileService : IFileService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly IFileStorage _fileStorage;
    private readonly FileStorageOptions _options;
    private readonly AuditLogWriter _auditLogWriter;

    public FileService(
        CityRelayDbContext dbContext,
        IFileStorage fileStorage,
        FileStorageOptions options,
        AuditLogWriter auditLogWriter)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.MaxFileSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "文件大小上限必须大于零。");
        }

        _dbContext = dbContext;
        _fileStorage = fileStorage;
        _options = options;
        _auditLogWriter = auditLogWriter;
    }

    public async Task<FileMetadataDto> UploadAsync(
        long userId,
        UploadFileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Content is null)
        {
            throw new ArgumentException("文件内容不能为空。", nameof(request));
        }

        FileRules.EnsureOpenCategory(request.FileCategory);

        var originalFileName =
            FileRules.NormalizeOriginalFileName(request.OriginalFileName);

        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            userId,
            cancellationToken);

        var content = await ReadContentAsync(
            request.Content,
            _options.MaxFileSizeBytes,
            cancellationToken);

        FileRules.EnsureFileSize(content.LongLength, _options.MaxFileSizeBytes);

        var detectedContentType = FileRules.DetectContentType(content);

        if (detectedContentType is null)
        {
            throw new ArgumentException("无法识别的文件内容类型。");
        }

        if (!FileRules.IsContentTypeAllowed(request.FileCategory, detectedContentType))
        {
            throw new ArgumentException("该文件类型不允许用于当前文件分类。");
        }

        FileRules.EnsureDeclaredContentTypeMatches(
            request.DeclaredContentType,
            detectedContentType);

        var extension = FileRules.NormalizeExtension(originalFileName);

        FileRules.EnsureExtensionMatchesContentType(extension, detectedContentType);

        var now = DateTime.UtcNow;
        var fileNo = GenerateFileNo();
        var storedFileName = FileRules.GetStoredFileName(fileNo, extension);
        var storagePath = FileRules.BuildStoragePath(
            request.FileCategory,
            now,
            storedFileName);

        var container = _fileStorage.Container;

        var record = new FileRecord
        {
            FileNo = fileNo,
            OriginalFileName = originalFileName,
            StoredFileName = storedFileName,
            StorageProvider = _fileStorage.Provider,
            StorageContainer = container,
            StoragePath = storagePath,
            FileExtension = extension,
            ContentType = detectedContentType,
            FileSize = content.LongLength,
            FileHash = SHA256.HashData(content),
            FileCategory = request.FileCategory,
            FileStatus = FileStatus.Active,
            UploadedByUserId = userId,
            UploadedAt = now,
            DeletedAt = null,
            CreatedAt = now
        };

        var storageSaved = false;

        try
        {
            using (var contentStream = new MemoryStream(content, writable: false))
            {
                await _fileStorage.SaveAsync(
                    container,
                    storagePath,
                    contentStream,
                    cancellationToken);
            }

            storageSaved = true;

            _dbContext.FileRecords.Add(record);

            var auditLog = _auditLogWriter.Add(
                new AuditLogEntry
                {
                    ActorUserId = userId,
                    ActorType = AuditOperatorType.NormalUser,
                    ModuleCode = AuditLogCodes.Modules.File,
                    ActionCode = AuditLogCodes.Actions.FileUpload,
                    ResourceType = AuditLogCodes.ResourceTypes.File,
                    ResourceId = fileNo,
                    ActionResult = AuditActionResult.Success,
                    ActionSummary = $"上传文件 {fileNo}，分类 {(int)request.FileCategory}。"
                });

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            when (IsUniqueConstraintViolation(ex))
            {
                _dbContext.Entry(record).State = EntityState.Detached;
                _dbContext.Entry(auditLog).State = EntityState.Detached;

                throw new InvalidOperationException(
                    "文件编号或存储路径冲突，请重试。");
            }
        }
        catch
        {
            if (storageSaved)
            {
                try
                {
                    await _fileStorage.DeleteAsync(
                        container,
                        storagePath,
                        CancellationToken.None);
                }
                catch
                {
                    // 数据库写入失败时清理物理文件；清理失败不覆盖原始异常。
                }
            }

            throw;
        }

        return MapToDto(record);
    }

    public async Task<FileMetadataDto> GetAsync(
        long userId,
        long fileId,
        CancellationToken cancellationToken = default)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            userId,
            cancellationToken);

        var file = await _dbContext.FileRecords
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == fileId, cancellationToken);

        if (file is null)
        {
            throw new KeyNotFoundException("文件不存在。");
        }

        if (file.UploadedByUserId != userId)
        {
            var isBackend = await PlatformRoleAuthorization.HasPermissionAsync(
                _dbContext,
                userId,
                PlatformPermissionCodes.FileManage,
                cancellationToken);

            if (!isBackend)
            {
                await RecordFileFailureAsync(
                    file,
                    userId,
                    AuditOperatorType.NormalUser,
                    AuditLogCodes.Actions.FileAccess,
                    $"查看文件 {file.FileNo} 被拒绝。",
                    cancellationToken);

                throw new UnauthorizedAccessException("无权访问该文件。");
            }
        }

        return MapToDto(file);
    }

    public async Task<FilePageDto> GetListAsync(
        long userId,
        FileQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePaging(request.PageNumber, request.PageSize);

        if (request.FileCategory.HasValue &&
            !Enum.IsDefined(request.FileCategory.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.FileCategory),
                "文件分类取值非法。");
        }

        if (request.FileStatus.HasValue &&
            !Enum.IsDefined(request.FileStatus.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.FileStatus),
                "文件状态取值非法。");
        }

        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            userId,
            cancellationToken);

        var isBackend = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            userId,
            PlatformPermissionCodes.FileManage,
            cancellationToken);

        var query = _dbContext.FileRecords.AsNoTracking();

        if (!isBackend)
        {
            query = query.Where(x => x.UploadedByUserId == userId);
        }
        else if (request.UploadedByUserId.HasValue)
        {
            query = query.Where(
                x => x.UploadedByUserId == request.UploadedByUserId.Value);
        }

        if (request.FileCategory.HasValue)
        {
            query = query.Where(x => x.FileCategory == request.FileCategory.Value);
        }

        if (request.FileStatus.HasValue)
        {
            query = query.Where(x => x.FileStatus == request.FileStatus.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.UploadedAt)
            .ThenByDescending(x => x.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new FileMetadataDto
            {
                Id = x.Id,
                FileNo = x.FileNo,
                OriginalFileName = x.OriginalFileName,
                FileExtension = x.FileExtension,
                ContentType = x.ContentType,
                FileSize = x.FileSize,
                FileCategory = x.FileCategory,
                FileStatus = x.FileStatus,
                UploadedByUserId = x.UploadedByUserId,
                UploadedAt = x.UploadedAt,
                DeletedAt = x.DeletedAt,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new FilePageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<FileDownloadResult> OpenContentAsync(
        long userId,
        long fileId,
        CancellationToken cancellationToken = default)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            userId,
            cancellationToken);

        var file = await _dbContext.FileRecords
            .SingleOrDefaultAsync(x => x.Id == fileId, cancellationToken);

        if (file is null)
        {
            throw new KeyNotFoundException("文件不存在。");
        }

        var isOwner = file.UploadedByUserId == userId;
        var actorType = AuditOperatorType.NormalUser;

        if (!isOwner)
        {
            var isBackend = await PlatformRoleAuthorization.HasPermissionAsync(
                _dbContext,
                userId,
                PlatformPermissionCodes.FileManage,
                cancellationToken);

            if (!isBackend)
            {
                await RecordFileFailureAsync(
                    file,
                    userId,
                    AuditOperatorType.NormalUser,
                    AuditLogCodes.Actions.FileAccess,
                    $"下载文件 {file.FileNo} 被拒绝。",
                    cancellationToken);

                throw new UnauthorizedAccessException("无权访问该文件。");
            }

            actorType = AuditOperatorType.PlatformAdmin;
        }

        if (file.FileStatus == FileStatus.Deleted || file.DeletedAt.HasValue)
        {
            throw new InvalidOperationException("文件已删除，无法访问。");
        }

        if (file.FileStatus == FileStatus.StorageError)
        {
            throw new InvalidOperationException("文件存储异常，暂不可用。");
        }

        Stream? stream;

        try
        {
            stream = await _fileStorage.OpenReadAsync(
                file.StorageContainer,
                file.StoragePath,
                cancellationToken);
        }
        catch (IOException)
        {
            stream = null;
        }

        if (stream is null)
        {
            file.FileStatus = FileStatus.StorageError;

            _auditLogWriter.Add(
                new AuditLogEntry
                {
                    ActorUserId = userId,
                    ActorType = actorType,
                    ModuleCode = AuditLogCodes.Modules.File,
                    ActionCode = AuditLogCodes.Actions.FileAccess,
                    ResourceType = AuditLogCodes.ResourceTypes.File,
                    ResourceId = file.FileNo,
                    ActionResult = AuditActionResult.Failure,
                    ActionSummary = $"文件 {file.FileNo} 物理存储缺失或读取失败，已标记存储异常。"
                });

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new InvalidOperationException("文件存储异常，暂不可用。");
        }

        try
        {
            _auditLogWriter.Add(
                new AuditLogEntry
                {
                    ActorUserId = userId,
                    ActorType = actorType,
                    ModuleCode = AuditLogCodes.Modules.File,
                    ActionCode = AuditLogCodes.Actions.FileDownload,
                    ResourceType = AuditLogCodes.ResourceTypes.File,
                    ResourceId = file.FileNo,
                    ActionResult = AuditActionResult.Success,
                    ActionSummary = $"下载文件 {file.FileNo}。"
                });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }

        return new FileDownloadResult
        {
            Content = stream,
            ContentType = file.ContentType,
            OriginalFileName = file.OriginalFileName,
            FileSize = file.FileSize
        };
    }

    public async Task DeleteAsync(
        long userId,
        long fileId,
        CancellationToken cancellationToken = default)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            userId,
            cancellationToken);

        var file = await _dbContext.FileRecords
            .SingleOrDefaultAsync(x => x.Id == fileId, cancellationToken);

        if (file is null)
        {
            throw new KeyNotFoundException("文件不存在。");
        }

        var isOwner = file.UploadedByUserId == userId;
        var actorType = AuditOperatorType.NormalUser;

        if (!isOwner)
        {
            // 非上传者删除要求同时具备平台管理员角色与 FILE_MANAGE 权限。
            var isAdmin = await PlatformRoleAuthorization.IsPlatformAdminAsync(
                _dbContext,
                userId,
                cancellationToken);

            var canDelete = isAdmin && await PlatformRoleAuthorization.HasPermissionAsync(
                _dbContext,
                userId,
                PlatformPermissionCodes.FileManage,
                cancellationToken);

            if (!canDelete)
            {
                await RecordFileFailureAsync(
                    file,
                    userId,
                    AuditOperatorType.NormalUser,
                    AuditLogCodes.Actions.FileDelete,
                    $"删除文件 {file.FileNo} 被拒绝。",
                    cancellationToken);

                throw new UnauthorizedAccessException("无权删除该文件。");
            }

            actorType = AuditOperatorType.PlatformAdmin;
        }

        if (file.FileStatus == FileStatus.Deleted)
        {
            throw new InvalidOperationException("文件已删除。");
        }

        var isReferenced = await IsFileReferencedAsync(fileId, cancellationToken);

        if (isReferenced)
        {
            await RecordFileFailureAsync(
                file,
                userId,
                actorType,
                AuditLogCodes.Actions.FileDelete,
                $"文件 {file.FileNo} 已被业务引用，拒绝删除。",
                cancellationToken);

            throw new InvalidOperationException("文件已被业务引用，不能删除。");
        }

        var now = DateTime.UtcNow;

        file.FileStatus = FileStatus.Deleted;
        file.DeletedAt = now;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = userId,
                ActorType = actorType,
                ModuleCode = AuditLogCodes.Modules.File,
                ActionCode = AuditLogCodes.Actions.FileDelete,
                ResourceType = AuditLogCodes.ResourceTypes.File,
                ResourceId = file.FileNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"删除文件 {file.FileNo}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await _fileStorage.DeleteAsync(
                file.StorageContainer,
                file.StoragePath,
                CancellationToken.None);
        }
        catch
        {
            // 逻辑删除已生效；物理文件清理失败不回滚数据库状态。
        }
    }

    private async Task RecordFileFailureAsync(
        FileRecord file,
        long userId,
        AuditOperatorType actorType,
        string actionCode,
        string summary,
        CancellationToken cancellationToken)
    {
        await _auditLogWriter.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = userId,
                ActorType = actorType,
                ModuleCode = AuditLogCodes.Modules.File,
                ActionCode = actionCode,
                ResourceType = AuditLogCodes.ResourceTypes.File,
                ResourceId = file.FileNo,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = summary
            },
            cancellationToken);
    }

    private async Task<bool> IsFileReferencedAsync(
        long fileId,
        CancellationToken cancellationToken)
    {
        var referencedByUser = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(x => x.AvatarFileId == fileId, cancellationToken);

        if (referencedByUser)
        {
            return true;
        }

        var referencedByDriverCertificate = await _dbContext.DriverCertificates
            .AsNoTracking()
            .AnyAsync(
                x => x.FrontFileId == fileId || x.BackFileId == fileId,
                cancellationToken);

        if (referencedByDriverCertificate)
        {
            return true;
        }

        var referencedByVehicleCertificate = await _dbContext.VehicleCertificates
            .AsNoTracking()
            .AnyAsync(x => x.FileId == fileId, cancellationToken);

        if (referencedByVehicleCertificate)
        {
            return true;
        }

        return await _dbContext.FreightAttachments
            .AsNoTracking()
            .AnyAsync(x => x.FileId == fileId, cancellationToken);
    }

    private static FileMetadataDto MapToDto(FileRecord file)
    {
        return new FileMetadataDto
        {
            Id = file.Id,
            FileNo = file.FileNo,
            OriginalFileName = file.OriginalFileName,
            FileExtension = file.FileExtension,
            ContentType = file.ContentType,
            FileSize = file.FileSize,
            FileCategory = file.FileCategory,
            FileStatus = file.FileStatus,
            UploadedByUserId = file.UploadedByUserId,
            UploadedAt = file.UploadedAt,
            DeletedAt = file.DeletedAt,
            CreatedAt = file.CreatedAt
        };
    }

    private static async Task<byte[]> ReadContentAsync(
        Stream content,
        long maxSizeBytes,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        long total = 0;

        while (true)
        {
            var read = await content.ReadAsync(
                chunk.AsMemory(0, chunk.Length),
                cancellationToken);

            if (read == 0)
            {
                break;
            }

            total += read;

            if (total > maxSizeBytes)
            {
                throw new ArgumentException(
                    $"文件大小不能超过 {maxSizeBytes} 字节。");
            }

            await buffer.WriteAsync(
                chunk.AsMemory(0, read),
                cancellationToken);
        }

        if (total == 0)
        {
            throw new ArgumentException("文件内容不能为空。");
        }

        return buffer.ToArray();
    }

    private static void ValidatePaging(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "页码必须大于等于 1。");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "每页数量必须在 1 到 100 之间。");
        }
    }

    private static string GenerateFileNo()
    {
        return $"F{DateTime.UtcNow:yyyyMMddHHmmss}{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
               && sqlException.Number is 2601 or 2627;
    }
}
