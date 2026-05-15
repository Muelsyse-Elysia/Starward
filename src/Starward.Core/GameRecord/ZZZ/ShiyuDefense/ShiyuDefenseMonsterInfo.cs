// 文件说明：ShiyuDefenseMonsterInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

/// <summary>
/// 式舆防卫战敌人
/// </summary>
public class ShiyuDefenseMonsterInfo
{

    /// <summary>
    /// 敌方等级
    /// </summary>
    [JsonPropertyName("level")]
    public int Level { get; set; }

    /// <summary>
    /// 怪物列表
    /// </summary>
    [JsonPropertyName("list")]
    public List<ShiyuDefenseMonster> List { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}



