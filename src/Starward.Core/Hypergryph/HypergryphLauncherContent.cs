// 文件说明：Hypergryph 启动器公开内容接口模型，描述轮播图与公告资讯。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Hypergryph;

public sealed class HypergryphLauncherContent
{

    public List<HypergryphLauncherBanner> Banners { get; init; } = [];

    public List<HypergryphLauncherAnnouncementGroup> AnnouncementGroups { get; init; } = [];

}


internal sealed class HypergryphLauncherBatchProxyRequest
{

    [JsonPropertyName("proxy_reqs")]
    public List<HypergryphLauncherBatchProxyRequestItem> ProxyRequests { get; set; } = [];

}


internal sealed class HypergryphLauncherBatchProxyRequestItem
{

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [JsonPropertyName("get_banner_req")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HypergryphLauncherContentRequest? GetBannerRequest { get; set; }

    [JsonPropertyName("get_announcement_req")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HypergryphLauncherContentRequest? GetAnnouncementRequest { get; set; }

}


internal sealed class HypergryphLauncherContentRequest
{

    [JsonPropertyName("appcode")]
    public string AppCode { get; set; } = "";

    [JsonPropertyName("language")]
    public string Language { get; set; } = "zh-cn";

    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("sub_channel")]
    public string SubChannel { get; set; } = "";

    [JsonPropertyName("platform")]
    public string Platform { get; set; } = "Windows";

    [JsonPropertyName("source")]
    public string Source { get; set; } = "launcher";

}


internal sealed class HypergryphLauncherBatchProxyResponse
{

    [JsonPropertyName("proxy_rsps")]
    public List<HypergryphLauncherBatchProxyResponseItem>? ProxyResponses { get; set; }

    [JsonPropertyName("proxy_resps")]
    public List<HypergryphLauncherBatchProxyResponseItem>? ProxyResponsesLegacy { get; set; }


    public List<HypergryphLauncherBatchProxyResponseItem>? GetProxyResponses()
    {
        return ProxyResponses ?? ProxyResponsesLegacy;
    }

}


internal sealed class HypergryphLauncherBatchProxyResponseItem
{

    [JsonPropertyName("kind")]
    public string? Kind { get; set; }

    [JsonPropertyName("get_banner_rsp")]
    public HypergryphLauncherBannerResponse? GetBannerResponse { get; set; }

    [JsonPropertyName("get_banner_resp")]
    public HypergryphLauncherBannerResponse? GetBannerResponseLegacy { get; set; }

    [JsonPropertyName("get_announcement_rsp")]
    public HypergryphLauncherAnnouncementResponse? GetAnnouncementResponse { get; set; }

    [JsonPropertyName("get_announcement_resp")]
    public HypergryphLauncherAnnouncementResponse? GetAnnouncementResponseLegacy { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }


    public HypergryphLauncherBannerResponse? GetBannerResponseValue()
    {
        return GetBannerResponse ?? GetBannerResponseLegacy ?? DeserializeExtension<HypergryphLauncherBannerResponse>("get_banner_rsp") ?? DeserializeExtension<HypergryphLauncherBannerResponse>("get_banner_resp");
    }


    public HypergryphLauncherAnnouncementResponse? GetAnnouncementResponseValue()
    {
        return GetAnnouncementResponse ?? GetAnnouncementResponseLegacy ?? DeserializeExtension<HypergryphLauncherAnnouncementResponse>("get_announcement_rsp") ?? DeserializeExtension<HypergryphLauncherAnnouncementResponse>("get_announcement_resp");
    }


    private T? DeserializeExtension<T>(string propertyName)
    {
        if (ExtensionData?.TryGetValue(propertyName, out JsonElement element) is true && element.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            return (T?)JsonSerializer.Deserialize(element.GetRawText(), typeof(T), HypergryphJsonContext.Default);
        }
        return default;
    }

}


public sealed class HypergryphLauncherBannerResponse
{

    [JsonPropertyName("banners")]
    public List<HypergryphLauncherBanner>? Banners { get; set; }

}


public sealed class HypergryphLauncherBanner
{

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("jump_url")]
    public string? JumpUrl { get; set; }

    [JsonPropertyName("need_token")]
    public bool NeedToken { get; set; }

}


public sealed class HypergryphLauncherAnnouncementResponse
{

    [JsonPropertyName("announcements")]
    public List<HypergryphLauncherAnnouncementGroup>? Announcements { get; set; }

    [JsonPropertyName("groups")]
    public List<HypergryphLauncherAnnouncementGroup>? Groups { get; set; }

    [JsonPropertyName("tabs")]
    public List<HypergryphLauncherAnnouncementGroup>? Tabs { get; set; }


    public List<HypergryphLauncherAnnouncementGroup> GetGroups()
    {
        return Tabs ?? Announcements ?? Groups ?? [];
    }

}


public sealed class HypergryphLauncherAnnouncementGroup
{

    [JsonPropertyName("tabName")]
    public string? TabName { get; set; }

    [JsonPropertyName("tab_name")]
    public string? TabNameSnakeCase { get; set; }

    [JsonPropertyName("announcements")]
    public List<HypergryphLauncherAnnouncement>? Announcements { get; set; }


    public string? DisplayTabName => string.IsNullOrWhiteSpace(TabName) ? TabNameSnakeCase : TabName;

}


public sealed class HypergryphLauncherAnnouncement
{

    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("jump_url")]
    public string? JumpUrl { get; set; }

    [JsonPropertyName("need_token")]
    public bool NeedToken { get; set; }

    [JsonPropertyName("start_ts")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? StartTimestamp { get; set; }

}
