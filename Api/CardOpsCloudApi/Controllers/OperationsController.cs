using CardOpsCloudApi.Contracts;
using CardOpsCloudApi.Data;
using CardOpsCloudApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CardOpsCloudApi.Controllers;

[ApiController]
[Route("operations")]
public class OperationsController : ControllerBase
{
    private readonly OperationsDbContext _db;
    private readonly ApiSecurityOptions _security;

    public OperationsController(OperationsDbContext db, IOptions<ApiSecurityOptions> security)
    {
        _db = db;
        _security = security.Value;
    }

    [HttpPost("issue")]
    public async Task<ActionResult<OperationAcceptedResponse>> Issue([FromBody] OperationRequest request, CancellationToken ct)
    {
        return await CreateOperationAsync(OperationType.Issue, request, ct);
    }

    [HttpPost("extend")]
    public async Task<ActionResult<OperationAcceptedResponse>> Extend([FromBody] OperationRequest request, CancellationToken ct)
    {
        return await CreateOperationAsync(OperationType.Extend, request, ct);
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<OperationAcceptedResponse>> Checkout([FromBody] OperationRequest request, CancellationToken ct)
    {
        return await CreateOperationAsync(OperationType.Checkout, request, ct);
    }

    [HttpGet("{operationId:guid}")]
    public async Task<ActionResult<OperationStatusResponse>> GetById([FromRoute] Guid operationId, CancellationToken ct)
    {
        if (!IsIntegrationAuthorized())
        {
            return Unauthorized(new { message = "x-api-key inválido" });
        }

        var operation = await _db.Operations.FirstOrDefaultAsync(x => x.Id == operationId, ct);
        if (operation is null)
        {
            return NotFound(new { message = "Operação não encontrada" });
        }

        return Ok(ToResponse(operation));
    }

    [HttpPatch("{operationId:guid}/cardsnr")]
    public async Task<ActionResult<OperationStatusResponse>> UpdateCardSnr([FromRoute] Guid operationId, [FromBody] UpdateCardSnrRequest request, CancellationToken ct)
    {
        if (!IsIntegrationAuthorized())
        {
            return Unauthorized(new { message = "x-api-key inválido" });
        }

        if (string.IsNullOrWhiteSpace(request.CardSnr))
        {
            return BadRequest(new { message = "cardSnr é obrigatório" });
        }

        var operation = await _db.Operations.FirstOrDefaultAsync(x => x.Id == operationId, ct);
        if (operation is null)
        {
            return NotFound(new { message = "Operação não encontrada" });
        }

        operation.CardSnr = request.CardSnr.Trim();
        operation.UpdatedAtUtc = DateTime.UtcNow;

        _db.OperationEvents.Add(new OperationEventEntity
        {
            OperationId = operation.Id,
            EventType = "cardsnr_updated",
            EventMessage = $"CardSnr atualizado: {operation.CardSnr}",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(operation));
    }

    private async Task<ActionResult<OperationAcceptedResponse>> CreateOperationAsync(OperationType type, OperationRequest request, CancellationToken ct)
    {
        if (!IsIntegrationAuthorized())
        {
            return Unauthorized(new { message = "x-api-key inválido" });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (type != OperationType.Checkout)
        {
            if (!request.Checkin.HasValue || !request.Checkout.HasValue)
            {
                return UnprocessableEntity(new { message = "checkin e checkout são obrigatórios para issue/extend" });
            }

            if (request.Checkout <= request.Checkin)
            {
                return UnprocessableEntity(new { message = "checkout deve ser maior que checkin" });
            }
        }

        var existing = await _db.Operations.FirstOrDefaultAsync(x => x.RequestId == request.RequestId, ct);
        if (existing is not null)
        {
            return Ok(new OperationAcceptedResponse
            {
                Status = "accepted",
                OperationId = existing.Id
            });
        }

        var now = DateTime.UtcNow;
        var operation = new OperationEntity
        {
            Id = Guid.NewGuid(),
            RequestId = request.RequestId,
            Type = type,
            Status = OperationStatus.Pending,
            Room = request.Room,
            Checkin = request.Checkin,
            Checkout = request.Checkout,
            WaitMs = request.WaitMs,
            HotelId = request.HotelId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.Operations.Add(operation);
        _db.OperationEvents.Add(new OperationEventEntity
        {
            OperationId = operation.Id,
            EventType = "pending",
            EventMessage = "Operação recebida pela API pública",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(ct);

        return Accepted(new OperationAcceptedResponse
        {
            Status = "accepted",
            OperationId = operation.Id
        });
    }

    private bool IsIntegrationAuthorized()
    {
        return Request.Headers.TryGetValue("x-api-key", out var key) && key == _security.IntegrationApiKey;
    }

    private static OperationStatusResponse ToResponse(OperationEntity x)
    {
        return new OperationStatusResponse
        {
            OperationId = x.Id,
            RequestId = x.RequestId,
            Type = x.Type.ToString().ToLowerInvariant(),
            Status = x.Status.ToString().ToLowerInvariant(),
            Message = x.ResultMessage,
            CardSnr = x.CardSnr,
            CreatedAtUtc = x.CreatedAtUtc,
            UpdatedAtUtc = x.UpdatedAtUtc
        };
    }
}
