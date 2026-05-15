// 文件说明：TravelersDiaryPrimogemsMonthGroupStats 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.TravelersDiary;

/// <summary>
/// 旅行记录原石获取的分组统计
/// </summary>
public class TravelersDiaryPrimogemsMonthGroupStats
{

    [JsonPropertyName("action_id")]
    public int ActionId { get; set; }


    [JsonPropertyName("action")]
    public string? ActionName { get; set; }


    [JsonPropertyName("num")]
    public int Number { get; set; }


    [JsonPropertyName("percent")]
    public int Percent { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}
