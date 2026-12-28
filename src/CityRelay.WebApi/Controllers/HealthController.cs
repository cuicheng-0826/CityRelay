using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            application = "CityRelay"
        });
    }
}