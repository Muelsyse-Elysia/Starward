// 文件说明：UIGFGenshinGachaItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha.Genshin;
using System.Text.Json.Serialization;

namespace Starward.Features.Gacha.UIGF;

public class UIGFGenshinGachaItem : GenshinGachaItem
{

    [JsonPropertyName("uigf_gacha_type")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int UIGFGachaType { get; set; }


    public override GenshinGachaItem Clone() => (UIGFGenshinGachaItem)MemberwiseClone();

}
