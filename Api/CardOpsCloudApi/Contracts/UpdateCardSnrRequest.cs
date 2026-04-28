using System.Text.Json.Serialization;

namespace CardOpsCloudApi.Contracts;

public class UpdateCardSnrRequest
{
    [JsonPropertyName("cardSnr")]
    public string CardSnr { get; set; } = "";
}
