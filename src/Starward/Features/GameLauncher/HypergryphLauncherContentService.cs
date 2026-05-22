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
        if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherFeed))
        {
            return null;
        }
        HypergryphGameId? hypergryphGameId = HypergryphGameId.FromGameBiz(gameBiz);
        if (hypergryphGameId is null)
        {
            return null;
        }
        string cacheKey = $"{nameof(HypergryphLauncherContent)}_{gameBiz}";
        if (!_memoryCache.TryGetValue(cacheKey, out GameLauncherFeedContent? feed))
        {
            try
            {
                HypergryphLauncherContent content = await _client.GetLauncherContentAsync(hypergryphGameId, cancellationToken);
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
                    Link = IsPublicUrl(x.JumpUrl) ? x.JumpUrl! : "",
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


    private static List<GamePost> ConvertAnnouncements(List<HypergryphLauncherAnnouncement>? announcements)
    {
        if (announcements is null || announcements.Count == 0)
        {
            return [];
        }
        return announcements
            .Where(x => !string.IsNullOrWhiteSpace(x.Content) && IsPublicUrl(x.JumpUrl))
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


    private static bool IsPublicUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";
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
