// 文件说明：ImaginariumTheaterLinks 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.ImaginariumTheater;

public class ImaginariumTheaterLinks
{
    [JsonPropertyName("lineup_link")]
    public string LineupLink { get; set; }

    [JsonPropertyName("lineup_link_pc")]
    public string LineupLinkPc { get; set; }

    [JsonPropertyName("strategy_link")]
    public string StrategyLink { get; set; }

    [JsonPropertyName("lineup_publish_link")]
    public string LineupPublishLink { get; set; }

    [JsonPropertyName("lineup_publish_link_pc")]
    public string LineupPublishLinkPc { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}

