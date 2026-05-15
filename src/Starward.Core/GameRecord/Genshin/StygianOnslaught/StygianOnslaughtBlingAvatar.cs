// 文件说明：StygianOnslaughtBlingAvatar 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.StygianOnslaught;

/// <summary>
/// 赋光之人
/// </summary>
public class StygianOnslaughtBlingAvatar
{

    [JsonPropertyName("avatar_id")]
    public int AvatarId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("element")]
    public string Element { get; set; }

    [JsonPropertyName("image")]
    public string Image { get; set; }

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; }

    /// <summary>
    /// 最终是否上榜
    /// </summary>
    [JsonPropertyName("is_plus")]
    public bool IsPlus { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}