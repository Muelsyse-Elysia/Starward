// 文件说明：GachaLogItemEx 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。

using CommunityToolkit.Mvvm.ComponentModel;
using Starward.Core.Gacha;
using Starward.Core.Gacha.Arknights;
using Starward.Core.Gacha.Genshin;
using Starward.Core.Gacha.StarRail;
using Starward.Core.Gacha.ZZZ;

namespace Starward.Features.Gacha;

[INotifyPropertyChanged]
public partial class GachaLogItemEx : GachaLogItem
{

    /// <summary>
    /// 不要删除，导出 Excel 时有用
    /// </summary>
    public string IdText => Id.ToString();

    /// <summary>
    /// 相同保底卡池中的顺序
    /// </summary>
    public int Index { get; set; }

    public int Pity { get; set; }

    public string Icon { get; set; }

    public double Progress => (double)Pity / (GachaType switch
    {
        GenshinGachaType.WeaponEventWish or StarRailGachaType.LightConeEventWarp or StarRailGachaType.LightConeCollaborationWarp or ZZZGachaType.WEngineChannel or ZZZGachaType.WEngineReverberation or ZZZGachaType.BangbooChannel => 80,
        ArknightsGachaType.StandardHeadhunting or ArknightsGachaType.LimitedHeadhunting or ArknightsGachaType.KernelHeadhunting or ArknightsGachaType.SpecialHeadhunting => 99,
        _ => 90,
    }) * 100;


    public string? PoolName { get; set; }

    public string? GachaPoolId { get; set; }

    public bool IsGroupHeader { get; set; }

    public string? GroupHeaderText { get; set; }

    public string? GroupHeaderRightText { get; set; }

    public long Position { get; set; }

    public long GachaTs { get; set; }

    public bool IsNew { get; set; }


    public bool IsPointerIn { get; set => SetProperty(ref field, value); }

    public int ItemCount { get; set; }


    public bool HasUpItem { get; set; }

    public bool IsUp { get; set; }

    public double UpTextOpacity => IsUp ? 1 : 0;

}
