// 文件说明：ShiyuDefenseBuff 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

/// <summary>
/// 式舆防卫战buff
/// </summary>
public class ShiyuDefenseBuff
{

    /// <summary>
    /// 名称
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; set; }

    /// <summary>
    /// 详细描述，格式化富文本
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}



