// 文件说明：GameInstallService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.Hypergryph;
using Starward.Core.HoYoPlay;
using Starward.Features.GameLauncher;
using Starward.Features.RPC;
using Starward.Helpers;
using Starward.RPC;
using Starward.RPC.GameInstall;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameInstall;

internal class GameInstallService
{

    private readonly ILogger<GameInstallService> _logger;

    private readonly RpcService _rpcService;

    private readonly GameInstaller.GameInstallerClient _gameInstallerClient;

    private readonly GameLauncherService _gameLauncherService;

    private readonly SemaphoreSlim _getProgressSemaphore = new(1);


    public GameInstallService(ILogger<GameInstallService> logger, RpcService rpcService, GameLauncherService gameLauncherService)
    {
        _logger = logger;
        _rpcService = rpcService;
        _gameLauncherService = gameLauncherService;
        _gameInstallerClient = RpcService.CreateRpcClient<GameInstaller.GameInstallerClient>();
    }




    private ConcurrentDictionary<GameId, GameInstallContext> _tasks = new();





    public GameInstallContext? GetGameInstallTask(GameId gameId)
    {
        GameId canonicalGameId = ValidatePackageTaskIdentity(gameId);
        return _tasks.GetValueOrDefault(canonicalGameId);
    }


    public GameInstallContext? GetGameInstallTask(GameBiz gameBiz)
    {
        if (TryGetInstallTaskGameId(gameBiz, out GameId taskGameId)
            && _tasks.TryGetValue(taskGameId, out GameInstallContext? task))
        {
            return task;
        }
        return _tasks.Values.FirstOrDefault(x => x.GameId.GameBiz == gameBiz && IsPackageTaskValid(x));
    }





    public async Task SyncGameInstallTasksFromRPCAsync()
    {
        try
        {
            if (RpcService.CheckRpcServerRunning())
            {
                GameInstallContextList list = await _gameInstallerClient.SyncGameInstallContextAsync(new EmptyMessage(), deadline: DateTime.UtcNow.AddSeconds(1));
                Dictionary<GameId, GameInstallContext> tasks = _tasks.Values.ToDictionary(x => x.GameId);
                _tasks.Clear();
                foreach (GameInstallContextDTO? item in list.List)
                {
                    if (!TryValidatePackageTask(item.GetGameId(), (GameInstallOperation)item.Operation, out GameId gameId, out string? errorMessage))
                    {
                        _logger.LogWarning("Skip RPC game install task with invalid identity or operation: {GameBiz} {GameId}, {ErrorMessage}", item.GameBiz, item.GameId, errorMessage);
                        continue;
                    }

                    if (tasks.Remove(gameId, out GameInstallContext? task))
                    {
                        task.Timestamp = item.Timestamp;
                        task.State = (GameInstallState)item.State;
                        task.ErrorMessage = item.ErrorMessage;
                        task.Progress_DownloadTotalBytes = item.ProgressDownloadTotalBytes;
                        task.Progress_DownloadFinishBytes = item.ProgressDownloadFinishBytes;
                        task.Progress_ReadTotalBytes = item.ProgressReadTotalBytes;
                        task.Progress_ReadFinishBytes = item.ProgressReadFinishBytes;
                        task.Progress_WriteTotalBytes = item.ProgressWriteTotalBytes;
                        task.Progress_WriteFinishBytes = item.ProgressWriteFinishBytes;
                        task.Progress_Percent = item.ProgressPercent;
                        task.NetworkDownloadSpeed = item.NetworkDownloadSpeed;
                        task.StorageReadSpeed = item.StorageReadSpeed;
                        task.StorageWriteSpeed = item.StorageWriteSpeed;
                        task.RemainTimeSeconds = item.RemainTimeSeconds;
                        task.DownloadMode = (GameInstallDownloadMode)item.DownloadMode;
                    }
                    else
                    {
                        task = new GameInstallContext
                        {
                            GameId = gameId,
                            InstallPath = item.InstallPath,
                            Operation = (GameInstallOperation)item.Operation,
                            AudioLanguage = (AudioLanguage)item.AudioLanguage,
                            HardLinkPath = item.HardLinkPath,
                            Timestamp = item.Timestamp,
                            State = (GameInstallState)item.State,
                            ErrorMessage = item.ErrorMessage,
                            Progress_DownloadTotalBytes = item.ProgressDownloadTotalBytes,
                            Progress_DownloadFinishBytes = item.ProgressDownloadFinishBytes,
                            Progress_ReadTotalBytes = item.ProgressReadTotalBytes,
                            Progress_ReadFinishBytes = item.ProgressReadFinishBytes,
                            Progress_WriteTotalBytes = item.ProgressWriteTotalBytes,
                            Progress_WriteFinishBytes = item.ProgressWriteFinishBytes,
                            Progress_Percent = item.ProgressPercent,
                            NetworkDownloadSpeed = item.NetworkDownloadSpeed,
                            StorageReadSpeed = item.StorageReadSpeed,
                            StorageWriteSpeed = item.StorageWriteSpeed,
                            RemainTimeSeconds = item.RemainTimeSeconds,
                            DownloadMode = (GameInstallDownloadMode)item.DownloadMode,
                        };
                    }
                    _tasks.TryAdd(gameId, task);
                }
                foreach (var item in tasks.Values)
                {
                    item.State = GameInstallState.Stop;
                }
                if (!_tasks.IsEmpty)
                {
                    StartUpdateTaskProgress();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sync game install tasks");
        }
    }





    public async void StartUpdateTaskProgress()
    {
        if (_getProgressSemaphore.CurrentCount == 0)
        {
            return;
        }
        try
        {
            await _getProgressSemaphore.WaitAsync().ConfigureAwait(false);
            if (RpcService.CheckRpcServerRunning())
            {
                using var call = _gameInstallerClient.GetTaskProgress(new EmptyMessage());
                await foreach (GameInstallContextDTO item in call.ResponseStream.ReadAllAsync().ConfigureAwait(false))
                {
                    AddOrUpdateTask(item);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetTaskProgress");
        }
        finally
        {
            _getProgressSemaphore.Release();
            if (!_tasks.IsEmpty)
            {
                if (RpcService.CheckRpcServerRunning())
                {
                    await Task.Delay(1000);
                    StartUpdateTaskProgress();
                }
                else
                {
                    _logger.LogWarning("RPC server is not running, set {count} running install tasks state to error.", _tasks.Count);
                    foreach (GameInstallContext item in _tasks.Values)
                    {
                        item.State = GameInstallState.Error;
                        item.ErrorMessage = Lang.RPCServiceExitedUnexpectedly;
                        item.NetworkDownloadSpeed = 0;
                        item.StorageReadSpeed = 0;
                        item.StorageWriteSpeed = 0;
                        item.RemainTimeSeconds = 0;
                    }
                }
            }
        }
    }




    private GameInstallContext AddOrUpdateTask(GameInstallContextDTO dto)
    {
        GameId gameId = dto.GetGameId();
        GameInstallOperation operation = (GameInstallOperation)dto.Operation;
        if (!TryValidatePackageTask(gameId, operation, out GameId canonicalGameId, out string? errorMessage))
        {
            _logger.LogWarning("Skip RPC game install task update with invalid identity or operation: {GameBiz} {GameId}, {ErrorMessage}", dto.GameBiz, dto.GameId, errorMessage);
            return new GameInstallContext
            {
                GameId = gameId,
                InstallPath = dto.InstallPath,
                Operation = operation,
                AudioLanguage = (AudioLanguage)dto.AudioLanguage,
                HardLinkPath = dto.HardLinkPath,
                State = GameInstallState.Error,
                ErrorMessage = errorMessage,
            };
        }
        gameId = canonicalGameId;

        if (_tasks.TryGetValue(gameId, out GameInstallContext? task))
        {
            dto.UpdateTask(task);
        }
        else
        {
            task = dto.UpdateTask();
            _tasks.TryAdd(gameId, task);
        }
        if (task.State is GameInstallState.Stop or GameInstallState.Finish)
        {
            _tasks.TryRemove(gameId, out _);
        }
        return task;
    }



    public async Task<GameInstallContext?> StartInstallAsync(GameId gameId, string installPath, AudioLanguage audioLanguage)
    {
        return await StartOrContinueTaskAsync(GameInstallOperation.Install, gameId, installPath, audioLanguage);
    }


    public async Task<GameInstallContext?> StartInstallAsync(GameBiz gameBiz, string installPath, AudioLanguage audioLanguage)
    {
        if (!GameLauncherService.CanInstallGamePackage(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} package install is not supported.");
        }
        return await StartOrContinueTaskAsync(GameInstallOperation.Install, GetInstallTaskGameId(gameBiz), installPath, audioLanguage);
    }



    public async Task<GameInstallContext?> StartPredownloadAsync(GameId gameId, string installPath, AudioLanguage audioLanguage)
    {
        return await StartOrContinueTaskAsync(GameInstallOperation.Predownload, gameId, installPath, audioLanguage);
    }



    public async Task<GameInstallContext?> StartUpdateAsync(GameId gameId, string installPath, AudioLanguage audioLanguage)
    {
        return await StartOrContinueTaskAsync(GameInstallOperation.Update, gameId, installPath, audioLanguage);
    }


    public async Task<GameInstallContext?> StartUpdateAsync(GameBiz gameBiz, string installPath, AudioLanguage audioLanguage)
    {
        if (!GameLauncherService.CanInstallGamePackage(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} package update is not supported.");
        }
        return await StartOrContinueTaskAsync(GameInstallOperation.Update, GetInstallTaskGameId(gameBiz), installPath, audioLanguage);
    }



    public async Task<GameInstallContext?> StartRepairAsync(GameId gameId, string installPath, AudioLanguage audioLanguage)
    {
        return await StartOrContinueTaskAsync(GameInstallOperation.Repair, gameId, installPath, audioLanguage);
    }



    private async Task<GameInstallContext?> StartOrContinueTaskAsync(GameInstallOperation operation, GameId gameId, string installPath, AudioLanguage audioLanguage)
    {
        gameId = ValidatePackageTask(gameId, operation);
        var request = new GameInstallRequest
        {
            GameBiz = gameId.GameBiz,
            GameId = gameId.Id,
            InstallPath = installPath,
            Operation = (int)operation,
            AudioLanguage = (int)audioLanguage,
            HardLinkPath = await GetHardLinkPathAsync(gameId, installPath),
        };
        if (await _rpcService.EnsureRpcServerRunningAsync())
        {
            _logger.LogInformation("""
                Start game install task: 
                Operation: {operation}
                GameId: {gameId} {gameBiz}
                InstallPath: {installPath}
                AudioLanguage: {audioLanguage}
                HardLinkPath: {hardLinkPath}
                """, operation, gameId.Id, gameId.GameBiz, installPath, audioLanguage, request.HardLinkPath);
            var dto = await _gameInstallerClient.StartOrContinueTaskAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
            StartUpdateTaskProgress();
            return AddOrUpdateTask(dto);
        }
        else
        {
            _logger.LogInformation("RPC server is not running, can't start game install task ({GameBiz}, {Operation}).", gameId.GameBiz, operation);
            return null;
        }
    }


    private static GameId GetInstallTaskGameId(GameBiz gameBiz)
    {
        if (TryGetInstallTaskGameId(gameBiz, out GameId taskGameId))
        {
            return taskGameId;
        }
        throw new ArgumentOutOfRangeException(nameof(gameBiz), $"Unknown game ({gameBiz}).");
    }


    private static bool TryGetInstallTaskGameId(GameBiz gameBiz, out GameId taskGameId)
    {
        return TryGetCanonicalGameId(gameBiz, out taskGameId);
    }


    private static bool TryGetCanonicalGameId(GameBiz gameBiz, out GameId taskGameId)
    {
        if (GameId.FromGameBiz(gameBiz) is GameId hoyoGameId)
        {
            taskGameId = hoyoGameId;
            return true;
        }
        if (HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageMetadata)
            && HypergryphGameId.FromGameBiz(gameBiz) is HypergryphGameId hypergryphGameId)
        {
            taskGameId = HypergryphGamePackageConverter.CreateGameId(hypergryphGameId);
            return true;
        }
        taskGameId = null!;
        return false;
    }


    private static GameId ValidatePackageTask(GameId gameId, GameInstallOperation operation)
    {
        GameId canonicalGameId = ValidatePackageTaskIdentity(gameId);
        ValidatePackageTaskOperation(canonicalGameId.GameBiz, operation);
        return canonicalGameId;
    }


    private static GameId ValidateUninstallTask(GameId gameId)
    {
        GameId canonicalGameId = ValidatePackageTaskIdentity(gameId);
        if (!GameLauncherService.CanInstallGamePackage(canonicalGameId.GameBiz))
        {
            throw new NotSupportedException($"{canonicalGameId.GameBiz} package uninstall is not supported.");
        }
        return canonicalGameId;
    }


    private static bool TryValidatePackageTask(GameId gameId, GameInstallOperation operation, out GameId canonicalGameId, out string? errorMessage)
    {
        try
        {
            canonicalGameId = ValidatePackageTask(gameId, operation);
            errorMessage = null;
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentNullException)
        {
            canonicalGameId = null!;
            errorMessage = ex.Message;
            return false;
        }
    }


    private static GameId ValidatePackageTaskIdentity(GameId gameId)
    {
        ArgumentNullException.ThrowIfNull(gameId);

        if (GameId.FromGameBiz(gameId.GameBiz) is not null)
        {
            if (GameId.IsSupportedHoYoPlayGameId(gameId))
            {
                return gameId;
            }
            throw new InvalidOperationException($"Package task identity for {gameId.GameBiz} does not match the verified HoYoPlay game id.");
        }

        if (HypergryphGameRegistry.IsKnown(gameId.GameBiz))
        {
            if (!HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.PackageMetadata))
            {
                throw new NotSupportedException($"Hypergryph package metadata is not verified for {gameId.GameBiz}.");
            }
            HypergryphGameId hypergryphGameId = HypergryphGameId.FromGameBiz(gameId.GameBiz)
                ?? throw new NotSupportedException($"Hypergryph package metadata is not verified for {gameId.GameBiz}.");
            GameId expectedGameId = HypergryphGamePackageConverter.CreateGameId(hypergryphGameId);
            if (IsSameGameId(gameId, expectedGameId))
            {
                return expectedGameId;
            }
            throw new InvalidOperationException($"Package task identity for {gameId.GameBiz} does not match the verified Hypergryph game id.");
        }
        throw new NotSupportedException($"Package management is not supported for {gameId.GameBiz}.");
    }


    private static void ValidatePackageTaskOperation(GameBiz gameBiz, GameInstallOperation operation)
    {
        if (operation is not (GameInstallOperation.Install or GameInstallOperation.Update or GameInstallOperation.Predownload or GameInstallOperation.Repair))
        {
            throw new NotSupportedException($"Package task operation {operation} is not supported.");
        }
        if (operation is GameInstallOperation.Predownload && !GameLauncherService.CanPreDownloadGame(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} predownload is not supported.");
        }
        if (operation is GameInstallOperation.Repair && !GameLauncherService.CanRepairGame(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} repair is not supported.");
        }
        if (operation is (GameInstallOperation.Install or GameInstallOperation.Update) && !GameLauncherService.CanInstallGamePackage(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} package install/update is not supported.");
        }
    }


    private static bool IsSameGameId(GameId left, GameId right)
    {
        return string.Equals(left.Id, right.Id, StringComparison.Ordinal)
            && string.Equals(left.GameBiz.Value, right.GameBiz.Value, StringComparison.Ordinal);
    }


    private static bool IsPackageTaskValid(GameInstallContext task)
    {
        try
        {
            _ = ValidatePackageTask(task.GameId, task.Operation);
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentNullException)
        {
            return false;
        }
    }



    public async Task<GameInstallContext> PauseTaskAsync(GameInstallContext task)
    {
        ValidatePackageTask(task.GameId, task.Operation);
        if (RpcService.CheckRpcServerRunning())
        {
            var request = GameInstallRequest.FromTask(task);
            await _rpcService.EnsureRpcServerRunningAsync();
            _logger.LogInformation("Pause game install task: {gameId} {gameBiz}", task.GameId.Id, task.GameId.GameBiz);
            var dto = await _gameInstallerClient.PauseTaskAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
            task = AddOrUpdateTask(dto);
            StartUpdateTaskProgress();
        }
        else
        {
            task.State = GameInstallState.Stop;
            task.ErrorMessage = Lang.RPCServiceExitedUnexpectedly;
        }
        return task;
    }



    public async Task<GameInstallContext> ContinueTaskAsync(GameInstallContext task)
    {
        ValidatePackageTask(task.GameId, task.Operation);
        var request = GameInstallRequest.FromTask(task);
        if (await _rpcService.EnsureRpcServerRunningAsync())
        {
            _logger.LogInformation("Continue game install task: {gameId} {gameBiz}", task.GameId.Id, task.GameId.GameBiz);
            var dto = await _gameInstallerClient.StartOrContinueTaskAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
            task = AddOrUpdateTask(dto);
            StartUpdateTaskProgress();
        }
        return task;
    }



    public async Task<GameInstallContext> StopTaskAsync(GameInstallContext task)
    {
        ValidatePackageTask(task.GameId, task.Operation);
        if (RpcService.CheckRpcServerRunning())
        {
            var request = GameInstallRequest.FromTask(task);
            await _rpcService.EnsureRpcServerRunningAsync();
            _logger.LogInformation("Stop game install task: {gameId} {gameBiz}", task.GameId.Id, task.GameId.GameBiz);
            var dto = await _gameInstallerClient.StopTaskAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
            task = AddOrUpdateTask(dto);
            StartUpdateTaskProgress();
        }
        else
        {
            task.State = GameInstallState.Stop;
            task.ErrorMessage = Lang.RPCServiceExitedUnexpectedly;
        }
        return task;
    }



    public async Task<bool> StartUninstallAsync(GameId gameId, string installPath)
    {
        gameId = ValidateUninstallTask(gameId);
        return await StartUninstallAsync(gameId.GameBiz, gameId.Id, installPath);
    }


    public async Task<bool> StartUninstallAsync(GameBiz gameBiz, string installPath)
    {
        if (!GameLauncherService.CanInstallGamePackage(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} package uninstall is not supported.");
        }
        return await StartUninstallAsync(gameBiz, GetInstallTaskGameId(gameBiz).Id, installPath);
    }


    private async Task<bool> StartUninstallAsync(GameBiz gameBiz, string gameId, string installPath)
    {
        if (await _rpcService.EnsureRpcServerRunningAsync())
        {
            _logger.LogInformation("""
                Start uninstall game:
                GameId: {gameId} {gameBiz}
                InstallPath: {installPath}
                """, gameId, gameBiz, installPath);
            var request = new UninstallGameRequest
            {
                GameBiz = gameBiz,
                GameId = gameId,
                InstallPath = installPath,
                UserDataFolder = AppConfig.UserDataFolder,
                ScreenshotFolder = AppConfig.ScreenshotFolder,
                GameExeName = GameLauncherService.GetGameExeName(gameBiz),
            };
            var response = await _gameInstallerClient.UninstallGameAsync(request);
            if (response.Success)
            {
                return true;
            }
            else
            {
                throw new Exception(response.ErrorMessage);
            }
        }
        else
        {
            return false;
        }
    }



    private async Task<string?> GetHardLinkPathAsync(GameId gameId, string installPath)
    {
        if (!AppConfig.EnableHardLink)
        {
            return null;
        }
        if (GameFeatureConfig.FromGameId(gameId).SupportHardLink)
        {
            string game = gameId.GameBiz.Game;
            Version? lastVersion = null;
            string? lastPath = null;
            foreach (string server in new[] { "cn", "bilibili", "global", })
            {
                string biz = $"{game}_{server}";
                if (gameId.GameBiz != biz)
                {
                    if (_tasks.Values.FirstOrDefault(x => x.GameId.GameBiz == biz) is GameInstallContext task)
                    {
                        if (task.Operation is GameInstallOperation.Install or GameInstallOperation.Update or GameInstallOperation.Repair)
                        {
                            if (!string.IsNullOrWhiteSpace(task.InstallPath) && Path.GetPathRoot(task.InstallPath) == Path.GetPathRoot(installPath) && DriveHelper.GetDriveFormat(installPath) is "NTFS")
                            {
                                return task.InstallPath;
                            }
                        }
                    }
                    string? path = GameLauncherService.GetGameInstallPath(biz);
                    if (!string.IsNullOrWhiteSpace(path) && Path.GetPathRoot(path) == Path.GetPathRoot(installPath) && DriveHelper.GetDriveFormat(path) is "NTFS")
                    {
                        Version? version = await _gameLauncherService.GetLocalGameVersionAsync(biz, path);
                        if (lastPath is null)
                        {
                            lastVersion = version;
                            lastPath = path;
                        }
                        else if (version > lastVersion)
                        {
                            lastVersion = version;
                            lastPath = path;
                        }
                    }

                }
            }
            return lastPath;
        }
        return null;
    }



}
