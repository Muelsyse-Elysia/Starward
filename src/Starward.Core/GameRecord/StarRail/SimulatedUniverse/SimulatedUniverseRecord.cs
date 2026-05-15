// 文件说明：SimulatedUniverseRecord 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.SimulatedUniverse;

public class SimulatedUniverseRecord
{
    [JsonPropertyName("basic")]
    public SimulatedUniverseRecordBasic Basic { get; set; }

    [JsonPropertyName("records")]
    public List<SimulatedUniverseRecordItem> Records { get; set; }

    [JsonPropertyName("has_data")]
    public bool HasData { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


