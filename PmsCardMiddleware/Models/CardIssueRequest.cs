using System.ComponentModel.DataAnnotations;

namespace PmsCardMiddleware.Models;

public class CardIssueRequest
{
    [Required]
    [MinLength(1)]
    public string Room { get; set; } = string.Empty;

    [Required]
    public DateTime Checkin { get; set; }

    [Required]
    public DateTime Checkout { get; set; }
}
