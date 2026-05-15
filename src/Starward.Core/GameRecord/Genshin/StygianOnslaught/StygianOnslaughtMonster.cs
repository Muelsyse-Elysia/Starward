// 文件说明：StygianOnslaughtMonster 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.StygianOnslaught;

public class StygianOnslaughtMonster
{

    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonPropertyName("level")]
    public int Level { get; set; }


    [JsonPropertyName("icon")]
    public string Icon { get; set; }


    [JsonPropertyName("desc")]
    public List<string> Desc { get; set; }


    [JsonPropertyName("tags")]
    public List<StygianOnslaughtBestAvatar> Tags { get; set; }


    [JsonPropertyName("monster_id")]
    public int MonsterId { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }


    [JsonIgnore]
    public List<string> TrimmedDesc => Desc.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();

}
