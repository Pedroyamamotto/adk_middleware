using CardOpsCloudApi.Contracts;
using CardOpsCloudApi.Data;
using CardOpsCloudApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CardOpsCloudApi.Controllers;

[ApiController]
[Route("agent")]
public class AgentController : ControllerBase
{
    private readonly OperationsDbContext _db;
    private readonly ApiSecurityOptions _security;

    public AgentController(OperationsDbContext db, IOptions<ApiSecurityOptions> security)
    {
        _db = db;
        _security = security.Value;
    }

    [HttpPost("heartbeat")]
    public async Task<ActionResult<object>> Heartbeat([FromBody] AgentHeartbeatRequest request, CancellationToken ct)
    {
        if (!IsAgentAuthorized())
        {
            return Unauthorized(new { message = "x-agent-key inválido" });
        }

        var now = DateTime.UtcNow;
        var agent = await _db.Agents.FirstOrDefaultAsync(x => x.Id == request.AgentId, ct);
        if (agent is null)
        {
            agent = new AgentEntity
            {
                Id = request.AgentId,
                HotelId = request.HotelId,
                MachineName = request.MachineName,
                LastHeartbeatUtc = now,
                IsOnline = true,
                UpdatedAtUtc = now
            };
            _db.Agents.Add(agent);
        }
        else
        {
            agent.HotelId = request.HotelId;
            agent.MachineName = request.MachineName;
            agent.LastHeartbeatUtc = now;
            agent.IsOnline = true;
            agent.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { status = "ok" });
    }

    [HttpGet("next")]
    public async Task<ActionResult<AgentOperationResponse>> Next([FromQuery] string agentId, [FromQuery] string hotelId, CancellationToken ct)
    {
        if (!IsAgentAuthorized())
        {
            return Unauthorized(new { message = "x-agent-key inválido" });
        }

        var operation = await _db.Operations
            .Where(x => x.Status == OperationStatus.Pending && (x.HotelId == null || x.HotelId == hotelId))
            .OrderBy(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (operation is null)
        {
            return NoContent();
        }

        operation.Status = OperationStatus.Processing;
        operation.AgentId = agentId;
        operation.UpdatedAtUtc = DateTime.UtcNow;

        _db.OperationEvents.Add(new OperationEventEntity
        {
            OperationId = operation.Id,
            EventType = "processing",
            EventMessage = $"Operação em execução pelo agente {agentId}",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        return Ok(new AgentOperationResponse
        {
            OperationId = operation.Id,
            Type = operation.Type.ToString().ToLowerInvariant(),
            Room = operation.Room,
            Checkin = operation.Checkin,
            Checkout = operation.Checkout,
            WaitMs = operation.WaitMs,
            RequestId = operation.RequestId
        });
    }

    [HttpPost("operations/{operationId:guid}/result")]
    public async Task<ActionResult<object>> Result([FromRoute] Guid operationId, [FromBody] AgentOperationResultRequest request, CancellationToken ct)
    {
        if (!IsAgentAuthorized())
        {
            return Unauthorized(new { message = "x-agent-key inválido" });
        }

        var operation = await _db.Operations.FirstOrDefaultAsync(x => x.Id == operationId, ct);
        if (operation is null)
        {
            return NotFound(new { message = "Operação não encontrada" });
        }

        var now = DateTime.UtcNow;
        operation.Status = request.Success ? OperationStatus.Completed : OperationStatus.Failed;
        operation.ResultMessage = request.Message;
        operation.CardSnr = request.CardSnr;
        operation.AgentId = request.AgentId;
        operation.UpdatedAtUtc = now;

        _db.OperationEvents.Add(new OperationEventEntity
        {
            OperationId = operation.Id,
            EventType = request.Success ? "completed" : "failed",
            EventMessage = request.Message,
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(ct);
        return Ok(new { status = operation.Status.ToString().ToLowerInvariant() });
    }

    private bool IsAgentAuthorized()
    {
        return Request.Headers.TryGetValue("x-agent-key", out var key) && key == _security.AgentApiKey;
    }
}
