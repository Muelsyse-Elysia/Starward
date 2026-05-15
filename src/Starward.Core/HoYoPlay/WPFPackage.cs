// 文件说明：WPFPackage HoYoPlay 元数据模型或客户端逻辑，描述游戏、资源、包体或启动器内容。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.HoYoPlay;

public class WPFPackageInfo
{

    [JsonPropertyName("game")]
    public GameId GameId { get; set; }

    [JsonPropertyName("wpf_package")]
    public WPFPackage WPFPackage { get; set; }

}


public class WPFPackage
{

    [JsonPropertyName("version")]
    public string Version { get; set; }

    [JsonPropertyName("url")]
    public string Url { get; set; }

    [JsonPropertyName("md5")]
    public string MD5 { get; set; }

    [JsonPropertyName("size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Size { get; set; }

}