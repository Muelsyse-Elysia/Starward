// 文件说明：PkgVersionItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.RPC.GameInstall;

internal class PkgVersionItem
{

    [JsonPropertyName("remoteName")]
    public string RemoteName { get; set; }

    [JsonPropertyName("md5")]
    public string MD5 { get; set; }

    [JsonPropertyName("fileSize")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long FileSize { get; set; }

}



internal class BlacklistItem
{

    [JsonPropertyName("fileName")]
    public string FileName { get; set; }

}