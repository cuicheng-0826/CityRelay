using CityRelay.Application.Files;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Storage;

namespace CityRelay.Infrastructure.Services.Files;

/// <summary>
/// 本地文件系统存储实现。
/// </summary>
/// <remarks>
/// 仅接受服务端生成的容器名与相对路径，
/// 所有落盘路径都会被规范化并校验位于根目录之内，防止路径穿越。
/// </remarks>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly string _container;

    public LocalFileStorage(FileStorageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.LocalRoot))
        {
            throw new ArgumentException("文件存储根目录不能为空。", nameof(options));
        }

        if (string.IsNullOrWhiteSpace(options.Container))
        {
            throw new ArgumentException("文件存储容器不能为空。", nameof(options));
        }

        _rootPath = Path.GetFullPath(options.LocalRoot);
        _container = options.Container.Trim();
    }

    public FileStorageProvider Provider => FileStorageProvider.LocalFileSystem;

    public string Container => _container;

    public async Task SaveAsync(
        string container,
        string relativePath,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var fullPath = ResolvePath(container, relativePath);
        var directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);
        await fileStream.FlushAsync(cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(
        string container,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(container, relativePath);

        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string container,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(container, relativePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(string container, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(container) || string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("存储容器与相对路径不能为空。");
        }

        if (Path.IsPathRooted(container) || Path.IsPathRooted(relativePath))
        {
            throw new ArgumentException("存储容器与相对路径必须为相对路径。");
        }

        var containerRoot = Path.GetFullPath(Path.Combine(_rootPath, container));
        var fullPath = Path.GetFullPath(Path.Combine(containerRoot, relativePath));
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        var prefix = containerRoot.EndsWith(Path.DirectorySeparatorChar)
            ? containerRoot
            : containerRoot + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(prefix, comparison))
        {
            throw new ArgumentException("存储路径超出允许范围。");
        }

        return fullPath;
    }
}
