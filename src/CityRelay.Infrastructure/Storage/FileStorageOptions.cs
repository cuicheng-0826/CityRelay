namespace CityRelay.Infrastructure.Storage;

/// <summary>
/// 文件存储配置。
/// 对应配置节 FileStorage；非秘密配置，可在部署环境覆盖。
/// </summary>
public sealed class FileStorageOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "FileStorage";

    /// <summary>
    /// 本地存储根目录。
    /// </summary>
    public string LocalRoot { get; set; } =
        Path.Combine(AppContext.BaseDirectory, "file-storage");

    /// <summary>
    /// 存储容器（逻辑根）名称。
    /// </summary>
    public string Container { get; set; } = "cityrelay-files";

    /// <summary>
    /// 单文件大小上限（字节），默认 10 MiB。
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
}
