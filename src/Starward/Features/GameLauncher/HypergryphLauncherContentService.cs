// 文件说明：Hypergryph 启动器公开内容服务，将官方 feed 转换为启动器可展示模型。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Core.Localization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

internal sealed class HypergryphLauncherContentService
{

    private readonly ILogger<HypergryphLauncherContentService> _logger;

    private readonly HypergryphClient _client;

    private readonly IMemoryCache _memoryCache;


    public HypergryphLauncherContentService(ILogger<HypergryphLauncherContentService> logger, HypergryphClient client, IMemoryCache memoryCache)
    {
        _logger = logger;
        _client = client;
        _memoryCache = memoryCache;
    }


    public async Task<GameLauncherFeedContent?> GetLauncherContentAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        GameBiz sourceGameBiz = GetLauncherContentSourceGameBiz(gameBiz);
        if (!HypergryphGameRegistry.HasCapability(sourceGameBiz, HypergryphGameCapabilityKind.LauncherFeed))
        {
            return await GetOfficialNewsContentAsync(gameBiz, cancellationToken);
        }
        HypergryphGameId? hypergryphGameId = HypergryphGameId.FromGameBiz(sourceGameBiz);
        if (hypergryphGameId is null)
        {
            return null;
        }
        string language = GetLauncherFeedLanguage(hypergryphGameId);
        string cacheKey = $"{nameof(HypergryphLauncherContent)}_{sourceGameBiz}_{language}";
        if (!_memoryCache.TryGetValue(cacheKey, out GameLauncherFeedContent? feed))
        {
            try
            {
                HypergryphLauncherContent content = await _client.GetLauncherContentAsync(hypergryphGameId, language, cancellationToken);
                feed = ConvertToFeedContent(content);
                _memoryCache.Set(cacheKey, feed, TimeSpan.FromMinutes(1));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Get Hypergryph launcher content failed for {GameBiz}.", gameBiz);
                return null;
            }
        }
        return feed;
    }


    private static GameBiz GetLauncherContentSourceGameBiz(GameBiz gameBiz)
    {
        if (HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherFeed))
        {
            return gameBiz;
        }
        return gameBiz.Value switch
        {
            GameBiz.arknights_bilibili => GameBiz.arknights_cn,
            GameBiz.endfield_bilibili => GameBiz.endfield_cn,
            _ => gameBiz,
        };
    }


    private static string GetLauncherFeedLanguage(HypergryphGameId gameId)
    {
        string? language = gameId.GameBiz == GameBiz.endfield_global
            ? CultureInfo.CurrentUICulture.Name
            : null;
        return HypergryphClient.GetLauncherContentLanguage(gameId, language);
    }


    private async Task<GameLauncherFeedContent?> GetOfficialNewsContentAsync(GameBiz gameBiz, CancellationToken cancellationToken)
    {
        if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.OfficialNewsFeed))
        {
            return null;
        }

        return gameBiz.Value switch
        {
            GameBiz.arknights_global => await GetArknightsGlobalOfficialNewsContentAsync(cancellationToken),
            GameBiz.endfield_cn or GameBiz.endfield_global => await GetEndfieldOfficialNewsContentAsync(gameBiz, cancellationToken),
            _ => null,
        };
    }


    private async Task<GameLauncherFeedContent?> GetArknightsGlobalOfficialNewsContentAsync(CancellationToken cancellationToken)
    {
        string cacheKey = $"{nameof(YostarOfficialNews)}_{GameBiz.arknights_global}";
        if (!_memoryCache.TryGetValue(cacheKey, out GameLauncherFeedContent? feed))
        {
            try
            {
                YostarOfficialNews news = await _client.GetArknightsGlobalOfficialNewsAsync(cancellationToken);
                feed = ConvertOfficialNewsToFeedContent(news);
                _memoryCache.Set(cacheKey, feed, TimeSpan.FromMinutes(1));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Get Yostar official news feed failed for {GameBiz}.", GameBiz.arknights_global);
                return null;
            }
        }
        return feed;
    }


    private async Task<GameLauncherFeedContent?> GetEndfieldOfficialNewsContentAsync(GameBiz gameBiz, CancellationToken cancellationToken)
    {
        string language = gameBiz == GameBiz.endfield_cn ? "zh-cn" : LanguageUtil.FilterLanguage(CultureInfo.CurrentUICulture.Name);
        string cacheKey = $"{nameof(GryphlineOfficialNews)}_{gameBiz}_{language}";
        if (!_memoryCache.TryGetValue(cacheKey, out GameLauncherFeedContent? feed))
        {
            try
            {
                GryphlineOfficialNews news = await _client.GetEndfieldOfficialNewsAsync(gameBiz, language, cancellationToken);
                feed = ConvertOfficialNewsToFeedContent(news);
                _memoryCache.Set(cacheKey, feed, TimeSpan.FromMinutes(1));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Get Endfield official news feed failed for {GameBiz}.", gameBiz);
                return null;
            }
        }
        return feed;
    }


    private static GameLauncherFeedContent? ConvertToFeedContent(HypergryphLauncherContent content)
    {
        List<GameBanner> banners = content.Banners
            .Where(x => IsPublicUrl(x.Url))
            .Select((x, i) => new GameBanner
            {
                Id = i.ToString(CultureInfo.InvariantCulture),
                Image = new GameImage
                {
                    Url = x.Url!,
                    Link = IsAllowedPublicNavigationUrl(x.JumpUrl) ? x.JumpUrl! : "",
                },
            })
            .ToList();

        List<GamePostGroup> postGroups = content.AnnouncementGroups
            .Select(x => new GamePostGroup
            {
                Header = string.IsNullOrWhiteSpace(x.DisplayTabName) ? CoreLang.PostType_Announcement : x.DisplayTabName!,
                List = ConvertAnnouncements(x.Announcements),
            })
            .Where(x => x.List.Count > 0)
            .ToList();

        return banners.Count > 0 || postGroups.Count > 0
            ? new GameLauncherFeedContent(banners, postGroups)
            : null;
    }


    private static GameLauncherFeedContent? ConvertOfficialNewsToFeedContent(GryphlineOfficialNews news)
    {
        List<GryphlineOfficialNewsItem> items = news.Items
            .Where(x => !string.IsNullOrWhiteSpace(x.Cid) && !string.IsNullOrWhiteSpace(x.Title))
            .Where(x => IsAllowedPublicNavigationUrl(GetEndfieldOfficialNewsLink(news, x)))
            .ToList();
        List<GameBanner> banners = items
            .Where(x => IsPublicUrl(x.Cover))
            .Select((x, i) => new GameBanner
            {
                Id = x.Cid!,
                Image = new GameImage
                {
                    Url = x.Cover!,
                    Link = GetEndfieldOfficialNewsLink(news, x)!,
                },
            })
            .ToList();
        List<GamePostGroup> postGroups = items
            .GroupBy(x => GetGryphlinePostType(x.Tab))
            .OrderBy(x => x.Key)
            .Select(x => new GamePostGroup
            {
                Header = LocalizeOfficialNewsPostType(x.Key),
                List = x.Select((item, i) => new GamePost
                {
                    Id = item.Cid!,
                    Type = x.Key,
                    Title = StripHtmlTags(item.Title!),
                    Link = GetEndfieldOfficialNewsLink(news, item)!,
                    Date = FormatDate(item.DisplayTime),
                }).ToList(),
            })
            .Where(x => x.List.Count > 0)
            .ToList();

        return banners.Count > 0 || postGroups.Count > 0
            ? new GameLauncherFeedContent(banners, postGroups)
            : null;
    }


    private static GameLauncherFeedContent? ConvertOfficialNewsToFeedContent(YostarOfficialNews news)
    {
        List<YostarOfficialNewsItem> items = news.Items
            .Where(x => x.Id is > 0 && !string.IsNullOrWhiteSpace(x.Title))
            .Where(x => IsAllowedPublicNavigationUrl(GetYostarOfficialNewsLink(x)))
            .ToList();
        List<GameBanner> banners = items
            .Select(x => new { Item = x, ImageUrl = GetYostarOfficialNewsImageUrl(x) })
            .Where(x => IsPublicUrl(x.ImageUrl))
            .Select(x => new GameBanner
            {
                Id = x.Item.Id!.Value.ToString(CultureInfo.InvariantCulture),
                Image = new GameImage
                {
                    Url = x.ImageUrl!,
                    Link = GetYostarOfficialNewsLink(x.Item)!,
                },
            })
            .ToList();
        List<GamePostGroup> postGroups = items
            .GroupBy(x => GetYostarPostType(x.Type))
            .OrderBy(x => x.Key)
            .Select(x => new GamePostGroup
            {
                Header = LocalizeOfficialNewsPostType(x.Key),
                List = x.Select(item => new GamePost
                {
                    Id = item.Id!.Value.ToString(CultureInfo.InvariantCulture),
                    Type = x.Key,
                    Title = StripHtmlTags(item.Title!),
                    Link = GetYostarOfficialNewsLink(item)!,
                    Date = FormatDate(item.PublishTime),
                }).ToList(),
            })
            .Where(x => x.List.Count > 0)
            .ToList();

        return banners.Count > 0 || postGroups.Count > 0
            ? new GameLauncherFeedContent(banners, postGroups)
            : null;
    }


    private static List<GamePost> ConvertAnnouncements(List<HypergryphLauncherAnnouncement>? announcements)
    {
        if (announcements is null || announcements.Count == 0)
        {
            return [];
        }
        return announcements
            .Where(x => !string.IsNullOrWhiteSpace(x.Content) && IsAllowedPublicNavigationUrl(x.JumpUrl))
            .Select((x, i) => new GamePost
            {
                Id = i.ToString(CultureInfo.InvariantCulture),
                Type = GamePostType.POST_TYPE_ANNOUNCE,
                Title = StripHtmlTags(x.Content!),
                Link = x.JumpUrl!,
                Date = FormatDate(x.StartTimestamp),
            })
            .ToList();
    }


    private static string? GetEndfieldOfficialNewsLink(GryphlineOfficialNews news, GryphlineOfficialNewsItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.Cid))
        {
            string siteBaseUrl = string.IsNullOrWhiteSpace(news.SiteBaseUrl) ? "https://endfield.gryphline.com" : news.SiteBaseUrl.TrimEnd('/');
            string linkLanguage = string.IsNullOrWhiteSpace(news.Language) ? "en-us" : news.Language;
            return $"{siteBaseUrl}/{linkLanguage}/news/{Uri.EscapeDataString(item.Cid)}";
        }
        return null;
    }


    private static string? GetYostarOfficialNewsLink(YostarOfficialNewsItem item)
    {
        if (IsAllowedPublicNavigationUrl(item.Link))
        {
            return item.Link;
        }
        return item.Id is > 0
            ? $"https://arknights.global/news/{item.Id.Value.ToString(CultureInfo.InvariantCulture)}"
            : null;
    }


    private static string? GetYostarOfficialNewsImageUrl(YostarOfficialNewsItem item)
    {
        return IsPublicUrl(item.BigImage) ? item.BigImage : item.SmallImage;
    }


    private static string LocalizeOfficialNewsPostType(string postType)
    {
        return postType switch
        {
            GamePostType.POST_TYPE_ACTIVITY => CoreLang.PostType_Activity,
            GamePostType.POST_TYPE_INFO => CoreLang.PostType_Information,
            _ => CoreLang.PostType_Announcement,
        };
    }


    private static string GetGryphlinePostType(string? tab)
    {
        return tab?.ToLowerInvariant() switch
        {
            "events" => GamePostType.POST_TYPE_ACTIVITY,
            "news" => GamePostType.POST_TYPE_INFO,
            _ => GamePostType.POST_TYPE_ANNOUNCE,
        };
    }


    private static string GetYostarPostType(string? type)
    {
        return type?.ToLowerInvariant() switch
        {
            "event" or "contest" => GamePostType.POST_TYPE_ACTIVITY,
            "news" => GamePostType.POST_TYPE_INFO,
            _ => GamePostType.POST_TYPE_ANNOUNCE,
        };
    }


    private static bool IsPublicUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";
    }


    internal static bool IsAllowedPublicNavigationUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && IsAllowedPublicNavigationUri(uri);
    }


    internal static bool IsAllowedPublicNavigationUri(Uri uri)
    {
        if (uri.Scheme is not ("http" or "https"))
        {
            return false;
        }

        string host = uri.Host.ToLowerInvariant();
        if (IsBlockedNavigationHost(host))
        {
            return false;
        }

        string pathAndQuery = Uri.UnescapeDataString(uri.PathAndQuery).ToLowerInvariant();
        return !IsBlockedNavigationPath(pathAndQuery);
    }


    private static bool IsBlockedNavigationHost(string host)
    {
        return host is "play.google.com"
                   or "googleplaygames.com"
                   or "apps.apple.com"
                   or "github.com"
                   or "raw.githubusercontent.com"
                   or "objects.githubusercontent.com"
                   or "githubusercontent.com"
                   or "launcher.gryphline.com"
                   or "launcher-web.gryphline.com"
                   or "game-config.gryphline.com"
                   or "d.gryphline.com"
                   or "launcher.hypergryph.com"
                   or "launcher-sign.hycdn.cn"
                   or "launcher.hg-cdn.com"
            || host.EndsWith(".googleplaygames.com", StringComparison.Ordinal)
            || host.EndsWith(".github.com", StringComparison.Ordinal)
            || host.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
    }


    private static bool IsBlockedNavigationPath(string pathAndQuery)
    {
        return pathAndQuery.Contains("game-download-link", StringComparison.Ordinal)
            || pathAndQuery.Contains("/game/latest", StringComparison.Ordinal)
            || pathAndQuery.Contains("/launcher/latest", StringComparison.Ordinal)
            || pathAndQuery.Contains("get_latest_launcher", StringComparison.Ordinal)
            || pathAndQuery.Contains("gryphlink_v", StringComparison.Ordinal)
            || pathAndQuery.Contains("gryphlinelauncher_v", StringComparison.Ordinal)
            || pathAndQuery.Contains("hypergryphlauncher_v", StringComparison.Ordinal)
            || pathAndQuery.Contains(".apk", StringComparison.Ordinal)
            || pathAndQuery.Contains(".xapk", StringComparison.Ordinal)
            || pathAndQuery.Contains(".exe", StringComparison.Ordinal)
            || pathAndQuery.Contains(".msi", StringComparison.Ordinal)
            || pathAndQuery.Contains(".msix", StringComparison.Ordinal)
            || pathAndQuery.Contains(".appx", StringComparison.Ordinal)
            || pathAndQuery.Contains(".dmg", StringComparison.Ordinal)
            || pathAndQuery.Contains(".pkg", StringComparison.Ordinal)
            || pathAndQuery.Contains(".zip", StringComparison.Ordinal)
            || pathAndQuery.Contains(".7z", StringComparison.Ordinal)
            || pathAndQuery.Contains(".rar", StringComparison.Ordinal)
            || pathAndQuery.Contains(".tar", StringComparison.Ordinal)
            || pathAndQuery.Contains(".gz", StringComparison.Ordinal)
            || pathAndQuery.Contains(".xz", StringComparison.Ordinal);
    }


    private static string FormatDate(long? timestamp)
    {
        if (timestamp is null or <= 0)
        {
            return "";
        }
        DateTimeOffset time = timestamp > 10_000_000_000
            ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp.Value)
            : DateTimeOffset.FromUnixTimeSeconds(timestamp.Value);
        return time.ToLocalTime().ToString("MM/dd", CultureInfo.CurrentCulture);
    }


    private static string StripHtmlTags(string value)
    {
        return Regex.Replace(value, "<.*?>", "").Trim();
    }

}


internal sealed record GameLauncherFeedContent(List<GameBanner> Banners, List<GamePostGroup> PostGroups);
