// 文件说明：IGachaType 类型定义，描述业务分类、枚举或可比较的类型值。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Gacha;

public interface IGachaType
{

    public int Value { get; init; }


    public string ToLocalization();

}
