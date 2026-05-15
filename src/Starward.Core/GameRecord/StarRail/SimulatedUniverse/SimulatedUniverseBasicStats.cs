// 文件说明：SimulatedUniverseBasicStats 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.SimulatedUniverse;

public class SimulatedUniverseBasicStats
{
    /// <summary>
    /// 祝福
    /// </summary>
    [JsonPropertyName("unlocked_buff_num")]
    public int UnlockedBuffNum { get; set; }

    /// <summary>
    /// 奇物
    /// </summary>
    [JsonPropertyName("unlocked_miracle_num")]
    public int UnlockedMiracleNum { get; set; }

    /// <summary>
    /// 技能树
    /// </summary>
    [JsonPropertyName("unlocked_skill_points")]
    public int UnlockedSkillPoints { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


