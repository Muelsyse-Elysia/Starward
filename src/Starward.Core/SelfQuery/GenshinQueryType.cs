// 文件说明：GenshinQueryType 类型定义，描述业务分类、枚举或可比较的类型值。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.SelfQuery;

public enum GenshinQueryType
{

    None,

    /// <summary>
    /// 创世结晶
    /// </summary>
    Crystal = 1,

    /// <summary>
    /// 原石
    /// </summary>
    Primogem = 2,

    /// <summary>
    /// 树脂
    /// </summary>
    Resin = 3,

    /// <summary>
    /// 圣遗物
    /// </summary>
    Artifact = 4,

    /// <summary>
    /// 武器
    /// </summary>
    Weapon = 5,

    /// <summary>
    /// 事象凝核
    /// </summary>
    BeyondCrystal = 6,

    /// <summary>
    /// 绮刻之楔
    /// </summary>
    BeyondGachaCoin = 7,

}
