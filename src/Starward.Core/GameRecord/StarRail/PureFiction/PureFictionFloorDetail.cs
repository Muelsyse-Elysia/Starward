// 文件说明：PureFictionFloorDetail 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.PureFiction;

public class PureFictionFloorDetail
{

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("round_num")]
    public int RoundNum { get; set; }

    [JsonPropertyName("star_num")]
    public int StarNum { get; set; }

    [JsonPropertyName("node_1")]
    public PureFictionNode Node1 { get; set; }

    [JsonPropertyName("node_2")]
    public PureFictionNode Node2 { get; set; }

    [JsonPropertyName("maze_id")]
    public int MazeId { get; set; }

    [JsonPropertyName("is_fast")]
    public bool IsFast { get; set; }

    [JsonIgnore]
    public int TotalScore => Node1.Score + Node2.Score;


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}



