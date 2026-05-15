// 文件说明：StygianOnslaughtChallenge 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.StygianOnslaught;

public class StygianOnslaughtChallenge
{

    /// <summary>
    /// 怪物名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonPropertyName("second")]
    public int Second { get; set; }


    [JsonPropertyName("teams")]
    public List<StygianOnslaughtAvatar> Teams { get; set; }


    [JsonPropertyName("best_avatar")]
    public List<StygianOnslaughtBestAvatar> BestAvatar { get; set; }


    [JsonPropertyName("monster")]
    public StygianOnslaughtMonster Monster { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}
