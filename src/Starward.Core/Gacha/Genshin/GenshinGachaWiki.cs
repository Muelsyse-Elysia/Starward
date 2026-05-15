// 文件说明：GenshinGachaWiki 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Genshin;

public class GenshinGachaWiki
{

    [JsonPropertyName("game")]
    public string Game { get; set; }

    [JsonIgnore]
    public string Language { get; set; }

    [JsonPropertyName("all_avatar")]
    public List<GenshinGachaInfo> AllAvatar { get; set; }

    [JsonPropertyName("all_weapon")]
    public List<GenshinGachaInfo> AllWeapon { get; set; }

}