// 文件说明：StarRailGachaInfoWrapper 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.StarRail;

internal class StarRailGachaInfoWrapper
{

    [JsonPropertyName("list")]
    public List<StarRailGachaInfo> List { get; set; }
}

