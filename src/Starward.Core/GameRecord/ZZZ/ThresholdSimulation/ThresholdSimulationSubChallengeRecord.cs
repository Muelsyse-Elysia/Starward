// 文件说明：ThresholdSimulationSubChallengeRecord 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ThresholdSimulation;

public class ThresholdSimulationSubChallengeRecord
{

    [JsonPropertyName("battle_id")]
    public int BattleId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    /// <summary>
    /// S A B C
    /// </summary>
    [JsonPropertyName("star")]
    public string Star { get; set; }

    [JsonPropertyName("avatar_list")]
    public List<ZZZAvatar> AvatarList { get; set; }

    [JsonPropertyName("buddy")]
    public ZZZBuddy Buddy { get; set; }

    [JsonPropertyName("buffer")]
    public ThresholdSimulationBuff Buff { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}