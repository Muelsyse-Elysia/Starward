// 文件说明：GameRecordRole 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord;


public class GameRecordRole
{

    [JsonPropertyName("game_uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }


    [JsonPropertyName("game_biz")]
    public string GameBiz { get; set; }


    [JsonPropertyName("nickname")]
    public string Nickname { get; set; }


    [JsonPropertyName("level")]
    public int Level { get; set; }


    [JsonPropertyName("region")]
    public string Region { get; set; }


    [JsonPropertyName("region_name")]
    public string RegionName { get; set; }


    [JsonIgnore]
    public string? Cookie { get; set; }

    [JsonIgnore]
    public string HeadIcon { get; set; }

}


internal class GameRecordRoleWrapper
{
    [JsonPropertyName("list")]
    public List<GameRecordRole> List { get; set; }
}