using Microsoft.AspNetCore.Mvc;
using PmsCardMiddleware.Models;
using PmsCardMiddleware.Services;

namespace PmsCardMiddleware.Controllers;

[ApiController]
[Route("card")]
public class CardController : ControllerBase
{
    private readonly ICardService _cardService;

    public CardController(ICardService cardService)
    {
        _cardService = cardService;
    }

    [HttpGet("health")]
    public ActionResult<object> Health()
    {
        var result = _cardService.CheckSdk();
        if (!result.Success)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "error",
                message = result.Message,
                returnCode = result.ReturnCode
            });
        }

        return Ok(new
        {
            status = "success",
            message = result.Message,
            returnCode = result.ReturnCode
        });
    }

    [HttpPost("issue")]
    public ActionResult<CardOperationResponse> Issue([FromBody] CardIssueRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new CardOperationResponse
            {
                Status = "error",
                Message = "Payload inválido. Verifique room, checkin e checkout."
            });
        }

        var result = _cardService.IssueGuestCard(request);
        if (!result.Success)
        {
            if (result.IsValidationError)
            {
                return UnprocessableEntity(new CardOperationResponse
                {
                    Status = "error",
                    Message = result.Message
                });
            }

            if (result.IsSdkOrHardwareError)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new CardOperationResponse
                {
                    Status = "error",
                    Message = result.Message
                });
            }

            return StatusCode(StatusCodes.Status500InternalServerError, new CardOperationResponse
            {
                Status = "error",
                Message = result.Message
            });
        }

        return Ok(new CardOperationResponse
        {
            Status = "success",
            Message = result.Message,
            CardSnr = result.CardSnr
        });
    }
}
