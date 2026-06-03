using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

internal sealed class EndfieldConfirmServerRequest
{

    [JsonPropertyName("token")]
    public string Token { get; set; } = "";


    [JsonPropertyName("serverId")]
    public string ServerId { get; set; } = "";

}


internal sealed class EndfieldQueryRoleListRequest
{

    [JsonPropertyName("token")]
    public string Token { get; set; } = "";


    [JsonPropertyName("serverId")]
    public string ServerId { get; set; } = "";

}
