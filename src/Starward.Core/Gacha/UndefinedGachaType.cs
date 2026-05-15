// 文件说明：UndefinedGachaType 类型定义，描述业务分类、枚举或可比较的类型值。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Gacha;

public readonly record struct UndefinedGachaType(int Value) : IGachaType
{

    public string ToLocalization() => Value.ToString();

    public override string ToString() => Value.ToString();


    public static implicit operator UndefinedGachaType(int value) => new(value);
    public static implicit operator int(UndefinedGachaType value) => value.Value;

}
