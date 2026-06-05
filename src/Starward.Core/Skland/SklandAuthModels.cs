using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Skland;

public sealed class SklandScanData
{
    [JsonPropertyName("scanId")]
    public string? ScanId { get; set; }
}


public sealed class SklandTokenData
{
    [JsonPropertyName("token")]
    public string? Token { get; set; }
}


public sealed class SklandGrantCodeData
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }
}


public sealed class SklandCredential
{
    [JsonPropertyName("cred")]
    public string Cred { get; set; } = "";

    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

    [JsonPropertyName("userId")]
    public string? UserId { get; set; }
}


public sealed class SklandBindingData
{
    [JsonPropertyName("list")]
    public List<SklandBindingApp> List { get; set; } = [];
}


public sealed class SklandBindingApp
{
    [JsonPropertyName("appCode")]
    public string? AppCode { get; set; }

    [JsonPropertyName("appName")]
    public string? AppName { get; set; }

    [JsonPropertyName("bindingList")]
    public List<SklandBindingCharacter> BindingList { get; set; } = [];

    [JsonPropertyName("defaultUid")]
    public string? DefaultUid { get; set; }
}


public sealed class SklandBindingCharacter
{
    [JsonPropertyName("uid")]
    public string? Uid { get; set; }

    [JsonPropertyName("isOfficial")]
    public bool IsOfficial { get; set; }

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("channelMasterId")]
    public string? ChannelMasterId { get; set; }

    [JsonPropertyName("channelName")]
    public string? ChannelName { get; set; }

    [JsonPropertyName("nickName")]
    public string? NickName { get; set; }

    [JsonPropertyName("gameName")]
    public string? GameName { get; set; }

    [JsonPropertyName("isDelete")]
    public bool IsDelete { get; set; }

    [JsonPropertyName("roles")]
    public List<SklandBindingRole> Roles { get; set; } = [];

    [JsonPropertyName("defaultRole")]
    public JsonElement? DefaultRole { get; set; }
}


public sealed class SklandBindingRole
{
    [JsonPropertyName("serverId")]
    public string? ServerId { get; set; }

    [JsonPropertyName("roleId")]
    public string? RoleId { get; set; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("isBanned")]
    public bool IsBanned { get; set; }

    [JsonPropertyName("serverType")]
    public string? ServerType { get; set; }

    [JsonPropertyName("serverName")]
    public string? ServerName { get; set; }
}
