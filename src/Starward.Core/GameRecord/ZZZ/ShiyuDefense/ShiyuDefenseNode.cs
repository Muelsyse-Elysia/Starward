// 文件说明：ShiyuDefenseNode 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;


public class ShiyuDefenseNode
{

    [JsonPropertyName("avatars")]
    public List<ZZZAvatar> Avatars { get; set; }

    [JsonPropertyName("buddy")]
    public ZZZBuddy Buddy { get; set; }

    /// <summary>
    /// 有利属性
    /// </summary>
    [JsonPropertyName("element_type_list")]
    public List<int> ElementTypeList { get; set; }

    /// <summary>
    /// 敌人
    /// </summary>
    [JsonPropertyName("monster_info")]
    public ShiyuDefenseMonsterInfo MonsterInfo { get; set; }

    /// <summary>
    /// 战斗时间，秒
    /// </summary>
    [JsonPropertyName("battle_time")]
    public int BattleTime { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}



