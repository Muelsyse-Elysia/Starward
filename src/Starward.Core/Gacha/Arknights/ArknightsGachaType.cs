// 文件说明：ArknightsGachaType 类型定义，描述业务分类、枚举或可比较的类型值。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.ComponentModel;

namespace Starward.Core.Gacha.Arknights;

public readonly record struct ArknightsGachaType(int Value, string? Name = null) : IGachaType
{

    /// <summary>
    /// 寻访记录
    /// </summary>
    [Description("寻访记录")]
    public const int Headhunting = 0;


    /// <summary>
    /// 限定寻访
    /// </summary>
    [Description("限定寻访")]
    public const int LimitedHeadhunting = -101;


    /// <summary>
    /// 标准寻访
    /// </summary>
    [Description("标准寻访")]
    public const int StandardHeadhunting = -102;


    /// <summary>
    /// 中坚寻访
    /// </summary>
    [Description("中坚寻访")]
    public const int KernelHeadhunting = -103;


    public string ToLocalization()
    {
        if (!string.IsNullOrWhiteSpace(Name))
        {
            return Name;
        }
        return Value switch
        {
            Headhunting => "寻访记录",
            LimitedHeadhunting => "限定寻访",
            StandardHeadhunting => "标准寻访",
            KernelHeadhunting => "中坚寻访",
            _ => $"寻访 {Value}",
        };
    }


    public override string ToString() => Value.ToString();

    public static implicit operator ArknightsGachaType(int value) => new(value);

    public static implicit operator int(ArknightsGachaType value) => value.Value;

}
