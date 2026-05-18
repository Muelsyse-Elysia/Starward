// 文件说明：ArknightsGachaItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Gacha.Arknights;

[Obsolete("Use ArknightsGachaRecord as the official Account Center source of truth.", true)]
public class ArknightsGachaItem : GachaLogItem
{

    public string PoolName { get; set; } = "";


    public long Position { get; set; }


    public long GachaTs { get; set; }


    public bool IsNew { get; set; }


    public override IGachaType GetGachaType() => new ArknightsGachaType(GachaType);

}
