using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 控制器基类：统一把服务层异常映射为 HTTP 状态码。
/// </summary>
public abstract class CityRelayControllerBase : ControllerBase
{
    /// <summary>
    /// 执行返回数据的操作。
    /// </summary>
    protected async Task<ActionResult<T>> ExecuteAsync<T>(
        Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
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
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "数据已被其他操作修改，请刷新后重试。"
            });
        }
    }

    /// <summary>
    /// 执行不返回数据的操作。
    /// </summary>
    protected async Task<ActionResult> ExecuteAsync(
        Func<Task> action)
    {
        try
        {
            await action();
            return NoContent();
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
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "数据已被其他操作修改，请刷新后重试。"
            });
        }
    }
}
