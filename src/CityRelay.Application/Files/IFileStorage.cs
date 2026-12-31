using CityRelay.Domain.Enums;

namespace CityRelay.Application.Files;

/// <summary>
/// 文件存储抽象。
/// 负责文件本体的写入、读取与删除，不负责数据库元数据。
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// 存储提供方类型。
    /// </summary>
    FileStorageProvider Provider { get; }

    /// <summary>
    /// 默认存储容器。
    /// </summary>
    string Container { get; }

    /// <summary>
    /// 写入文件本体。路径必须为服务端生成的容器内相对路径。
    /// </summary>
    Task SaveAsync(
        string container,
        string relativePath,
        Stream content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 打开文件读取流；文件不存在时返回 null。
    /// </summary>
    Task<Stream?> OpenReadAsync(
        string container,
        string relativePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除文件本体；文件不存在时忽略。
    /// </summary>
    Task DeleteAsync(
        string container,
        string relativePath,
        CancellationToken cancellationToken = default);
}
