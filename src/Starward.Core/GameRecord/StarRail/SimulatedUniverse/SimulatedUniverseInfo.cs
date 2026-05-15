// 文件说明：SimulatedUniverseInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.SimulatedUniverse;

public class SimulatedUniverseInfo
{
    [JsonPropertyName("role")]
    public SimulatedUniverseGameRole Role { get; set; }

    [JsonPropertyName("basic_info")]
    public SimulatedUniverseBasicStats BasicInfo { get; set; }

    [JsonPropertyName("current_record")]
    public SimulatedUniverseRecord CurrentRecord { get; set; }

    [JsonPropertyName("last_record")]
    public SimulatedUniverseRecord LastRecord { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


