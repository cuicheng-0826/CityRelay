using CityRelay.Domain.Enums;

namespace CityRelay.Application.Users.Models;

/// <summary>
/// 用户资料。
/// </summary>
public sealed record UserProfileDto(
    long Id,
    string UserNo,
    string Nickname,
    long? AvatarFileId,
    UserStatus UserStatus,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

/// <summary>
/// 绑定登录身份请求。
/// </summary>
public sealed class BindIdentityRequest
{
    /// <summary>
    /// 身份提供方编码，例如 PHONE。
    /// </summary>
    public string ProviderCode { get; init; } = string.Empty;

    /// <summary>
    /// 身份应用范围，非空。
    /// </summary>
    public string ProviderAppScope { get; init; } = string.Empty;

    /// <summary>
    /// 身份值明文。服务端加密保存，并使用带密钥 HMAC 生成查重摘要。
    /// </summary>
    public string IdentityValue { get; init; } = string.Empty;
}

/// <summary>
/// 登录身份视图。不得暴露身份摘要与密文。
/// </summary>
public sealed record UserIdentityDto(
    long Id,
    string ProviderCode,
    string ProviderAppScope,
    bool IsVerified,
    DateTime? VerifiedAt,
    DateTime CreatedAt);

/// <summary>
/// 修改用户资料请求。
/// </summary>
public sealed class UpdateProfileRequest
{
    /// <summary>
    /// 新昵称。为空表示不修改。
    /// </summary>
    public string? Nickname { get; init; }

    /// <summary>
    /// 新的头像文件 ID。为空且未要求清除时表示不修改。
    /// </summary>
    public long? AvatarFileId { get; init; }

    /// <summary>
    /// 是否清除头像。
    /// </summary>
    public bool RemoveAvatar { get; init; }
}
