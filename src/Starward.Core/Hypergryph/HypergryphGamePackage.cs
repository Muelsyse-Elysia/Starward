// 文件说明：HypergryphGamePackage Hypergryph/明日方舟相关接口模型或客户端逻辑。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.HoYoPlay;
using System.Text.Json.Serialization;

namespace Starward.Core.Hypergryph;

public class HypergryphLatestGameInfo
{

    [JsonPropertyName("action")]
    public int Action { get; set; }

    [JsonPropertyName("version")]
    public string Version { get; set; }

    [JsonPropertyName("request_version")]
    public string? RequestVersion { get; set; }

    [JsonPropertyName("pkg")]
    public HypergryphGamePackage Package { get; set; }

    [JsonPropertyName("patch")]
    public HypergryphGamePatchPackage? Patch { get; set; }

    [JsonPropertyName("state")]
    public int State { get; set; }

    [JsonPropertyName("launcher_action")]
    public int LauncherAction { get; set; }

}


public class HypergryphGamePackage
{

    [JsonPropertyName("packs")]
    public List<HypergryphGamePackagePack> Packs { get; set; }

    [JsonPropertyName("total_size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long TotalSize { get; set; }

    [JsonPropertyName("file_path")]
    public string? FilePath { get; set; }

    [JsonPropertyName("game_files_md5")]
    public string? GameFilesMD5 { get; set; }

}


public class HypergryphGamePatchPackage
{

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("md5")]
    public string? MD5 { get; set; }

    [JsonPropertyName("package_size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long PackageSize { get; set; }

    [JsonPropertyName("total_size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long TotalSize { get; set; }

    [JsonPropertyName("patches")]
    public List<HypergryphGamePackagePack> Patches { get; set; }

}


public class HypergryphGamePackagePack
{

    [JsonPropertyName("url")]
    public string Url { get; set; }

    [JsonPropertyName("md5")]
    public string MD5 { get; set; }

    [JsonPropertyName("package_size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long PackageSize { get; set; }

}


public static class HypergryphGamePackageConverter
{

    public static GameId CreateArknightsGameId() => new()
    {
        Id = HypergryphClient.ArknightsGameId,
        GameBiz = GameBiz.arknights_cn,
    };


    public static GameId CreateGameId(HypergryphGameId gameId) => new()
    {
        Id = gameId.GameBiz.Value is GameBiz.arknights_cn ? HypergryphClient.ArknightsGameId : gameId.GameBiz.Value,
        GameBiz = gameId.GameBiz,
    };


    public static GamePackage ToGamePackage(HypergryphLatestGameInfo latestGameInfo, GameId gameId, string? localVersion = null)
    {
        ArgumentNullException.ThrowIfNull(latestGameInfo);
        ArgumentNullException.ThrowIfNull(latestGameInfo.Package);

        string? patchVersion = string.IsNullOrWhiteSpace(localVersion) ? latestGameInfo.RequestVersion : localVersion;
        List<GamePackageResource> patches = [];
        if (IsNewerVersion(latestGameInfo.Version, patchVersion) && latestGameInfo.Patch?.Patches is { Count: > 0 })
        {
            patches.Add(ToGamePackageResource(patchVersion!, latestGameInfo.Patch.Patches, latestGameInfo.Patch.TotalSize, latestGameInfo.Patch.Url ?? ""));
        }

        return new()
        {
            GameId = gameId,
            Main = new GamePackageVersion
            {
                Major = ToGamePackageResource(latestGameInfo.Version, latestGameInfo.Package.Packs, latestGameInfo.Package.TotalSize, latestGameInfo.Package.FilePath ?? ""),
                Patches = patches,
            },
            PreDownload = new GamePackageVersion
            {
                Major = null,
                Patches = [],
            },
        };
    }


    private static bool IsNewerVersion(string? latestVersion, string? localVersion)
    {
        return Version.TryParse(latestVersion, out Version? latest)
            && Version.TryParse(localVersion, out Version? local)
            && latest > local;
    }


    private static GamePackageResource ToGamePackageResource(string version, List<HypergryphGamePackagePack> packs, long totalSize, string resListUrl)
    {
        List<GamePackageFile> files = packs.Select((x, i) => new GamePackageFile
        {
            Url = x.Url,
            MD5 = x.MD5,
            Size = x.PackageSize,
            DecompressedSize = i == 0 ? totalSize : 0,
        }).ToList();

        return new()
        {
            Version = version,
            GamePackages = files,
            AudioPackages = [],
            ResListUrl = resListUrl,
        };
    }

}
