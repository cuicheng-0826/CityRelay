using CityRelay.Application.Files;
using CityRelay.Application.Files.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 文件管理接口（DB13）。
/// </summary>
[ApiController]
[Route("api/files")]
public sealed class FileController : CityRelayControllerBase
{
    private readonly IFileService _fileService;
    private readonly CurrentUserContext _currentUser;

    public FileController(
        IFileService fileService,
        CurrentUserContext currentUser)
    {
        _fileService = fileService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 上传文件并保存元数据。
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<FileMetadataDto>> Upload(
        [FromForm] UploadFileForm form,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        if (form?.File is null)
        {
            return BadRequest(new { message = "请选择要上传的文件。" });
        }

        using var content = form.File.OpenReadStream();

        return await ExecuteAsync(() =>
            _fileService.UploadAsync(
                userId,
                new UploadFileRequest
                {
                    OriginalFileName = form.File.FileName,
                    DeclaredContentType = form.File.ContentType,
                    FileCategory = form.FileCategory,
                    DeclaredLength = form.File.Length,
                    Content = content
                },
                cancellationToken));
    }

    /// <summary>
    /// 查询单个文件元数据。
    /// </summary>
    [HttpGet("{fileId:long}")]
    public Task<ActionResult<FileMetadataDto>> Get(
        long fileId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _fileService.GetAsync(userId, fileId, cancellationToken));
    }

    /// <summary>
    /// 分页查询文件列表。普通用户只能看到本人上传的文件。
    /// </summary>
    [HttpGet]
    public Task<ActionResult<FilePageDto>> GetList(
        [FromQuery] FileCategory? category,
        [FromQuery] FileStatus? status,
        [FromQuery] long? uploadedByUserId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _fileService.GetListAsync(
                userId,
                new FileQueryRequest
                {
                    FileCategory = category,
                    FileStatus = status,
                    UploadedByUserId = uploadedByUserId,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                },
                cancellationToken));
    }

    /// <summary>
    /// 在权限校验通过后下载文件内容。
    /// </summary>
    [HttpGet("{fileId:long}/content")]
    public async Task<IActionResult> Download(
        long fileId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        try
        {
            var result = await _fileService.OpenContentAsync(
                userId,
                fileId,
                cancellationToken);

            Response.Headers.CacheControl = "private, no-store";

            return File(
                result.Content,
                result.ContentType,
                result.OriginalFileName);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// 逻辑删除文件；存在业务引用时拒绝删除。
    /// </summary>
    [HttpDelete("{fileId:long}")]
    public Task<ActionResult> Delete(
        long fileId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _fileService.DeleteAsync(userId, fileId, cancellationToken));
    }

    private long RequireUserId()
    {
        var userId = _currentUser.UserId;

        if (userId is null)
        {
            throw new InvalidOperationException("调用者身份无效。");
        }

        return userId.Value;
    }
}

/// <summary>
/// 文件上传表单。
/// </summary>
public sealed class UploadFileForm
{
    /// <summary>
    /// 上传的文件内容。
    /// </summary>
    public IFormFile? File { get; set; }

    /// <summary>
    /// 文件分类（1—5 开放）。
    /// </summary>
    public FileCategory FileCategory { get; set; }
}
