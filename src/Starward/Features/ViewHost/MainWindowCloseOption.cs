// 文件说明：MainWindowCloseOption 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Helpers.Enumeration;

namespace Starward.Features.ViewHost;

/// <summary>
/// 关闭主窗口的选项
/// </summary>
public enum MainWindowCloseOption
{

    /// <summary>
    /// 隐藏窗口
    /// </summary>
    [LocalizationKey(nameof(Lang.ExperienceSettingPage_MinimizeToSystemTray))]
    Hide = 1,

    /// <summary>
    /// 退出进程
    /// </summary>
    [LocalizationKey(nameof(Lang.ExperienceSettingPage_ExitCompletely))]
    Exit = 2,

}