// 文件说明：HypergryphGamePackage Hypergryph/明日方舟相关接口模型或客户端逻辑。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.HoYoPlay;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Hypergryph;

public class HypergryphLatestGameInfo
{

    [JsonPropertyName("action")]
    public int Action { get; set; }

    [JsonPropertyName("version")]
    public string Version { get; set; }

    [JsonPropertyName("pkg")]
    public HypergryphGamePackage Package { get; set; }

    [JsonPropertyName("patch")]
    public JsonElement? Patch { get; set; }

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


    public static GamePackage ToGamePackage(HypergryphLatestGameInfo latestGameInfo, GameId gameId)
    {
        ArgumentNullException.ThrowIfNull(latestGameInfo);
        ArgumentNullException.ThrowIfNull(latestGameInfo.Package);

        List<GamePackageFile> packs = latestGameInfo.Package.Packs.Select((x, i) => new GamePackageFile
        {
            Url = x.Url,
            MD5 = x.MD5,
            Size = x.PackageSize,
            DecompressedSize = i == 0 ? latestGameInfo.Package.TotalSize : 0,
        }).ToList();

        return new GamePackage
        {
            GameId = gameId,
            Main = new GamePackageVersion
            {
                Major = new GamePackageResource
                {
                    Version = latestGameInfo.Version,
                    GamePackages = packs,
                    AudioPackages = [],
                    ResListUrl = latestGameInfo.Package.FilePath ?? "",
                },
                Patches = [],
            },
            PreDownload = new GamePackageVersion
            {
                Major = null,
                Patches = [],
            },
        };
    }

}
