// 文件说明：BackgroundChangedMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.HoYoPlay;

namespace Starward.Features.Background;

internal class BackgroundChangedMessage
{

    public GameBackground? GameBackground { get; set; }

    public BackgroundChangedMessage(GameBackground? gameBackground = null)
    {
        GameBackground = gameBackground;
    }

}
