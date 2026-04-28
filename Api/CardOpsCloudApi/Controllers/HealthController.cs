using CardOpsCloudApi.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CardOpsCloudApi.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    private readonly OperationsDbContext _db;

    public HealthController(OperationsDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        var canConnect = await _db.Database.CanConnectAsync(ct);
        if (!canConnect)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "error", database = "offline" });
        }

        return Ok(new { status = "ok", database = "online" });
    }
}
