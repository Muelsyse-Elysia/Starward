// 文件说明：TravelersDiaryDayData 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.TravelersDiary;

/// <summary>
/// 旅行札记每日统计
/// </summary>
public class TravelersDiaryDayData
{

    [JsonPropertyName("current_primogems")]
    public int CurrentPrimogems { get; set; }


    [JsonPropertyName("current_mora")]
    public int CurrentMora { get; set; }


    [JsonPropertyName("last_primogems")]
    public int LastPrimogems { get; set; }


    [JsonPropertyName("last_mora")]
    public int LastMora { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }


}
