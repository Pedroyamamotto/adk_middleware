using System.ComponentModel.DataAnnotations;

namespace CardOpsCloudApi.Contracts;

public class OperationRequest
{
    [Required]
    [MinLength(6)]
    public string RequestId { get; set; } = string.Empty;

    [Required]
    public string Room { get; set; } = string.Empty;

    public DateTime? Checkin { get; set; }
    public DateTime? Checkout { get; set; }
    public int? WaitMs { get; set; }
    public string? HotelId { get; set; }
}
