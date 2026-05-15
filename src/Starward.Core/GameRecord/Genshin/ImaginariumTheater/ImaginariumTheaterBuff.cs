// 文件说明：ImaginariumTheaterBuff 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.ImaginariumTheater;

public class ImaginariumTheaterBuff
{

    [JsonPropertyName("icon")]
    public string Icon { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonPropertyName("desc")]
    public string Desc { get; set; }

    /// <summary>
    /// 已强化
    /// </summary>
    [JsonPropertyName("is_enhanced")]
    public bool IsEnhanced { get; set; }


    [JsonPropertyName("id")]
    public int Id { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

