using Microsoft.AspNetCore.Mvc;

namespace LogisticsPlatform.WebApi.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "Healthy", application = "LogisticsPlatform.WebApi" });
}
