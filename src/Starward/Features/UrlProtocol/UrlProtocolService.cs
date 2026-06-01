// 文件说明：UrlProtocolService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Features.GameLauncher;
using Starward.Features.PlayTime;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using Vanara.PInvoke;

namespace Starward.Features.UrlProtocol;

internal class UrlProtocolService
{



    public static void RegisterProtocol()
    {
        UnregisterProtocol();
        string exe;
        if (AppConfig.IsPortable)
        {
            exe = AppConfig.StarwardPortableLauncherExecutePath ?? Path.Join(Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd('\\', '/')), "Starward.exe");
        }
        else
        {
            exe = AppConfig.StarwardExecutePath;
        }
        string command = $"""
            "{exe}" "%1"
            """;
        Registry.SetValue(@"HKEY_CURRENT_USER\Software\Classes\Starward", "", "URL:Starward Protocol");
        Registry.SetValue(@"HKEY_CURRENT_USER\Software\Classes\Starward", "URL Protocol", "");
        Registry.SetValue(@"HKEY_CURRENT_USER\Software\Classes\Starward\DefaultIcon", "", "Starward.exe,1");
        Registry.SetValue(@"HKEY_CURRENT_USER\Software\Classes\Starward\Shell\Open\Command", "", command);
    }



    public static void UnregisterProtocol()
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Starward", false);
    }



    public static async Task<bool> HandleUrlProtocolAsync(string url)
    {
        var log = AppConfig.GetLogger<UrlProtocolService>();
        try
        {
            if (Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out Uri? uri))
            {
                if (uri.Host is "test")
                {
                    return false;
                }
                if (string.IsNullOrWhiteSpace(AppConfig.UserDataFolder))
                {
                    log.LogWarning("UserDataFolder is null");
                    return false;
                }
                if (uri.Host is "startgame")
                {
                    if (GameBiz.TryParse(uri.AbsolutePath.Trim('/'), out GameBiz biz))
                    {
                        var kvs = HttpUtility.ParseQueryString(uri.Query);
                        string? installPath = kvs["install_path"];
                        var gameLauncherService = AppConfig.GetService<GameLauncherService>();
                        if (GameId.FromGameBiz(biz) is GameId gameId)
                        {
                            await gameLauncherService.StartGameAsync(gameId, installPath);
                        }
                        else if (GameLauncherService.CanDirectLaunchGame(biz))
                        {
                            await gameLauncherService.StartGameAsync(biz);
                        }
                    }
                    else
                    {
                        throw new ArgumentException($"Cannot parse the game_biz \"{uri.AbsolutePath.Trim('/')}\".");
                    }
                    return true;
                }
                if (uri.Host is "playtime")
                {
                    if (GameBiz.TryParse(uri.AbsolutePath.Trim('/'), out GameBiz biz))
                    {
                        var kvs = HttpUtility.ParseQueryString(uri.Query);
                        GameId? gameId = GameId.FromGameBiz(biz);
                        var playTimeService = AppConfig.GetService<PlayTimeService>();
                        if (int.TryParse(kvs["pid"], out int pid))
                        {
                            if (gameId is not null)
                            {
                                await playTimeService.StartProcessToLogAsync(gameId, pid);
                            }
                            else if (CanTrackHypergryphPlayTime(biz))
                            {
                                playTimeService.StartProcessToLog(biz, pid);
                            }
                        }
                        else
                        {
                            if (gameId is not null)
                            {
                                await playTimeService.StartProcessToLogAsync(gameId);
                            }
                            else if (CanTrackHypergryphPlayTime(biz))
                            {
                                await playTimeService.StartProcessToLogAsync(biz);
                            }
                        }
                    }
                    else
                    {
                        throw new ArgumentException($"Cannot parse the game_biz \"{uri.AbsolutePath.Trim('/')}\".");
                    }
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Handle url protocol");
            User32.MessageBox(HWND.NULL, ex.Message, "Starward");
            return true;
        }
        return false;
    }


    private static bool CanTrackHypergryphPlayTime(GameBiz biz)
    {
        return GameLauncherService.IsHypergryphGame(biz)
            && GameLauncherService.GetGameExeName(biz) is not null;
    }


}
