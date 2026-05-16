// 文件说明：ArknightsCharacterInfo 信息模型，映射明日方舟公开资源中的干员/候选角色元数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsCharacterInfo
{

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("rarity")]
    public int? Rarity { get; set; }


    [JsonPropertyName("profession")]
    public string Profession { get; set; } = "";


    [JsonPropertyName("isNotObtainable")]
    public bool IsNotObtainable { get; set; }

}
