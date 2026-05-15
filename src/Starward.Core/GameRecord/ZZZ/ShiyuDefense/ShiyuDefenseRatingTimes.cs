// 文件说明：ShiyuDefenseRatingTimes 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

/// <summary>
/// 式舆防卫战评分
/// </summary>
public class ShiyuDefenseRatingTimes
{

    /// <summary>
    /// 次数
    /// </summary>
    [JsonPropertyName("times")]
    public int Times { get; set; }

    /// <summary>
    /// 评分，SABC
    /// </summary>
    [JsonPropertyName("rating")]
    public string Rating { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }


}
