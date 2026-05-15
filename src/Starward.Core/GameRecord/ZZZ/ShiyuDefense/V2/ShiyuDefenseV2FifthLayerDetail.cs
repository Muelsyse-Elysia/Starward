// 文件说明：ShiyuDefenseV2FifthLayerDetail 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

public class ShiyuDefenseV2FifthLayerDetail
{
    [JsonPropertyName("layer_challenge_info_list")]
    public List<ShiyuDefenseV2FifthLayerChallengeInfo> LayerChallenges { get; set; }
}