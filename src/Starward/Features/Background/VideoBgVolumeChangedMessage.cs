// 文件说明：VideoBgVolumeChangedMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Features.Background;

internal class VideoBgVolumeChangedMessage
{

    public int Volume { get; set; }

    public VideoBgVolumeChangedMessage(int volume)
    {
        Volume = volume;
    }

}
