// 文件说明：GenshinGachaItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Gacha.Genshin;

public class GenshinGachaItem : GachaLogItem
{


    public override IGachaType GetGachaType() => new GenshinGachaType(GachaType);


    public override GenshinGachaItem Clone() => (GenshinGachaItem)MemberwiseClone();


}
