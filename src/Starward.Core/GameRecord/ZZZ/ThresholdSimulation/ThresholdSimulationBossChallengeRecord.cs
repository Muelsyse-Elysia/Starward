// 文件说明：ThresholdSimulationBossChallengeRecord 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ThresholdSimulation;

public class ThresholdSimulationBossChallengeRecord
{

    /// <summary>
    /// BOSS 信息
    /// </summary>
    [JsonPropertyName("boss_info")]
    public ThresholdSimulationBossInfo BossInfo { get; set; }

    /// <summary>
    /// 挑战信息
    /// </summary>
    [JsonPropertyName("main_challenge_record")]
    public ThresholdSimulationMainChallengeRecord MainChallengeRecord { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}
