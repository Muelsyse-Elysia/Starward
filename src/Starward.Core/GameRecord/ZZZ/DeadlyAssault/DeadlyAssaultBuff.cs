// 文件说明：DeadlyAssaultBuff 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.DeadlyAssault;

/// <summary>
/// 危局强袭战Buff
/// </summary>
public class DeadlyAssaultBuff
{

    [JsonPropertyName("icon")]
    public string Icon { get; set; }

    /// <summary>
    /// 描述，格式化富文本
    /// </summary>
    [JsonPropertyName("desc")]
    public string Desc { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}



