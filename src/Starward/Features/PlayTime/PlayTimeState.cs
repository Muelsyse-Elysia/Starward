// 文件说明：PlayTimeState 状态枚举或状态模型，用于描述该流程当前所处阶段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Features.PlayTime;

public enum PlayTimeState
{

    None = 0,

    Start = 1,

    Play = 2,

    Stop = 3,

    Error = 4,

}