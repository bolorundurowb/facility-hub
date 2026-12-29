using FacilityHub.DataContext;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Controllers;

[AllowAnonymous]
[ApiController]
public class HealthController(FacilityHubDbContext dbContext) : ControllerBase
{
    [HttpGet("/health")]
    [ProducesResponseType(200)]
    [ProducesResponseType(503)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        try
        {
            if (!await dbContext.Database.CanConnectAsync(cancellationToken))
                return Unavailable();

            var pending = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pending.Any())
                return Unavailable();

            return Ok(new { status = "healthy" });
        }
        catch
        {
            return Unavailable();
        }
    }

    private ObjectResult Unavailable() => StatusCode(503, new { status = "unhealthy" });
}
