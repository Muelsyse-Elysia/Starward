// 文件说明：ShiyuDefenseV2FourthLayerChallengeInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

public class ShiyuDefenseV2FourthLayerChallengeInfo
{
    [JsonPropertyName("layer_id")]
    public int LayerId { get; set; }

    [JsonPropertyName("battle_time")]
    public int BattleTime { get; set; }

    [JsonPropertyName("avatar_list")]
    public List<ZZZAvatar> AvatarList { get; set; }

    [JsonPropertyName("buddy")]
    public ZZZBuddy Buddy { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
