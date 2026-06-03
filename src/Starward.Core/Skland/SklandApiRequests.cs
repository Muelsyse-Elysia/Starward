using System.Text.Json.Serialization;

namespace Starward.Core.Skland;

public sealed class SklandScanRequest
{
    [JsonPropertyName("appCode")]
    public string AppCode { get; set; } = "";
}


public sealed class SklandTokenByScanCodeRequest
{
    [JsonPropertyName("scanCode")]
    public string ScanCode { get; set; } = "";
}


public sealed class SklandOAuthGrantRequest
{
    [JsonPropertyName("appCode")]
    public string AppCode { get; set; } = "";

    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

    [JsonPropertyName("type")]
    public int Type { get; set; }
}


public sealed class SklandGenerateCredRequest
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("kind")]
    public int Kind { get; set; }
}
