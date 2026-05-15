// 文件说明：GameRecordRoleChangedMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.GameRecord;

namespace Starward.Features.GameRecord;

internal class GameRecordRoleChangedMessage
{

    public GameRecordRole? GameRole { get; set; }

    public GameRecordRoleChangedMessage(GameRecordRole? gameRole)
    {
        GameRole = gameRole;
    }

}
