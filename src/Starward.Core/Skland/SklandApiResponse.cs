using System.Text.Json.Serialization;

namespace Starward.Core.Skland;

public sealed class SklandApiResponse<T>
{
    [JsonPropertyName("code")]
    public int? Code { get; set; }

    [JsonPropertyName("status")]
    public int? Status { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("msg")]
    public string? Msg { get; set; }

    [JsonPropertyName("data")]
    public T? Data { get; set; }

    public int? StatusCode => Code ?? Status;

    public string ErrorMessage => Message ?? Msg ?? "Skland API error";
}
