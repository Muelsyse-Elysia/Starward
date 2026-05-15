// 文件说明：StygianOnslaughtBestAvatar 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.StygianOnslaught;

public class StygianOnslaughtBestAvatar
{

    [JsonPropertyName("avatar_id")]
    public int AvatarId { get; set; }


    [JsonPropertyName("side_icon")]
    public string SideIcon { get; set; }


    [JsonPropertyName("dps")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int DPS { get; set; }

    /// <summary>
    /// 1：最强一击，2：最高总伤害
    /// </summary>
    [JsonPropertyName("type")]
    public int Type { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}