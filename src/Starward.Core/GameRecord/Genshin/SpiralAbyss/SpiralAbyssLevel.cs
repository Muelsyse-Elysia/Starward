// 文件说明：SpiralAbyssLevel 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.SpiralAbyss;

/// <summary>
/// 深境螺旋间
/// </summary>
public class SpiralAbyssLevel
{

    [JsonPropertyName("index")]
    public int Index { get; set; }


    [JsonPropertyName("star")]
    public int Star { get; set; }


    [JsonPropertyName("max_star")]
    public int MaxStar { get; set; }


    [JsonPropertyName("battles")]
    public List<SpiralAbyssBattle> Battles { get; set; }


    [JsonPropertyName("top_half_floor_monster")]
    public List<SpiralAbyssMonster> TopHalfFloorMonster { get; set; }


    [JsonPropertyName("bottom_half_floor_monster")]
    public List<SpiralAbyssMonster> BottomHalfFloorMonster { get; set; }


    [JsonIgnore]
    public DateTimeOffset FirstBattleTime => Battles.FirstOrDefault()?.Time ?? new();


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}
