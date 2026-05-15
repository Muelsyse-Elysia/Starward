// 文件说明：GameChannelSDK HoYoPlay 元数据模型或客户端逻辑，描述游戏、资源、包体或启动器内容。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.HoYoPlay;


/// <summary>
/// 渠道服 SDK
/// </summary>
public class GameChannelSDK
{

    [JsonPropertyName("game")]
    public GameId GameId { get; set; }


    /// <summary>
    /// SDK 版本
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; }


    [JsonPropertyName("channel_sdk_pkg")]
    public GameChannelSDKPackage ChannelSDKPackage { get; set; }


    [JsonPropertyName("pkg_version_file_name")]
    public string PkgVersionFileName { get; set; }


}


public class GameChannelSDKPackage
{

    /// <summary>
    /// 下载链接
    /// </summary>
    [JsonPropertyName("url")]
    public string Url { get; set; }


    [JsonPropertyName("md5")]
    public string MD5 { get; set; }


    [JsonPropertyName("size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Size { get; set; }


    [JsonPropertyName("decompressed_size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long DecompressedSize { get; set; }

}
