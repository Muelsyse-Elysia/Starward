// 文件说明：CloudGameService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;
using Starward.Core.HoYoPlay;
using System.Diagnostics;
using System.Linq;

namespace Starward.Features.CloudGame;

public class CloudGameService
{


    public static Process? GetCloudGameProcess(GameId gameId)
    {
        if (!GameId.IsSupportedHoYoPlayGameId(gameId))
        {
            return null;
        }
        string? exeName = gameId.GameBiz.Value switch
        {
            GameBiz.hk4e_cn => "Genshin Impact Cloud Game",
            GameBiz.hk4e_global => "Genshin Impact Cloud",
            GameBiz.nap_cn => "Zenless Zone Zero Cloud",
            _ => null,
        };
        if (exeName is null)
        {
            return null;
        }
        int sessionId = Process.GetCurrentProcess().SessionId;
        return Process.GetProcessesByName(exeName).FirstOrDefault(x => x.SessionId == sessionId);
    }


}
