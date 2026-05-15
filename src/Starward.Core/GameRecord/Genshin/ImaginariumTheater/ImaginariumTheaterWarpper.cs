// 文件说明：ImaginariumTheaterWarpper 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.ImaginariumTheater;

internal class ImaginariumTheaterWarpper
{

    [JsonPropertyName("data")]
    public List<ImaginariumTheaterInfo> Data { get; set; }


    [JsonPropertyName("is_unlock")]
    public bool IsUnlock { get; set; }


    [JsonPropertyName("links")]
    public ImaginariumTheaterLinks Links { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

