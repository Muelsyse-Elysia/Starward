// 文件说明：ShiyuDefenseV2FifthLayerChallengeInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

public class ShiyuDefenseV2FifthLayerChallengeInfo : ShiyuDefenseV2FourthLayerChallengeInfo
{
    [JsonPropertyName("rating")]
    public string Rating { get; set; }

    [JsonPropertyName("buffer")]
    public ShiyuDefenseBuff Buff { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("monster_pic")]
    public string MonsterPic { get; set; }

    [JsonPropertyName("max_score")]
    public int MaxScore { get; set; }
}