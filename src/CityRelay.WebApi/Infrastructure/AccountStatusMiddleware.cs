using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.WebApi.Infrastructure;

/// <summary>
/// 账户状态校验中间件。
/// </summary>
/// <remarks>
/// JWT 令牌本身无状态，签发后在过期前一直有效。平台规范要求
/// “禁用账户不得继续执行受保护业务操作”，因此每次已认证请求都要确认账户仍为正常状态。
/// 该校验按用户主键做一次唯一索引查询，不引入额外表访问。
/// 匿名接口（注册、登录、刷新、健康检查）不参与该校验。
/// </remarks>
public sealed class AccountStatusMiddleware
{
    private readonly RequestDelegate _next;

    public AccountStatusMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        CityRelayDbContext dbContext)
    {
        var userId = CurrentUserContext.TryGetUserId(context.User);

        if (userId is null ||
            IsAnonymousEndpoint(context))
        {
            // 未认证请求或匿名接口交由后续授权阶段处理。
            await _next(context);
            return;
        }

        var status = await dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId.Value)
            .Select(x => (UserStatus?)x.UserStatus)
            .SingleOrDefaultAsync(context.RequestAborted);

        if (status != UserStatus.Normal)
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsJsonAsync(
                new
                {
                    message = status is null
                        ? "账户不存在或令牌已失效。"
                        : "账户已被禁用或注销。"
                },
                context.RequestAborted);

            return;
        }

        await _next(context);
    }

    /// <summary>
    /// 判断当前端点是否显式允许匿名访问。
    /// </summary>
    private static bool IsAnonymousEndpoint(HttpContext context)
    {
        return context.GetEndpoint()?
            .Metadata
            .GetMetadata<IAllowAnonymous>() is not null;
    }
}
