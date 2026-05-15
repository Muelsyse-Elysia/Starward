// 文件说明：StygianOnslaughtMonsterTag 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.StygianOnslaught;

public class StygianOnslaughtMonsterTag
{

    /// <summary>
    /// 1：优势，0：劣势
    /// </summary>
    [JsonPropertyName("type")]
    public int Type { get; set; }


    /// <summary>
    /// 存在类似 <c>{SPRITE_PRESET#11003}</c> 的标签，包含大括号
    /// </summary>
    [JsonPropertyName("desc")]
    public string Desc { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}
