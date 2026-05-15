// 文件说明：GameInstallTaskStartedMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.RPC.GameInstall;

namespace Starward.Features.GameInstall;

class GameInstallTaskStartedMessage
{
    public GameInstallContext InstallTask { get; init; }

    public GameInstallTaskStartedMessage(GameInstallContext installTask)
    {
        InstallTask = installTask;
    }
}
