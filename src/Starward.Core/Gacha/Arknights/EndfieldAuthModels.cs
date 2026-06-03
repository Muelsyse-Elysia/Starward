using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

internal sealed class EndfieldOAuthGrantRequest
{

    [JsonPropertyName("type")]
    public int Type { get; set; } = 1;


    [JsonPropertyName("appCode")]
    public string AppCode { get; set; } = "";


    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

}


internal sealed class EndfieldOAuthGrantData
{

    [JsonPropertyName("token")]
    public string? Token { get; set; }

}


internal sealed class EndfieldBindingListData
{

    [JsonPropertyName("list")]
    public List<EndfieldGameBindingInfo> List { get; set; } = [];

}


internal sealed class EndfieldGameBindingInfo
{

    [JsonPropertyName("appCode")]
    public string? AppCode { get; set; }


    [JsonPropertyName("bindingList")]
    public List<EndfieldBindingAccount> BindingList { get; set; } = [];

}


internal sealed class EndfieldBindingAccount
{

    [JsonPropertyName("uid")]
    public string? Uid { get; set; }


    [JsonPropertyName("roles")]
    public List<EndfieldRoleItem> Roles { get; set; } = [];

}


internal sealed class EndfieldU8TokenByUidRequest
{

    [JsonPropertyName("uid")]
    public string Uid { get; set; } = "";


    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

}


internal sealed class EndfieldU8TokenData
{

    [JsonPropertyName("token")]
    public string? Token { get; set; }

}
