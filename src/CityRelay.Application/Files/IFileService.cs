using CityRelay.Application.Files.Models;

namespace CityRelay.Application.Files;

/// <summary>
/// 文件管理服务（DB13）。
/// </summary>
public interface IFileService
{
    /// <summary>
    /// 上传文件并保存元数据。
    /// </summary>
    Task<FileMetadataDto> UploadAsync(
        long userId,
        UploadFileRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询单个文件元数据（上传者本人或平台后台管理员/审核员）。
    /// </summary>
    Task<FileMetadataDto> GetAsync(
        long userId,
        long fileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询文件列表。普通用户只能查看本人文件。
    /// </summary>
    Task<FilePageDto> GetListAsync(
        long userId,
        FileQueryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 在业务权限校验通过后打开文件内容流。
    /// </summary>
    Task<FileDownloadResult> OpenContentAsync(
        long userId,
        long fileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 逻辑删除文件；存在业务引用时拒绝删除。
    /// </summary>
    Task DeleteAsync(
        long userId,
        long fileId,
        CancellationToken cancellationToken = default);
}
