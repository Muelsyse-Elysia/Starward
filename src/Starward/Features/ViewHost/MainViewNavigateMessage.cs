// 文件说明：MainViewNavigateMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System;

namespace Starward.Features.ViewHost;

internal class MainViewNavigateMessage
{

    public Type Page { get; set; }

    public MainViewNavigateMessage(Type page)
    {
        Page = page;
    }

}
