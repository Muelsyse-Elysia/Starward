// 文件说明：MainWindowDragRectAdaptToGameIconMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Features.GameSelector;

/// <summary>
/// 主窗口可拖动矩形适应游戏图标
/// </summary>
internal class MainWindowDragRectAdaptToGameIconMessage
{

    public bool IgnoreDpiChanged { get; set; }


    public MainWindowDragRectAdaptToGameIconMessage(bool ignoreDpiChanged = false)
    {
        IgnoreDpiChanged = ignoreDpiChanged;
    }

}