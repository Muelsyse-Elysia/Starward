// 文件说明：StarRailGachaItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.StarRail;

public class StarRailGachaItem : GachaLogItem
{

    [JsonPropertyName("gacha_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int GachaId { get; set; }


    public override IGachaType GetGachaType() => new StarRailGachaType(GachaType);


    public override StarRailGachaItem Clone() => (StarRailGachaItem)MemberwiseClone();

}

