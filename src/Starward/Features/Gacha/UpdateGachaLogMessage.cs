// 文件说明：UpdateGachaLogMessage 消息类型，用于 CommunityToolkit Messenger 或模块间事件通知。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;

namespace Starward.Features.Gacha;

internal class UpdateGachaLogMessage
{

    public GameBiz GameBiz { get; set; }


    public string Url { get; set; }



    public UpdateGachaLogMessage(GameBiz gameBiz, string url)
    {
        GameBiz = gameBiz;
        Url = url;
    }

}
