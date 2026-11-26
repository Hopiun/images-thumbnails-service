namespace thumbnails_service.Controllers;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("health")]
public class HealthController: ControllerBase
{
    [HttpGet("live")]
    public IActionResult Live() => Ok(new
    {
        service = "thumbnails_service",
        status = "live",
        timestamp = DateTime.UtcNow
    });
}
