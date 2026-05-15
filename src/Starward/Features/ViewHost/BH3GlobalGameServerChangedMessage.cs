// 文件说明：BH3GlobalGameServerChangedMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Features.ViewHost;

public class BH3GlobalGameServerChangedMessage
{
    public string GameId { get; set; }

    public BH3GlobalGameServerChangedMessage(string gameId)
    {
        GameId = gameId;
    }
}