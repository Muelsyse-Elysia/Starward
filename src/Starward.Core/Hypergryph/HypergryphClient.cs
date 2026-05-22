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

    public const string HypergryphLauncherAppCode = "abYeZZ16BPluCFyT";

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
        string url = $"https://launcher.hypergryph.com/api/game/get_latest?version={Uri.EscapeDataString(version ?? "")}&appcode={gameId.AppCode}&channel={gameId.Channel}&sub_channel={gameId.SubChannel}&device_id=&hg_appcode={gameId.LauncherAppCode}&hg_sub_channel={gameId.LauncherSubChannel}&is_sdd=true";
        var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(HypergryphLatestGameInfo), HypergryphJsonContext.Default, cancellationToken) as HypergryphLatestGameInfo;
        if (data?.Package?.Packs is null || data.Package.Packs.Count == 0 || string.IsNullOrWhiteSpace(data.Version))
        {
            throw new InvalidDataException("Can not parse Hypergryph latest game package.");
        }
        return data;
    }


    public async Task<HypergryphLauncherContent> GetArknightsLauncherContentAsync(CancellationToken cancellationToken = default)
    {
        HypergryphGameId gameId = HypergryphGameId.FromGameBiz(GameBiz.arknights_cn)!;
        return await GetLauncherContentAsync(gameId, cancellationToken);
    }


    public async Task<HypergryphLauncherContent> GetLauncherContentAsync(HypergryphGameId gameId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gameId);
        if (!HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.LauncherFeed))
        {
            throw new NotSupportedException($"Hypergryph launcher content is not verified for {gameId.GameBiz}.");
        }

        var commonRequest = new HypergryphLauncherContentRequest
        {
            AppCode = gameId.AppCode,
            Channel = gameId.Channel.ToString(),
            SubChannel = gameId.SubChannel.ToString(),
            Language = "zh-cn",
            Platform = "Windows",
            Source = "launcher",
        };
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

        const string url = "https://launcher.hypergryph.com/api/proxy/web/batch_proxy";
        string json = JsonSerializer.Serialize(request, typeof(HypergryphLauncherBatchProxyRequest), HypergryphJsonContext.Default);
        using var requestContent = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(url, requestContent, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync(typeof(HypergryphLauncherBatchProxyResponse), HypergryphJsonContext.Default, cancellationToken) as HypergryphLauncherBatchProxyResponse;
        List<HypergryphLauncherBatchProxyResponseItem>? proxyResponses = data?.GetProxyResponses();
        if (proxyResponses is null)
        {
            throw new InvalidDataException("Can not parse Hypergryph launcher content.");
        }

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

}
