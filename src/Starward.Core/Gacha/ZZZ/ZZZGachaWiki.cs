// 文件说明：ZZZGachaWiki 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.ZZZ;

public class ZZZGachaWiki
{

    [JsonPropertyName("game")]
    public string Game { get; set; }

    [JsonPropertyName("lang")]
    public string Language { get; set; }

    [JsonPropertyName("list")]
    public List<ZZZGachaInfo> List { get; set; }

}
