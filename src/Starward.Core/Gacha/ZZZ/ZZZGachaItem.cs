// 文件说明：ZZZGachaItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Gacha.ZZZ;

public class ZZZGachaItem : GachaLogItem
{

    public override IGachaType GetGachaType() => new ZZZGachaType(GachaType);

    public override ZZZGachaItem Clone() => (ZZZGachaItem)MemberwiseClone();

}
