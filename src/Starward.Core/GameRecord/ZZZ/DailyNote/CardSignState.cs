// 文件说明：CardSignState 状态枚举或状态模型，用于描述该流程当前所处阶段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.GameRecord.ZZZ.DailyNote;

/// <summary>
/// 刮刮卡状态
/// </summary>
public abstract class CardSignState
{

    public const string CardSignNo = nameof(CardSignNo);

    public const string CardSignDone = nameof(CardSignDone);

}
