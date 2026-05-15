// 文件说明：GachaBanner 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha;

namespace Starward.Features.Gacha;

public class GachaBanner
{


    public IGachaType GachaType { get; private set; }


    public int Value => GachaType.Value;


    public string ToLocalization() => GachaType.ToLocalization();



    public GachaBanner(IGachaType gachaType)
    {
        GachaType = gachaType;
    }


}
