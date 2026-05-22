// 文件说明：GameLauncherService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.Hypergryph;
using Starward.Core.HoYoPlay;
using Starward.Features.GameSetting;
using Starward.Features.HoYoPlay;
using Starward.Features.PlayTime;
using Starward.Helpers;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

internal partial class GameLauncherService
{


    private readonly ILogger<GameLauncherService> _logger;


    private readonly HoYoPlayService _hoYoPlayService;

    private readonly HypergryphClient _hypergryphClient;

    private readonly PlayTimeService _playTimeService;

    private readonly GameAuthLoginService _gameAuthLoginService;


    public GameLauncherService(ILogger<GameLauncherService> logger, HoYoPlayService hoYoPlayService, HypergryphClient hypergryphClient, PlayTimeService playTimeService, GameAuthLoginService gameAuthLoginService)
    {
        _logger = logger;
        _hoYoPlayService = hoYoPlayService;
        _hypergryphClient = hypergryphClient;
        _playTimeService = playTimeService;
        _gameAuthLoginService = gameAuthLoginService;
    }



    public static bool IsHoYoPlayGame(GameBiz gameBiz)
    {
        return GameId.FromGameBiz(gameBiz) is not null;
    }



    public static bool IsArknights(GameBiz gameBiz)
    {
        return gameBiz.Game is GameBiz.arknights;
    }


    public static bool IsHypergryphGame(GameBiz gameBiz)
    {
        return HypergryphGameRegistry.IsKnown(gameBiz);
    }


    public static bool CanCheckGamePackage(GameBiz gameBiz)
    {
        return IsHoYoPlayGame(gameBiz) || HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageMetadata);
    }


    public static bool CanInstallGamePackage(GameBiz gameBiz)
    {
        return IsHoYoPlayGame(gameBiz) || HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageInstall);
    }



    public static bool CanRepairGame(GameBiz gameBiz)
    {
        return IsHoYoPlayGame(gameBiz) || HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.Repair);
    }



    public static bool CanPreDownloadGame(GameBiz gameBiz)
    {
        return IsHoYoPlayGame(gameBiz) || HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.Predownload);
    }



    public static bool CanDirectLaunchGame(GameBiz gameBiz)
    {
        return IsHoYoPlayGame(gameBiz) || (IsHypergryphGame(gameBiz) && AppConfig.GetEnableCustomLaunch(gameBiz));
    }



    public static string? GetUnsupportedGameFeatureMessage(GameBiz gameBiz)
    {
        return IsHypergryphGame(gameBiz) ? Lang.GameLauncher_HypergryphUnsupportedFeatures : null;
    }





    /// <summary>
    /// 游戏安装目录，为空时未找到
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetGameInstallPath(GameId gameId)
    {
        return GetGameInstallPath(gameId.GameBiz);
    }


    /// <summary>
    /// 游戏安装目录，为空时未找到
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetGameInstallPath(GameBiz gameBiz)
    {
        var path = AppConfig.GetGameInstallPath(gameBiz);
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }
        path = GetFullPathIfRelativePath(path);
        if (Directory.Exists(path))
        {
            return Path.GetFullPath(path);
        }
        else if (AppConfig.GetGameInstallPathRemovable(gameBiz))
        {
            return path;
        }
        else
        {
            ChangeGameInstallPath(gameBiz, null);
            return null;
        }
    }



    /// <summary>
    /// 游戏安装目录，为空时未找到
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="storageRemoved">可移动存储设备已移除</param>
    /// <returns></returns>
    public static string? GetGameInstallPath(GameId gameId, out bool storageRemoved)
    {
        return GetGameInstallPath(gameId.GameBiz, out storageRemoved);
    }


    /// <summary>
    /// 游戏安装目录，为空时未找到
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <param name="storageRemoved">可移动存储设备已移除</param>
    /// <returns></returns>
    public static string? GetGameInstallPath(GameBiz gameBiz, out bool storageRemoved)
    {
        storageRemoved = false;
        var path = AppConfig.GetGameInstallPath(gameBiz);
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }
        path = GetFullPathIfRelativePath(path);
        if (Directory.Exists(path))
        {
            return path;
        }
        else if (AppConfig.GetGameInstallPathRemovable(gameBiz))
        {
            storageRemoved = true;
            return path;
        }
        else
        {
            ChangeGameInstallPath(gameBiz, null);
            return null;
        }
    }



    /// <summary>
    /// 本地游戏版本
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public async Task<Version?> GetLocalGameVersionAsync(GameId gameId, string? installPath = null)
    {
        return await GetLocalGameVersionAsync(gameId.GameBiz, installPath);
    }



    /// <summary>
    /// 本地游戏版本
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public async Task<Version?> GetLocalGameVersionAsync(GameBiz gameBiz, string? installPath = null)
    {
        installPath ??= GetGameInstallPath(gameBiz);
        if (string.IsNullOrWhiteSpace(installPath))
        {
            return null;
        }
        var config = Path.Join(installPath, "config.ini");
        if (File.Exists(config))
        {
            var str = await File.ReadAllTextAsync(config);
            var matches = GameVersionRegex().Matches(str);
            Version? version = null;
            if (matches.Count > 0)
            {
                _ = Version.TryParse(matches[^1].Groups[1].Value, out version);
            }
            return version;
        }
        else
        {
            _logger.LogWarning("config.ini not found: {path}", config);
            return null;
        }
    }


    [GeneratedRegex(@"game_version=(.+)")]
    private static partial Regex GameVersionRegex();



    /// <summary>
    /// 最新游戏版本
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <returns></returns>
    public async Task<(Version? Latest, Version? Predownload)> GetLatestGameVersionAsync(GameId gameId)
    {
        GameConfig? config = await _hoYoPlayService.GetGameConfigAsync(gameId);
        if (config is null)
        {
            throw new ArgumentOutOfRangeException($"Game config is null ({gameId.Id}, {gameId.GameBiz}).");
        }
        if (config.DefaultDownloadMode is DownloadMode.DOWNLOAD_MODE_CHUNK or DownloadMode.DOWNLOAD_MODE_LDIFF)
        {
            GameBranch? gameBranch = await _hoYoPlayService.GetGameBranchAsync(gameId);
            if (gameBranch is null)
            {
                throw new ArgumentOutOfRangeException($"Game branch is null ({gameId.Id}, {gameId.GameBiz}).");
            }
            _ = Version.TryParse(gameBranch.Main.Tag, out Version? latestVersion);
            _ = Version.TryParse(gameBranch.PreDownload?.Tag, out Version? predownloadVersion);
            return (latestVersion, predownloadVersion);
        }
        else
        {
            GamePackage package = await _hoYoPlayService.GetGamePackageAsync(gameId);
            _ = Version.TryParse(package.Main.Major?.Version, out Version? latestVersion);
            _ = Version.TryParse(package.PreDownload.Major?.Version, out Version? predownloadVersion);
            return (latestVersion, predownloadVersion);
        }
    }


    /// <summary>
    /// 最新游戏版本
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <returns></returns>
    public async Task<(Version? Latest, Version? Predownload)> GetLatestGameVersionAsync(GameBiz gameBiz)
    {
        if (HypergryphGameRegistry.IsKnown(gameBiz))
        {
            if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageMetadata))
            {
                throw new NotSupportedException($"Hypergryph package metadata is not verified for {gameBiz}.");
            }
            HypergryphGameId hypergryphGameId = HypergryphGameId.FromGameBiz(gameBiz)
                ?? throw new NotSupportedException($"Hypergryph launcher identity is not verified for {gameBiz}.");
            HypergryphLatestGameInfo latest = await _hypergryphClient.GetLatestGameAsync(hypergryphGameId);
            _ = Version.TryParse(latest.Version, out Version? latestVersion);
            return (latestVersion, null);
        }
        if (GameId.FromGameBiz(gameBiz) is GameId gameId)
        {
            return await GetLatestGameVersionAsync(gameId);
        }
        throw new ArgumentOutOfRangeException(nameof(gameBiz), $"Unknown game ({gameBiz}).");
    }




    /// <summary>
    /// 游戏进程名，带 .exe 扩展名
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public async Task<string> GetGameExeNameAsync(GameId gameId)
    {
        string? name = GetGameExeName(gameId.GameBiz);
        if (string.IsNullOrWhiteSpace(name))
        {
            var config = await _hoYoPlayService.GetGameConfigAsync(gameId);
            name = config?.ExeFileName;
        }
        return name ?? throw new ArgumentOutOfRangeException($"Unknown game ({gameId.Id}, {gameId.GameBiz}).");
    }



    /// <summary>
    /// 游戏进程名，带 .exe 扩展名
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetGameExeName(GameBiz gameBiz)
    {
        if (HypergryphGameRegistry.FromGameBiz(gameBiz)?.LocalIdentity?.ExecutableName is string hypergryphExeName)
        {
            return hypergryphExeName;
        }
        string? name = gameBiz.Value switch
        {
            GameBiz.hk4e_cn or GameBiz.hk4e_bilibili => "YuanShen.exe",
            GameBiz.hk4e_global => "GenshinImpact.exe",
            _ => gameBiz.Game switch
            {
                GameBiz.hkrpg => "StarRail.exe",
                GameBiz.bh3 => "BH3.exe",
                GameBiz.nap => "ZenlessZoneZero.exe",
                _ => null,
            },
        };
        return name;
    }



    /// <summary>
    /// 游戏进程文件是否存在
    /// </summary>
    /// <param name="biz"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public async Task<bool> IsGameExeExistsAsync(GameId gameId, string? installPath = null)
    {
        installPath ??= GetGameInstallPath(gameId);
        if (!string.IsNullOrWhiteSpace(installPath))
        {
            var exe = Path.Join(installPath, await GetGameExeNameAsync(gameId));
            return File.Exists(exe);
        }
        return false;
    }


    /// <summary>
    /// 游戏进程文件是否存在
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public Task<bool> IsGameExeExistsAsync(GameBiz gameBiz, string? installPath = null)
    {
        installPath ??= GetGameInstallPath(gameBiz);
        string? name = GetGameExeName(gameBiz);
        if (!string.IsNullOrWhiteSpace(installPath) && !string.IsNullOrWhiteSpace(name))
        {
            var exe = Path.Join(installPath, name);
            return Task.FromResult(File.Exists(exe));
        }
        return Task.FromResult(false);
    }



    /// <summary>
    /// 获取游戏进程
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public async Task<Process?> GetGameProcessAsync(GameId gameId)
    {
        int currentSessionId = Process.GetCurrentProcess().SessionId;
        var name = (await GetGameExeNameAsync(gameId)).Replace(".exe", "");
        return Process.GetProcessesByName(name).Where(x => x.SessionId == currentSessionId && !IsProcessPending(x)).FirstOrDefault();
    }


    /// <summary>
    /// 获取游戏进程
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <returns></returns>
    public Task<Process?> GetGameProcessAsync(GameBiz gameBiz)
    {
        string? exeName = GetGameExeName(gameBiz);
        if (string.IsNullOrWhiteSpace(exeName))
        {
            return Task.FromResult<Process?>(null);
        }
        int currentSessionId = Process.GetCurrentProcess().SessionId;
        string name = exeName.Replace(".exe", "");
        Process? process = Process.GetProcessesByName(name).Where(x => x.SessionId == currentSessionId && !IsProcessPending(x)).FirstOrDefault();
        return Task.FromResult(process);
    }



    /// <summary>
    /// 检测进程挂起
    /// </summary>
    /// <param name="process"></param>
    /// <returns></returns>
    public static bool IsProcessPending(Process process)
    {
        try
        {
            if (process.HasExited)
            {
                return false;
            }
            foreach (ProcessThread thread in process.Threads)
            {
                if (thread.ThreadState is not ThreadState.Wait)
                {
                    return false;
                }
                else if (thread.WaitReason is not ThreadWaitReason.Suspended)
                {
                    return false;
                }
            }
            return true;
        }
        catch { }
        return true;
    }



    public async Task<Process?> StartGameAsync(GameBiz gameBiz)
    {
        const int ERROR_CANCELLED = 0x000004C7;
        try
        {
            if (await GetGameProcessAsync(gameBiz) is Process existingProcess)
            {
                throw new Exception($"Game is running: {existingProcess.ProcessName}.exe ({existingProcess.Id}).");
            }

            string? exe = null, arg = null, verb = null;
            string? installPath = GetGameInstallPath(gameBiz);
            string? exeName = GetGameExeName(gameBiz);
            bool thirdPartyTool = false;
            if (!string.IsNullOrWhiteSpace(installPath) && !string.IsNullOrWhiteSpace(exeName))
            {
                string gameExe = Path.Join(installPath, exeName);
                if (File.Exists(gameExe))
                {
                    exe = gameExe;
                }
            }
            if (string.IsNullOrWhiteSpace(exe))
            {
                if (AppConfig.GetEnableCustomLaunch(gameBiz))
                {
                    exe = GetThirdPartyToolPath(gameBiz);
                    if (!string.IsNullOrWhiteSpace(exe))
                    {
                        thirdPartyTool = true;
                        verb = Path.GetExtension(exe) is ".exe" or ".bat" ? "runas" : "";
                    }
                }
            }
            if (string.IsNullOrWhiteSpace(exe))
            {
                _logger.LogWarning("Game exe or third party tool not found for game: {GameBiz}", gameBiz);
                throw new FileNotFoundException("Game exe or third party tool not found", gameBiz);
            }
            arg = AppConfig.GetStartArgument(gameBiz)?.Trim();
            if (AppConfig.GetUsePopupWindow(gameBiz))
            {
                arg += " -popupwindow";
            }
            if (!thirdPartyTool && AppConfig.StartGameWithCMD)
            {
                arg = $"""/c start "" /d "{Path.GetDirectoryName(exe)}" "{exe}" {arg}""";
                exe = "cmd.exe";
                verb = null;
            }
            _logger.LogInformation("Start game ({biz})\r\npath: {exe}\r\narg: {arg}", gameBiz, exe, arg);
            Process? process = Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = arg,
                UseShellExecute = true,
                Verb = verb,
                WorkingDirectory = Path.GetDirectoryName(exe),
            });
            if (process is not null && GameId.FromGameBiz(gameBiz) is null)
            {
                GameId gameId = new() { Id = gameBiz.Value, GameBiz = gameBiz };
                if (thirdPartyTool || AppConfig.StartGameWithCMD)
                {
                    return await _playTimeService.StartProcessToLogAsync(gameId);
                }
                await _playTimeService.StartProcessToLogAsync(gameId, process.Id);
            }
            return process;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
        {
            _logger.LogInformation("Start game operation canceled.");
        }
        return null;
    }



    /// <summary>
    /// 启动游戏
    /// </summary>
    /// <returns></returns>
    public async Task<Process?> StartGameAsync(GameId gameId, string? installPath = null)
    {
        const int ERROR_CANCELLED = 0x000004C7;
        try
        {
            if (await GetGameProcessAsync(gameId) is Process existingProcess)
            {
                throw new Exception($"Game is running: {existingProcess.ProcessName}.exe ({existingProcess.Id}).");
            }
            string? exe = null, arg = null, verb = null;
            if (Directory.Exists(installPath))
            {
                var e = Path.Join(installPath, await GetGameExeNameAsync(gameId));
                if (File.Exists(e))
                {
                    exe = e;
                }
            }
            bool thirdPartyTool = false;
            if (string.IsNullOrWhiteSpace(exe) && AppConfig.GetEnableThirdPartyTool(gameId.GameBiz))
            {
                exe = GetThirdPartyToolPath(gameId.GameBiz);
                if (File.Exists(exe))
                {
                    thirdPartyTool = true;
                    verb = Path.GetExtension(exe) is ".exe" or ".bat" ? "runas" : "";
                }
                else
                {
                    exe = null;
                    SetThirdPartyToolPath(gameId, null);
                    _logger.LogWarning("Third party tool not found: {path}", exe);
                }
            }
            if (string.IsNullOrWhiteSpace(exe))
            {
                var folder = GetGameInstallPath(gameId);
                var name = await GetGameExeNameAsync(gameId);
                exe = Path.Join(folder, name);
                verb = "runas";
                if (!File.Exists(exe))
                {
                    _logger.LogWarning("Game exe not found: {path}", exe);
                    throw new FileNotFoundException("Game exe not found", name);
                }
            }
            arg = AppConfig.GetStartArgument(gameId.GameBiz)?.Trim();
            if (AppConfig.EnableLoginAuthTicket is true)
            {
                string? ticket = await _gameAuthLoginService.CreateAuthTicketByGameBiz(gameId);
                if (!string.IsNullOrWhiteSpace(ticket))
                {
                    arg += $" login_auth_ticket={ticket}";
                }
            }
            if (AppConfig.GetUsePopupWindow(gameId.GameBiz))
            {
                arg += " -popupwindow";
            }

            if (gameId.GameBiz.Game is GameBiz.hk4e)
            {
                GameSettingService.SetGenshinEnableHDR(gameId.GameBiz, AppConfig.EnableGenshinHDR);
            }
            if (!thirdPartyTool && AppConfig.StartGameWithCMD)
            {
                arg = $"""/c start "" /d "{Path.GetDirectoryName(exe)}" "{exe}" {arg}""";
                exe = "cmd.exe";
            }
            _logger.LogInformation("Start game ({biz})\r\npath: {exe}\r\narg: {arg}", gameId, exe, arg);
            var info = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = arg,
                UseShellExecute = true,
                Verb = verb,
                WorkingDirectory = Path.GetDirectoryName(exe),
            };
            Process? process = Process.Start(info);
            if (process != null)
            {
                if (thirdPartyTool || AppConfig.StartGameWithCMD)
                {
                    return await _playTimeService.StartProcessToLogAsync(gameId);
                }
                else
                {
                    await _playTimeService.StartProcessToLogAsync(gameId, process.Id);
                    return process;
                }
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
        {
            // Operation canceled
            _logger.LogInformation("Start game operation canceled.");
        }
        return null;
    }




    /// <summary>
    /// 修改游戏安装目录
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string? ChangeGameInstallPath(GameId gameId, string? path)
    {
        return ChangeGameInstallPath(gameId.GameBiz, path);
    }


    /// <summary>
    /// 修改游戏安装目录
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string? ChangeGameInstallPath(GameBiz gameBiz, string? path)
    {
        if (Directory.Exists(path))
        {
            path = Path.GetFullPath(path);
            string relativePath = GetRelativePathIfInRemovableStorage(path, out bool removable);
            AppConfig.SetGameInstallPath(gameBiz, relativePath);
            AppConfig.SetGameInstallPathRemovable(gameBiz, removable);
        }
        else
        {
            path = null;
            AppConfig.SetGameInstallPath(gameBiz, null);
            AppConfig.SetGameInstallPathRemovable(gameBiz, false);
        }
        return path;
    }



    /// <summary>
    /// 如果安装在可移动存储设备中，获取相对路径
    /// </summary>
    /// <param name="path"></param>
    /// <param name="removableStorage"></param>
    /// <returns></returns>
    public static string GetRelativePathIfInRemovableStorage(string path, out bool removableStorage)
    {
        removableStorage = DriveHelper.IsDeviceRemovableOrOnUSB(path);
        if (removableStorage && Path.GetPathRoot(AppConfig.StarwardExecutePath) == Path.GetPathRoot(path))
        {
            path = Path.GetRelativePath(Path.GetDirectoryName(AppConfig.ConfigPath)!, path);
        }
        return path;
    }



    /// <summary>
    /// 如果安装在可移动存储设备中，获取完整路径
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string GetFullPathIfRelativePath(string path)
    {
        if (Path.IsPathFullyQualified(path))
        {
            return Path.GetFullPath(path);
        }
        else
        {
            return Path.GetFullPath(path, Path.GetDirectoryName(AppConfig.ConfigPath)!);
        }
    }




    public static string? GetThirdPartyToolPath(GameBiz gameBiz)
    {
        string? path = IsHypergryphGame(gameBiz) ? AppConfig.GetCustomLaunchExecutablePath(gameBiz) : AppConfig.GetThirdPartyToolPath(gameBiz);
        if (!string.IsNullOrWhiteSpace(path))
        {
            path = GetFullPathIfRelativePath(path);
        }
        if (File.Exists(path))
        {
            return path;
        }
        else
        {
            if (IsHypergryphGame(gameBiz))
            {
                AppConfig.SetCustomLaunchExecutablePath(gameBiz, null);
            }
            else
            {
                AppConfig.SetThirdPartyToolPath(gameBiz, null);
            }
            return null;
        }
    }


    /// <summary>
    /// 获取第三方工具路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetThirdPartyToolPath(GameId gameId)
    {
        return GetThirdPartyToolPath(gameId.GameBiz);
    }


    public static string? SetThirdPartyToolPath(GameBiz gameBiz, string? path)
    {
        if (File.Exists(path))
        {
            path = Path.GetFullPath(path);
            string relativePath = GetRelativePathIfInRemovableStorage(path, out bool removable);
            if (IsHypergryphGame(gameBiz))
            {
                AppConfig.SetCustomLaunchExecutablePath(gameBiz, relativePath);
            }
            else
            {
                AppConfig.SetThirdPartyToolPath(gameBiz, relativePath);
            }
        }
        else
        {
            path = null;
            if (IsHypergryphGame(gameBiz))
            {
                AppConfig.SetCustomLaunchExecutablePath(gameBiz, null);
            }
            else
            {
                AppConfig.SetThirdPartyToolPath(gameBiz, null);
            }
        }
        return path;
    }


    /// <summary>
    /// 设置第三方工具路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string? SetThirdPartyToolPath(GameId gameId, string? path)
    {
        return SetThirdPartyToolPath(gameId.GameBiz, path);
    }




}
