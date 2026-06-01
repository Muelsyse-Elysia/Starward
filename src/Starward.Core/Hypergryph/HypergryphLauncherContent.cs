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


public sealed class GryphlineOfficialNews
{

    public string Language { get; init; } = "";

    public string SiteBaseUrl { get; init; } = "";

    public List<GryphlineOfficialNewsItem> Items { get; init; } = [];

}


internal sealed class GryphlineOfficialNewsResponse
{

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("msg")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public GryphlineOfficialNewsData? Data { get; set; }

}


internal sealed class GryphlineOfficialNewsData
{

    [JsonPropertyName("list")]
    public List<GryphlineOfficialNewsItem>? List { get; set; }

}


public sealed class GryphlineOfficialNewsItem
{

    [JsonPropertyName("cid")]
    public string? Cid { get; set; }

    [JsonPropertyName("tab")]
    public string? Tab { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("displayTime")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? DisplayTime { get; set; }

    [JsonPropertyName("cover")]
    public string? Cover { get; set; }

    [JsonPropertyName("brief")]
    public string? Brief { get; set; }

}


public sealed class GryphlineOfficialVideos
{

    public string Language { get; init; } = "";

    public List<GryphlineOfficialVideoItem> Items { get; init; } = [];

}


internal sealed class GryphlineOfficialVideoResponse
{

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("msg")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public GryphlineOfficialVideoData? Data { get; set; }

}


internal sealed class GryphlineOfficialVideoData
{

    [JsonPropertyName("list")]
    public List<GryphlineOfficialVideoItem>? List { get; set; }

}


public sealed class GryphlineOfficialVideoItem
{

    [JsonPropertyName("cid")]
    public string? Cid { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("content")]
    public GryphlineOfficialVideoContent? Content { get; set; }

    [JsonPropertyName("status")]
    public int? Status { get; set; }

}


public sealed class GryphlineOfficialVideoContent
{

    [JsonPropertyName("cate")]
    public string? Category { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("video")]
    public string? Video { get; set; }

    [JsonPropertyName("cover")]
    public GryphlineOfficialVideoAsset? Cover { get; set; }

    [JsonPropertyName("preview")]
    public GryphlineOfficialVideoAsset? Preview { get; set; }

    [JsonPropertyName("displayTime")]
    public string? DisplayTime { get; set; }

}


public sealed class GryphlineOfficialVideoAsset
{

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? Size { get; set; }

    [JsonPropertyName("width")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int? Width { get; set; }

    [JsonPropertyName("height")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int? Height { get; set; }

    [JsonPropertyName("duration")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? Duration { get; set; }

}


public sealed class YostarOfficialNews
{

    public List<YostarOfficialNewsItem> Items { get; init; } = [];

}


internal sealed class YostarOfficialNewsResponse
{

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public YostarOfficialNewsData? Data { get; set; }

}


internal sealed class YostarOfficialNewsData
{

    [JsonPropertyName("rows")]
    public List<YostarOfficialNewsItem>? Rows { get; set; }

}


public sealed class YostarOfficialNewsItem
{

    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("publishTime")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? PublishTime { get; set; }

    [JsonPropertyName("smallImage")]
    public string? SmallImage { get; set; }

    [JsonPropertyName("bigImage")]
    public string? BigImage { get; set; }

    [JsonPropertyName("link")]
    public string? Link { get; set; }

}


public sealed class YostarOfficialVersion
{

    [JsonPropertyName("image")]
    public string? Image { get; set; }

    [JsonPropertyName("video")]
    public string? Video { get; set; }

    [JsonPropertyName("versionName")]
    public string? VersionName { get; set; }

    [JsonPropertyName("imageM")]
    public string? ImageMobile { get; set; }

    [JsonPropertyName("videoImage")]
    public string? VideoImage { get; set; }

    [JsonPropertyName("avatars")]
    public List<YostarOfficialVersionAvatar>? Avatars { get; set; }

}


public sealed class YostarOfficialVersionAvatar
{

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }

}


internal sealed class YostarOfficialVersionResponse
{

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public YostarOfficialVersion? Data { get; set; }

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

    [JsonPropertyName("get_main_bg_image_req")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HypergryphLauncherContentRequest? GetMainBackgroundImageRequest { get; set; }

}


internal sealed class HypergryphLauncherContentRequest
{

    [JsonIgnore]
    public string LauncherApiBaseUrl { get; set; } = HypergryphClient.HypergryphLauncherApiBaseUrl;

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

    [JsonPropertyName("get_main_bg_image_rsp")]
    public HypergryphLauncherMainBackgroundImageResponse? GetMainBackgroundImageResponse { get; set; }

    [JsonPropertyName("get_main_bg_image_resp")]
    public HypergryphLauncherMainBackgroundImageResponse? GetMainBackgroundImageResponseLegacy { get; set; }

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


    public HypergryphLauncherMainBackgroundImageResponse? GetMainBackgroundImageResponseValue()
    {
        return GetMainBackgroundImageResponse ?? GetMainBackgroundImageResponseLegacy ?? DeserializeExtension<HypergryphLauncherMainBackgroundImageResponse>("get_main_bg_image_rsp") ?? DeserializeExtension<HypergryphLauncherMainBackgroundImageResponse>("get_main_bg_image_resp");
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


public sealed class HypergryphLauncherVisualAssets
{

    public HypergryphLauncherMainBackgroundImage? MainBackgroundImage { get; init; }

}


public sealed class HypergryphLauncherMainBackgroundImageResponse
{

    [JsonPropertyName("main_bg_image")]
    public HypergryphLauncherMainBackgroundImage? MainBackgroundImage { get; set; }

}


public sealed class HypergryphLauncherMainBackgroundImage
{

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("md5")]
    public string? Md5 { get; set; }

    [JsonPropertyName("video_url")]
    public string? VideoUrl { get; set; }

}
