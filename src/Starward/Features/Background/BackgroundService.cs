// 文件说明：BackgroundService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Features.HoYoPlay;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Core;
using Windows.Storage;

namespace Starward.Features.Background;

public class BackgroundService
{

    private const string DefaultFallbackBackgroundImage = "UI_CutScene_1130320101A.png";

    private const string ArknightsFallbackBackgroundImage = "bg_arknights.png";

    private const string EndfieldFallbackBackgroundImage = "bg_endfield.jpg";

    private readonly ILogger<BackgroundService> _logger;

    private readonly HoYoPlayService _hoYoPlayService;

    private readonly HypergryphClient _hypergryphClient;

    private readonly HttpClient _httpClient;



    public BackgroundService(ILogger<BackgroundService> logger, HoYoPlayService hoYoPlayService, HypergryphClient hypergryphClient, HttpClient httpClient)
    {
        _logger = logger;
        _hoYoPlayService = hoYoPlayService;
        _hypergryphClient = hypergryphClient;
        _httpClient = httpClient;
    }



    /// <summary>
    /// 获取背景图文件路径，保存在 CacheFolder\bg
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    [return: NotNullIfNotNull(nameof(name))]
    public static string? GetBgFilePath(string? name)
    {
        return Path.Join(AppConfig.CacheFolder, "bg", name);
    }


    /// <summary>
    /// 获取自定义背景图文件路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static bool TryGetCustomBgFilePath(GameId gameId, [NotNullWhen(true)] out string? path)
    {
        if (gameId is null)
        {
            path = null;
            return false;
        }
        return TryGetCustomBgFilePath(gameId.GameBiz, out path);
    }


    /// <summary>
    /// 获取自定义背景图文件路径
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static bool TryGetCustomBgFilePath(GameBiz gameBiz, [NotNullWhen(true)] out string? path)
    {
        path = null;
        if (AppConfig.GetEnableCustomBg(gameBiz))
        {
            path = GetBgFilePath(AppConfig.GetCustomBg(gameBiz));
            if (File.Exists(path))
            {
                return true;
            }
        }
        return false;
    }


    /// <summary>
    /// 文件是否是支持的视频格式，支持 mp4、mkv、flv、webm
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static bool FileIsSupportedVideo(string? name)
    {
        return Path.GetExtension(name) switch
        {
            ".mp4" or ".mkv" or ".webm" => true,
            _ => false,
        };
    }


    /// <summary>
    /// 获取已缓存的背景图文件路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetCachedBackgroundFile(GameId gameId)
    {
        if (gameId is null)
        {
            return null;
        }
        return GetCachedBackgroundFile(gameId.GameBiz);
    }


    /// <summary>
    /// 获取已缓存的背景图文件路径
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <returns></returns>
    public static string? GetCachedBackgroundFile(GameBiz gameBiz)
    {
        if (TryGetCustomBgFilePath(gameBiz, out string? path))
        {
            return path;
        }
        path = GetBgFilePath(AppConfig.GetBg(gameBiz));
        return File.Exists(path) ? path : null;
    }



    /// <summary>
    /// 背景图和版本海报链接
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<List<GameBackground>> GetGameBackgroundsAsync(GameId gameId, CancellationToken cancellationToken = default)
    {
        EnsureHoYoPlayGame(gameId);

        GameBackgroundInfo backgroundInfo = await _hoYoPlayService.GetGameBackgroundAsync(gameId, cancellationToken);
        List<GameBackground> backgrounds = backgroundInfo?.Backgrounds?.ToList() ?? [];
        GameInfo gameInfo = await _hoYoPlayService.GetGameInfoAsync(gameId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(gameInfo?.Display?.Background?.Url))
        {
            backgrounds.Add(GameBackground.FromPosterUrl(gameInfo.Display.Background.Url));
        }
        if (TryGetCustomBgFilePath(gameId, out string? path))
        {
            backgrounds.Add(GameBackground.FromCustomFile(path));
        }
        return backgrounds;
    }


    public async Task<List<GameBackground>> GetGameBackgroundsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        List<GameBackground> backgrounds = [];
        if (HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherVisualAssets))
        {
            try
            {
                HypergryphLauncherVisualAssets visualAssets = await _hypergryphClient.GetLauncherVisualAssetsAsync(gameBiz, CultureInfo.CurrentUICulture.Name, cancellationToken);
                if (CreateHypergryphMainBackground(visualAssets.MainBackgroundImage) is GameBackground mainBackground)
                {
                    backgrounds.Add(mainBackground);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Load Hypergryph launcher visual assets failed for {GameBiz}.", gameBiz);
            }
        }
        if (HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.OfficialVisualAssets))
        {
            try
            {
                if (gameBiz == GameBiz.arknights_global)
                {
                    YostarOfficialVersion version = await _hypergryphClient.GetArknightsGlobalOfficialVersionAsync(cancellationToken);
                    backgrounds.AddRange(CreateYostarOfficialVersionBackgrounds(version));
                }
                else if (gameBiz.Value is GameBiz.endfield_cn or GameBiz.endfield_global)
                {
                    GryphlineOfficialVideos videos = await _hypergryphClient.GetEndfieldOfficialVideosAsync(gameBiz, CultureInfo.CurrentUICulture.Name, cancellationToken);
                    backgrounds.AddRange(CreateGryphlineOfficialVideoBackgrounds(videos));
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Load Hypergryph official visual assets failed for {GameBiz}.", gameBiz);
            }
        }
        if (TryGetCustomBgFilePath(gameBiz, out string? path))
        {
            backgrounds.Add(GameBackground.FromCustomFile(path));
        }
        return backgrounds;
    }



    public async Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameId gameId, CancellationToken cancellationToken = default)
    {
        EnsureHoYoPlayGame(gameId);

        return await GetSuggestedGameBackgroundAsync(gameId.GameBiz, () => GetGameBackgroundsAsync(gameId, cancellationToken), cancellationToken);
    }


    public async Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        return await GetSuggestedGameBackgroundAsync(gameBiz, () => GetGameBackgroundsAsync(gameBiz, cancellationToken), cancellationToken);
    }


    private static async Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameBiz gameBiz, Func<Task<List<GameBackground>>> backgroundFactory, CancellationToken cancellationToken)
    {
        if (TryGetCustomBgFilePath(gameBiz, out string? file))
        {
            return GameBackground.FromCustomFile(file);
        }
        List<GameBackground> backgrounds = await backgroundFactory();
        cancellationToken.ThrowIfCancellationRequested();
        GameBackground? bg = null;
        string? lastBg = AppConfig.GetBg(gameBiz);
        string? lastBgIds = AppConfig.GetGameBackgroundIds(gameBiz);
        string firstBgId = backgrounds.FirstOrDefault()?.Id ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(lastBg) && (lastBgIds?.StartsWith(firstBgId) ?? false))
        {
            // 没有新背景
            if (backgrounds.FirstOrDefault(x => UrlFileName.GetFromUrlPath(x.Background.Url) == lastBg) is GameBackground bg1)
            {
                bg1.StopVideo = true;
                bg = bg1;
            }
            else if (backgrounds.Where(x => x.Video != null).FirstOrDefault(x => UrlFileName.GetFromUrlPath(x.Video.Url) == lastBg) is GameBackground bg2)
            {
                bg = bg2;
            }
        }
        bg ??= backgrounds.FirstOrDefault();
        return bg;
    }



    public async Task<string> GetBackgroundFileAsync(string url, CancellationToken cancellationToken = default)
    {
        string name = UrlFileName.GetFromUrlPath(url);
        string file = GetBgFilePath(name);
        if (!File.Exists(file))
        {
            var bytes = await _httpClient.GetByteArrayAsync(url, cancellationToken);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            await File.WriteAllBytesAsync(file, bytes, cancellationToken);
        }
        return file;
    }


    public async Task<string> GetBackgroundFileAsync(GameBackground gameBackground, CancellationToken cancellationToken = default)
    {
        string url = gameBackground.Background.Url;
        string file = await GetBackgroundFileAsync(url, cancellationToken);
        if (IsHypergryphMainBackground(gameBackground))
        {
            string md5 = gameBackground.Id["hypergryph-main-bg:".Length..];
            await EnsureFileMd5Async(file, md5, cancellationToken);
        }
        return file;
    }


    public static bool IsHypergryphMainBackground(GameBackground? gameBackground)
    {
        return gameBackground?.Id?.StartsWith("hypergryph-main-bg:", StringComparison.OrdinalIgnoreCase) is true;
    }


    private static GameBackground? CreateHypergryphMainBackground(HypergryphLauncherMainBackgroundImage? image)
    {
        if (image is null || string.IsNullOrWhiteSpace(image.Url) || string.IsNullOrWhiteSpace(image.Md5))
        {
            return null;
        }
        if (!IsPublicHttpUrl(image.Url))
        {
            return null;
        }
        if (!IsMd5(image.Md5))
        {
            return null;
        }
        return new()
        {
            Id = $"hypergryph-main-bg:{image.Md5.ToLowerInvariant()}",
            Background = new() { Url = image.Url },
            Type = GameBackground.BACKGROUND_TYPE_POSTER,
        };
    }


    private static List<GameBackground> CreateYostarOfficialVersionBackgrounds(YostarOfficialVersion version)
    {
        List<GameBackground> backgrounds = [];
        string versionName = GetYostarOfficialVersionIdSegment(version.VersionName);
        if (IsPublicHttpUrl(version.Video) && IsPublicHttpUrl(version.VideoImage))
        {
            string videoName = UrlFileName.GetFromUrlPath(version.Video);
            backgrounds.Add(new()
            {
                Id = $"yostar-official-version-video:{versionName}:{videoName}",
                Background = new() { Url = version.VideoImage! },
                Video = new() { Url = version.Video! },
                Type = GameBackground.BACKGROUND_TYPE_VIDEO,
            });
        }
        if (IsPublicHttpUrl(version.Image))
        {
            string imageName = UrlFileName.GetFromUrlPath(version.Image);
            backgrounds.Add(new()
            {
                Id = $"yostar-official-version-poster:{versionName}:{imageName}",
                Background = new() { Url = version.Image! },
                Type = GameBackground.BACKGROUND_TYPE_POSTER,
            });
        }
        return backgrounds;
    }


    private static List<GameBackground> CreateGryphlineOfficialVideoBackgrounds(GryphlineOfficialVideos videos)
    {
        List<GameBackground> backgrounds = [];
        foreach (GryphlineOfficialVideoItem item in videos.Items)
        {
            if (item.Status is not null and not 1)
            {
                continue;
            }
            string? cid = GetOfficialAssetIdSegment(item.Cid);
            string? coverUrl = item.Content?.Cover?.Url;
            string? previewUrl = item.Content?.Preview?.Url;
            if (cid is null || !IsPublicHttpUrl(coverUrl) || !IsPublicHttpUrl(previewUrl))
            {
                continue;
            }
            string videoName = UrlFileName.GetFromUrlPath(previewUrl);
            backgrounds.Add(new()
            {
                Id = $"gryphline-official-video:{videos.Language}:{cid}:{videoName}",
                Background = new() { Url = coverUrl! },
                Video = new() { Url = previewUrl! },
                Type = GameBackground.BACKGROUND_TYPE_VIDEO,
            });
        }
        return backgrounds;
    }


    private static string GetYostarOfficialVersionIdSegment(string? versionName)
    {
        return GetOfficialAssetIdSegment(versionName) ?? "current";
    }


    private static string? GetOfficialAssetIdSegment(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        string segment = string.Join("_", value.Trim().Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Replace(',', '_');
        return string.IsNullOrWhiteSpace(segment) ? null : segment;
    }


    private static bool IsPublicHttpUrl([NotNullWhen(true)] string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is ("http" or "https");
    }


    private static bool IsMd5(string value)
    {
        return value.Length == 32 && value.All(Uri.IsHexDigit);
    }


    private static void EnsureHoYoPlayGame(GameId gameId)
    {
        ArgumentNullException.ThrowIfNull(gameId);

        if (GameId.FromGameBiz(gameId.GameBiz) is null)
        {
            throw new NotSupportedException($"{gameId.GameBiz} is not a HoYoPlay game.");
        }
        if (!GameId.IsSupportedHoYoPlayGameId(gameId))
        {
            throw new InvalidOperationException($"HoYoPlay game id for {gameId.GameBiz} does not match the verified game id.");
        }
    }


    private static async Task EnsureFileMd5Async(string file, string expectedMd5, CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(file);
        byte[] hash = await MD5.HashDataAsync(stream, cancellationToken);
        string actualMd5 = Convert.ToHexString(hash).ToLowerInvariant();
        if (!string.Equals(actualMd5, expectedMd5, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(file);
            throw new InvalidDataException("Hypergryph launcher visual asset checksum mismatch.");
        }
    }




    /// <summary>
    /// 获取默认的背景图文件路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetFallbackBackgroundImage(GameId gameId)
    {
        return GetFallbackBackgroundImage(gameId.GameBiz);
    }


    /// <summary>
    /// 获取默认的背景图文件路径
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <returns></returns>
    public static string? GetFallbackBackgroundImage(GameBiz gameBiz)
    {
        string? bg = GetBgFilePath(AppConfig.GetBg(gameBiz));
        if (!File.Exists(bg))
        {
            bg = GetBundledFallbackBackgroundImage(gameBiz);
        }
        return bg;
    }


    public static Uri GetFallbackBackgroundImageUri(GameBiz gameBiz)
    {
        return new Uri($"ms-appx:///Assets/Image/{GetFallbackBackgroundImageFileName(gameBiz)}");
    }


    private static string? GetBundledFallbackBackgroundImage(GameBiz gameBiz)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Image", GetFallbackBackgroundImageFileName(gameBiz));
        return File.Exists(path) ? path : null;
    }


    private static string GetFallbackBackgroundImageFileName(GameBiz gameBiz)
    {
        return gameBiz.Game switch
        {
            GameBiz.arknights => ArknightsFallbackBackgroundImage,
            GameBiz.endfield => EndfieldFallbackBackgroundImage,
            _ => DefaultFallbackBackgroundImage,
        };
    }



    /// <summary>
    /// 更改自定义背景图文件，保存在 UserData\bg，返回文件名
    /// </summary>
    /// <param name="xamlRoot"></param>
    /// <returns></returns>
    public async Task<string?> ChangeCustomBackgroundFileAsync(XamlRoot xamlRoot)
    {
        string? file = await PickBackgroundFileAsync(xamlRoot);
        if (file is null)
        {
            return null;
        }
        await CheckBackgroundFileAvailableAsync(file);
        string bg = Path.Join(AppConfig.CacheFolder, "bg");
        Directory.CreateDirectory(bg);
        string name = Path.GetFileName(file);
        string path = Path.Combine(bg, name);
        if (path != file)
        {
            File.Copy(file, path, true);
        }
        return name;
    }



    /// <summary>
    /// 更改自定义背景图文件，保存在 UserData\bg，返回文件名
    /// </summary>
    /// <param name="file"></param>
    /// <returns></returns>
    public static async Task<string?> ChangeCustomBackgroundFileAsync(StorageFile file)
    {
        string bg = Path.Join(AppConfig.CacheFolder, "bg");
        if (Path.GetDirectoryName(file.Path) != bg)
        {
            if (FileIsSupportedVideo(file.Name))
            {
                using var source = MediaSource.CreateFromStorageFile(file);
                await source.OpenAsync();
            }
            else
            {
                using var fs = await file.OpenReadAsync();
                var decoder = await BitmapDecoder.CreateAsync(fs);
            }
            {
                Directory.CreateDirectory(bg);
                string path = Path.Combine(bg, file.Name);
                using var dest = File.OpenWrite(path);
                using var stream = await file.OpenReadAsync();
                await stream.AsStream().CopyToAsync(dest);
            }
        }
        return file.Name;
    }


    /// <summary>
    /// 选择背景图文件
    /// </summary>
    /// <param name="xamlRoot"></param>
    /// <returns></returns>
    private async Task<string?> PickBackgroundFileAsync(XamlRoot xamlRoot)
    {
        var filter = new (string, string)[]
            {
                ("Image", ".bmp"),
                ("Image", ".jpg"),
                ("Image", ".png"),
                ("Image", ".webp"),
                ("Image", ".avif"),
                ("Image", ".jxl"),
                ("Video", ".mp4"),
                ("Video", ".mkv"),
                ("Video", ".webm"),
            };
        return await FileDialogHelper.PickSingleFileAsync(xamlRoot, filter);
    }



    /// <summary>
    /// 检查背景图文件是否可用
    /// </summary>
    /// <param name="file"></param>
    /// <returns></returns>
    private static async Task CheckBackgroundFileAvailableAsync(string file)
    {
        if (FileIsSupportedVideo(file))
        {
            // 0xC00D36C4
            using var source = MediaSource.CreateFromUri(new Uri(file));
            await source.OpenAsync();
        }
        else
        {
            // 0x88982F8B
            using var fs = File.OpenRead(file);
            var decoder = await BitmapDecoder.CreateAsync(fs.AsRandomAccessStream());
        }
    }


}
