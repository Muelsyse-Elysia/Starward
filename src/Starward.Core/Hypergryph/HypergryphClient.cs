// 文件说明：HypergryphClient 客户端，封装外部 HTTP/API/gRPC 调用和响应解析。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Starward.Core.Hypergryph;

public class HypergryphClient
{

    public const string ArknightsGameId = "arknights";

    public const string ArknightsAppCode = "GzD1CpaWgmSq1wew";

    public const string EndfieldCnAppCode = "6LL0KJuqHBVz33WK";

    public const string HypergryphLauncherAppCode = "abYeZZ16BPluCFyT";

    public const string HypergryphLauncherApiBaseUrl = "https://launcher.hypergryph.com";

    public const string GryphlineLauncherApiBaseUrl = "https://launcher.gryphline.com";

    public const string GryphlineEndfieldAppCode = "zePXHT2t4L2tKR4m";

    public const string GryphlineLauncherAppCode = "TiaytKBUIEdoEwRT";

    private readonly HttpClient _httpClient;


    public HypergryphClient(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All }) { DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher };
    }


    public async Task<HypergryphLatestGameInfo> GetLatestArknightsGameAsync(string? version = null, CancellationToken cancellationToken = default)
    {
        HypergryphGameId gameId = HypergryphGameId.FromGameBiz(GameBiz.arknights_cn)!;
        return await GetLatestGameAsync(gameId, version, cancellationToken);
    }


    public async Task<HypergryphLatestGameInfo> GetLatestGameAsync(HypergryphGameId gameId, string? version = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gameId);
        if (!HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.PackageMetadata))
        {
            throw new NotSupportedException($"Hypergryph package metadata is not verified for {gameId.GameBiz}.");
        }
        string url = $"{gameId.LauncherApiBaseUrl.TrimEnd('/')}/api/game/get_latest?version={Uri.EscapeDataString(version ?? "")}&appcode={gameId.AppCode}&channel={gameId.Channel}&sub_channel={gameId.SubChannel}&device_id=&hg_appcode={gameId.LauncherAppCode}&hg_sub_channel={gameId.LauncherSubChannel}&is_sdd=true";
        var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(HypergryphLatestGameInfo), HypergryphJsonContext.Default, cancellationToken) as HypergryphLatestGameInfo;
        ValidateLatestGameInfo(data, gameId.GameBiz);
        return data!;
    }


    private static void ValidateLatestGameInfo(HypergryphLatestGameInfo? data, GameBiz gameBiz)
    {
        if (data is null || string.IsNullOrWhiteSpace(data.Version))
        {
            throw new InvalidDataException($"Can not parse Hypergryph latest game version for {gameBiz}.");
        }
        if (data.Package?.Packs is not { Count: > 0 })
        {
            throw new InvalidDataException($"Can not parse Hypergryph latest game package for {gameBiz}.");
        }
        if (data.Package.TotalSize <= 0)
        {
            throw new InvalidDataException($"Hypergryph latest game package total size is invalid for {gameBiz}.");
        }
        ValidatePackagePacks(data.Package.Packs, gameBiz, "package");
        if (data.Patch is not null)
        {
            ValidatePatchPackage(data.Patch, gameBiz);
        }
    }


    private static void ValidatePatchPackage(HypergryphGamePatchPackage patch, GameBiz gameBiz)
    {
        if (!IsValidPackageUrl(patch.Url))
        {
            throw new InvalidDataException($"Hypergryph latest game patch url is invalid for {gameBiz}.");
        }
        if (patch.PackageSize <= 0)
        {
            throw new InvalidDataException($"Hypergryph latest game patch size is invalid for {gameBiz}.");
        }
        if (!IsMd5(patch.MD5))
        {
            throw new InvalidDataException($"Hypergryph latest game patch md5 is invalid for {gameBiz}.");
        }
        if (patch.Patches is not { Count: > 0 })
        {
            throw new InvalidDataException($"Can not parse Hypergryph latest game patch for {gameBiz}.");
        }
        if (patch.TotalSize <= 0)
        {
            throw new InvalidDataException($"Hypergryph latest game patch total size is invalid for {gameBiz}.");
        }
        ValidatePackagePacks(patch.Patches, gameBiz, "patch");
    }


    private static void ValidatePackagePacks(List<HypergryphGamePackagePack> packs, GameBiz gameBiz, string kind)
    {
        for (int i = 0; i < packs.Count; i++)
        {
            HypergryphGamePackagePack pack = packs[i];
            if (!IsValidPackageUrl(pack.Url))
            {
                throw new InvalidDataException($"Hypergryph {kind} pack url is invalid for {gameBiz} at index {i}.");
            }
            if (pack.PackageSize <= 0)
            {
                throw new InvalidDataException($"Hypergryph {kind} pack size is invalid for {gameBiz} at index {i}.");
            }
            if (!IsMd5(pack.MD5))
            {
                throw new InvalidDataException($"Hypergryph {kind} pack md5 is invalid for {gameBiz} at index {i}.");
            }
        }
    }


    private static bool IsValidPackageUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";
    }


    private static bool IsMd5(string? value)
    {
        return value?.Length == 32 && value.All(Uri.IsHexDigit);
    }


    public async Task<HypergryphLauncherContent> GetArknightsLauncherContentAsync(CancellationToken cancellationToken = default)
    {
        HypergryphGameId gameId = HypergryphGameId.FromGameBiz(GameBiz.arknights_cn)!;
        return await GetLauncherContentAsync(gameId, cancellationToken);
    }


    public async Task<GryphlineOfficialNews> GetEndfieldOfficialNewsAsync(string? language = null, CancellationToken cancellationToken = default)
    {
        return await GetEndfieldOfficialNewsAsync(GameBiz.endfield_global, language, cancellationToken);
    }


    public async Task<GryphlineOfficialNews> GetEndfieldOfficialNewsAsync(GameBiz gameBiz, string? language = null, CancellationToken cancellationToken = default)
    {
        if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.OfficialNewsFeed))
        {
            throw new NotSupportedException($"Endfield official news feed is not verified for {gameBiz}.");
        }

        (string endpoint, string appCode, string siteBaseUrl, string lang) = gameBiz.Value switch
        {
            GameBiz.endfield_cn => ("https://web-news.hypergryph.com/api/bulletin", "endfield_web", "https://endfield.hypergryph.com", "zh-cn"),
            GameBiz.endfield_global => ("https://web-news.gryphline.com/api/bulletin", "arknights_endfield_official", "https://endfield.gryphline.com", GetEndfieldOfficialLanguage(LanguageUtil.FilterLanguage(language))),
            _ => throw new NotSupportedException($"Endfield official news feed is not verified for {gameBiz}."),
        };

        GryphlineOfficialNews news = await GetEndfieldOfficialNewsByLanguageAsync(endpoint, appCode, siteBaseUrl, lang, cancellationToken);
        if (gameBiz.Value is GameBiz.endfield_global && news.Items.Count == 0 && lang != "en-us")
        {
            news = await GetEndfieldOfficialNewsByLanguageAsync(endpoint, appCode, siteBaseUrl, "en-us", cancellationToken);
        }
        return news;
    }


    private async Task<GryphlineOfficialNews> GetEndfieldOfficialNewsByLanguageAsync(string endpoint, string appCode, string siteBaseUrl, string lang, CancellationToken cancellationToken)
    {
        string url = $"{endpoint}?lang={Uri.EscapeDataString(lang)}&code={Uri.EscapeDataString(appCode)}&page=1&pageSize=12&tabs%5B%5D=notices&tabs%5B%5D=news&tabs%5B%5D=events";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(GryphlineOfficialNewsResponse), HypergryphJsonContext.Default, cancellationToken) as GryphlineOfficialNewsResponse;
        if (data is null || data.Code != 0 || data.Data?.List is null)
        {
            throw new InvalidDataException("Can not parse Endfield official news feed.");
        }
        return new GryphlineOfficialNews
        {
            Language = lang,
            SiteBaseUrl = siteBaseUrl,
            Items = data.Data.List,
        };
    }


    private static string GetEndfieldOfficialLanguage(string language)
    {
        return language switch
        {
            "zh-cn" => "zh-tw",
            "es-es" => "es-mx",
            "pt-pt" => "pt-br",
            "en-us" or "zh-tw" or "ja-jp" or "ko-kr" or "es-mx" or "pt-br" or "fr-fr" or "de-de" or "ru-ru" or "it-it" or "id-id" or "th-th" or "vi-vn" => language,
            _ => "en-us",
        };
    }


    public async Task<GryphlineOfficialVideos> GetEndfieldOfficialVideosAsync(string? language = null, CancellationToken cancellationToken = default)
    {
        return await GetEndfieldOfficialVideosAsync(GameBiz.endfield_global, language, cancellationToken);
    }


    public async Task<GryphlineOfficialVideos> GetEndfieldOfficialVideosAsync(GameBiz gameBiz, string? language = null, CancellationToken cancellationToken = default)
    {
        if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.OfficialVisualAssets))
        {
            throw new NotSupportedException($"Endfield official visual assets are not verified for {gameBiz}.");
        }

        string endpoint = gameBiz.Value switch
        {
            GameBiz.endfield_cn => "https://endfield.hypergryph.com/api/content/info_video",
            GameBiz.endfield_global => "https://endfield.gryphline.com/api/content/info_video",
            _ => throw new NotSupportedException($"Endfield official visual assets are not verified for {gameBiz}."),
        };
        string lang = gameBiz.Value is GameBiz.endfield_cn
            ? "zh-cn"
            : GetEndfieldOfficialLanguage(LanguageUtil.FilterLanguage(language));
        GryphlineOfficialVideos videos = await GetEndfieldOfficialVideosByLanguageAsync(endpoint, lang, cancellationToken);
        if (gameBiz.Value is GameBiz.endfield_global && videos.Items.Count == 0 && lang != "en-us")
        {
            videos = await GetEndfieldOfficialVideosByLanguageAsync(endpoint, "en-us", cancellationToken);
        }
        return videos;
    }


    private async Task<GryphlineOfficialVideos> GetEndfieldOfficialVideosByLanguageAsync(string endpoint, string lang, CancellationToken cancellationToken)
    {
        string url = $"{endpoint}?lang={Uri.EscapeDataString(lang)}&page=1&pageSize=10";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(GryphlineOfficialVideoResponse), HypergryphJsonContext.Default, cancellationToken) as GryphlineOfficialVideoResponse;
        if (data is null || data.Code != 0 || data.Data?.List is null)
        {
            throw new InvalidDataException("Can not parse Endfield official visual assets.");
        }
        return new GryphlineOfficialVideos
        {
            Language = lang,
            Items = data.Data.List,
        };
    }


    public async Task<YostarOfficialNews> GetArknightsGlobalOfficialNewsAsync(CancellationToken cancellationToken = default)
    {
        if (!HypergryphGameRegistry.HasCapability(GameBiz.arknights_global, HypergryphGameCapabilityKind.OfficialNewsFeed))
        {
            throw new NotSupportedException("Arknights global official news feed is not verified.");
        }
        const string url = "https://www.arknights.global/api/resource/news/list?index=1&size=12&type=latest";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(YostarOfficialNewsResponse), HypergryphJsonContext.Default, cancellationToken) as YostarOfficialNewsResponse;
        if (data is null || data.Code != 0 || data.Data?.Rows is null)
        {
            throw new InvalidDataException("Can not parse Arknights Global official news feed.");
        }
        return new YostarOfficialNews
        {
            Items = data.Data.Rows,
        };
    }


    public async Task<YostarOfficialVersion> GetArknightsGlobalOfficialVersionAsync(CancellationToken cancellationToken = default)
    {
        if (!HypergryphGameRegistry.HasCapability(GameBiz.arknights_global, HypergryphGameCapabilityKind.OfficialVisualAssets))
        {
            throw new NotSupportedException("Arknights global official visual assets are not verified.");
        }
        const string url = "https://www.arknights.global/api/resource/version";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(YostarOfficialVersionResponse), HypergryphJsonContext.Default, cancellationToken) as YostarOfficialVersionResponse;
        if (data is null || data.Code != 0 || data.Data is null)
        {
            throw new InvalidDataException("Can not parse Arknights Global official visual assets.");
        }
        return data.Data;
    }


    public async Task<HypergryphLauncherVisualAssets> GetLauncherVisualAssetsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        return await GetLauncherVisualAssetsAsync(gameBiz, null, cancellationToken);
    }


    public async Task<HypergryphLauncherVisualAssets> GetLauncherVisualAssetsAsync(GameBiz gameBiz, string? language, CancellationToken cancellationToken = default)
    {
        if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherVisualAssets))
        {
            throw new NotSupportedException($"Hypergryph launcher visual assets are not verified for {gameBiz}.");
        }
        HypergryphGameId gameId = HypergryphGameId.FromGameBiz(gameBiz)
            ?? throw new NotSupportedException($"Hypergryph launcher identity is not verified for {gameBiz}.");

        var request = new HypergryphLauncherBatchProxyRequest
        {
            ProxyRequests =
            [
                new()
                {
                    Kind = "get_main_bg_image",
                    GetMainBackgroundImageRequest = CreateLauncherContentRequest(gameId, language),
                },
            ],
        };
        List<HypergryphLauncherBatchProxyResponseItem> proxyResponses = await SendLauncherBatchProxyAsync(request, cancellationToken);
        HypergryphLauncherMainBackgroundImage? mainBackgroundImage = proxyResponses
            .Select(x => x.GetMainBackgroundImageResponseValue()?.MainBackgroundImage)
            .FirstOrDefault(x => x is not null);
        if (mainBackgroundImage is null)
        {
            throw new InvalidDataException("Can not parse Hypergryph launcher visual assets.");
        }
        return new HypergryphLauncherVisualAssets
        {
            MainBackgroundImage = mainBackgroundImage,
        };
    }


    public async Task<HypergryphLauncherContent> GetLauncherContentAsync(HypergryphGameId gameId, CancellationToken cancellationToken = default)
    {
        return await GetLauncherContentAsync(gameId, null, cancellationToken);
    }


    public async Task<HypergryphLauncherContent> GetLauncherContentAsync(HypergryphGameId gameId, string? language, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gameId);
        if (!HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.LauncherFeed))
        {
            throw new NotSupportedException($"Hypergryph launcher content is not verified for {gameId.GameBiz}.");
        }

        var commonRequest = CreateLauncherContentRequest(gameId, GetLauncherContentLanguage(gameId, language));
        var request = new HypergryphLauncherBatchProxyRequest
        {
            ProxyRequests =
            [
                new()
                {
                    Kind = "get_banner",
                    GetBannerRequest = commonRequest,
                },
                new()
                {
                    Kind = "get_announcement",
                    GetAnnouncementRequest = commonRequest,
                },
            ],
        };

        List<HypergryphLauncherBatchProxyResponseItem> proxyResponses = await SendLauncherBatchProxyAsync(request, cancellationToken);

        List<HypergryphLauncherBanner> banners = [];
        List<HypergryphLauncherAnnouncementGroup> announcementGroups = [];
        foreach (var item in proxyResponses)
        {
            if (item.GetBannerResponseValue() is HypergryphLauncherBannerResponse bannerResponse)
            {
                banners.AddRange(bannerResponse.Banners ?? []);
            }
            if (item.GetAnnouncementResponseValue() is HypergryphLauncherAnnouncementResponse announcementResponse)
            {
                announcementGroups.AddRange(announcementResponse.GetGroups());
            }
        }

        return new HypergryphLauncherContent
        {
            Banners = banners,
            AnnouncementGroups = announcementGroups,
        };
    }


    private static HypergryphLauncherContentRequest CreateLauncherContentRequest(HypergryphGameId gameId, string? language = null)
    {
        return new()
        {
            LauncherApiBaseUrl = gameId.LauncherApiBaseUrl,
            AppCode = gameId.AppCode,
            Channel = gameId.Channel.ToString(),
            SubChannel = gameId.SubChannel.ToString(),
            Language = GetLauncherContentLanguage(gameId, language),
            Platform = "Windows",
            Source = "launcher",
        };
    }


    public static string GetLauncherContentLanguage(HypergryphGameId gameId, string? language = null)
    {
        ArgumentNullException.ThrowIfNull(gameId);
        string launcherApiBaseUrl = gameId.LauncherApiBaseUrl.TrimEnd('/');
        if (string.Equals(launcherApiBaseUrl, GryphlineLauncherApiBaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            return GetEndfieldOfficialLanguage(LanguageUtil.FilterLanguage(language));
        }
        return "zh-cn";
    }


    private async Task<List<HypergryphLauncherBatchProxyResponseItem>> SendLauncherBatchProxyAsync(HypergryphLauncherBatchProxyRequest request, CancellationToken cancellationToken)
    {
        string url = $"{GetLauncherApiBaseUrl(request).TrimEnd('/')}/api/proxy/web/batch_proxy";
        string json = JsonSerializer.Serialize(request, typeof(HypergryphLauncherBatchProxyRequest), HypergryphJsonContext.Default);
        using var requestContent = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(url, requestContent, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(HypergryphLauncherBatchProxyResponse), HypergryphJsonContext.Default, cancellationToken) as HypergryphLauncherBatchProxyResponse;
        return data?.GetProxyResponses() ?? throw new InvalidDataException("Can not parse Hypergryph launcher batch proxy response.");
    }


    private static string GetLauncherApiBaseUrl(HypergryphLauncherBatchProxyRequest request)
    {
        return request.ProxyRequests
            .Select(x => x.GetBannerRequest ?? x.GetAnnouncementRequest ?? x.GetMainBackgroundImageRequest)
            .Select(x => x?.LauncherApiBaseUrl)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))
            ?? HypergryphLauncherApiBaseUrl;
    }

}
