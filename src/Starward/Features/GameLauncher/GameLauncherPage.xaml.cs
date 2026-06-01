// 文件说明：GameLauncherPage 页面的代码后置，负责数据加载、事件处理和界面状态同步。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Features.Background;
using Starward.Features.CloudGame;
using Starward.Features.GameInstall;
using Starward.Features.HoYoPlay;
using Starward.Features.Overlay;
using Starward.Features.ViewHost;
using Starward.Frameworks;
using Starward.Helpers;
using Starward.RPC.GameInstall;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Timers;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.System;


namespace Starward.Features.GameLauncher;

public sealed partial class GameLauncherPage : PageBase
{


    private readonly ILogger<GameLauncherPage> _logger = AppConfig.GetLogger<GameLauncherPage>();

    private readonly GameLauncherService _gameLauncherService = AppConfig.GetService<GameLauncherService>();

    private readonly GamePackageService _gamePackageService = AppConfig.GetService<GamePackageService>();

    private readonly BackgroundService _backgroundService = AppConfig.GetService<BackgroundService>();

    private readonly GameInstallService _gameInstallService = AppConfig.GetService<GameInstallService>();

    private readonly HoYoPlayService _hoYoPlayService = AppConfig.GetService<HoYoPlayService>();

    private readonly HypergryphServerSwitchService _hypergryphServerSwitchService = AppConfig.GetService<HypergryphServerSwitchService>();


    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer _dispatchTimer;


    public GameLauncherPage()
    {
        this.InitializeComponent();
        _dispatchTimer = DispatcherQueue.CreateTimer();
        _dispatchTimer.Interval = TimeSpan.FromMilliseconds(100);
        _dispatchTimer.Tick += UpdateGameInstallTaskProgress;
    }



    private bool IsHoYoPlayGame => GameLauncherService.IsHoYoPlayGame(CurrentGameBiz);


    private GameId? CurrentHoYoPlayGameId => CurrentGameId is not null
        && CurrentGameId.GameBiz == CurrentGameBiz
        && GameId.IsSupportedHoYoPlayGameId(CurrentGameId)
            ? CurrentGameId
            : GameId.FromGameBiz(CurrentGameBiz);


    public bool IsStandaloneHypergryphAnnouncementVisible { get; set => SetProperty(ref field, value); }


    public bool IsOfficialWebsiteVisible { get; set => SetProperty(ref field, value); }


    public bool IsSklandCommunityVisible { get; set => SetProperty(ref field, value); }


    public bool IsHypergryphServerSwitchVisible { get; set => SetProperty(ref field, value); }


    private void ShowUnsupportedFeatureMessage()
    {
        string? message = GameLauncherService.GetUnsupportedGameFeatureMessage(CurrentGameBiz);
        if (!string.IsNullOrWhiteSpace(message))
        {
            InAppToast.MainWindow?.Warning(null, message, 0);
        }
    }



    protected override void OnLoaded()
    {
        InitializeGameFeature();
        CheckGameVersion();
        UpdateGameInstallTask();
        CheckCloudGame();
        if (CurrentHoYoPlayGameId is not null)
        {
            _ = InitializeGameServerAsync();
        }
        _ = InitializeBackgameImageSwitcherAsync();
        WeakReferenceMessenger.Default.Register<GameInstallPathChangedMessage>(this, OnGameInstallPathChanged);
        WeakReferenceMessenger.Default.Register<MainWindowStateChangedMessage>(this, OnMainWindowStateChanged);
        WeakReferenceMessenger.Default.Register<RemovableStorageDeviceChangedMessage>(this, OnRemovableStorageDeviceChanged);
        WeakReferenceMessenger.Default.Register<GameInstallTaskStartedMessage>(this, OnGameInstallTaskStarted);
        WeakReferenceMessenger.Default.Register<BackgroundChangedMessage>(this, OnBackgroundChanged);
    }



    protected override void OnUnloaded()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _dispatchTimer.Tick -= UpdateGameInstallTaskProgress;
        _dispatchTimer.Stop();
        BackgroundImages = null!;
    }




    private void InitializeGameFeature()
    {
        GameFeatureConfig feature = GameFeatureConfig.FromGameBiz(CurrentGameBiz);
        Button_CloudGame.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
        EnableGameAccountSwitcher = false;
        GameServers = null;
        SelectedGameServer = null;
        if (feature.SupportCloudGame)
        {
            Button_CloudGame.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
        }
        if (feature.SupportGameAccountSwitcher && AppConfig.EnableGameAccountSwitcher)
        {
            EnableGameAccountSwitcher = true;
        }
        IsStandaloneHypergryphAnnouncementVisible =
            CurrentHoYoPlayGameId is null
            && HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow);
        IsOfficialWebsiteVisible = GetOfficialWebsiteUri(CurrentGameBiz) is not null;
        IsSklandCommunityVisible = GetSklandCommunityUri(CurrentGameBiz) is not null;
        IsHypergryphServerSwitchVisible = HypergryphServerSwitchService.IsSupported(CurrentGameBiz);
    }


    public bool EnableGameAccountSwitcher { get; set => SetProperty(ref field, value); }



    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InstalledLocateGameEnabled))]
    public partial GameState GameState { get; set; }




    [RelayCommand]
    private async Task ClickStartGameButtonAsync()
    {
        await Task.Delay(1);
        switch (GameState)
        {
            case GameState.None:
                break;
            case GameState.StartGame:
                await StartGameAsync();
                break;
            case GameState.GameIsRunning:
            case GameState.InstallGame:
                await InstallGameAsync();
                break;
            case GameState.LocateGame:
                await LocateGameAsync();
                break;
            case GameState.ConfigureLaunch:
                await ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.StartupArguments);
                break;
            case GameState.Installing:
                await ChangeGameInstallTaskStateAsync();
                break;
            case GameState.UpdateGame:
                await UpdateGameAsync();
                break;
            case GameState.UpdatePlugin:
            case GameState.ResumeDownload:
                await ResumeDownloadAsync();
                break;
            case GameState.ComingSoon:
                break;
            default:
                break;
        }
    }




    #region Game Server


    public List<GameServerConfig>? GameServers { get; set => SetProperty(ref field, value); }

    [ObservableProperty]
    public partial GameServerConfig? SelectedGameServer { get; set; }
    partial void OnSelectedGameServerChanged(GameServerConfig? oldValue, GameServerConfig? newValue)
    {
        if (oldValue is not null && newValue is not null)
        {
            AppConfig.LastGameIdOfBH3Global = newValue.GameId;
            WeakReferenceMessenger.Default.Send(new BH3GlobalGameServerChangedMessage(newValue.GameId));
        }
    }


    /// <summary>
    /// 初始化区服选项，仅崩坏三国际服使用
    /// </summary>
    /// <returns></returns>
    private async Task InitializeGameServerAsync()
    {
        try
        {
            GameId? currentGameId = CurrentHoYoPlayGameId;
            if (currentGameId is null)
            {
                return;
            }
            GameInfo? gameInfo;
            if (CurrentGameBiz == GameBiz.bh3_global)
            {
                gameInfo = await _hoYoPlayService.GetGameInfoAsync(GameId.FromGameBiz(GameBiz.bh3_global)!);
            }
            else
            {
                gameInfo = await _hoYoPlayService.GetGameInfoAsync(currentGameId);
            }
            if (gameInfo?.GameServerConfigs?.Count > 0)
            {
                GameServers = gameInfo.GameServerConfigs;
                if (GameServers.FirstOrDefault(x => x.GameId == currentGameId.Id) is GameServerConfig config)
                {
                    SelectedGameServer = config;
                }
                else
                {
                    SelectedGameServer = GameServers.FirstOrDefault();
                    if (SelectedGameServer is not null)
                    {
                        currentGameId.Id = SelectedGameServer.GameId;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize game server");
        }
    }



    #endregion




    #region Game Version


    public string? GameInstallPath { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 可移动存储设备提示
    /// </summary>
    public bool IsInstallPathRemovableTipEnabled
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(InstalledLocateGameEnabled));
            }
        }
    }

    /// <summary>
    /// 已安装？定位游戏
    /// </summary>
    public bool InstalledLocateGameEnabled => GameState is GameState.InstallGame && !IsInstallPathRemovableTipEnabled;

    /// <summary>
    /// 预下载按钮是否可用
    /// </summary>
    public bool IsPredownloadButtonEnabled { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 预下载是否完成
    /// </summary>
    public bool IsPredownloadFinished { get; set => SetProperty(ref field, value); }


    private Version? localGameVersion;


    private Version? latestGameVersion;


    private Version? predownloadGameVersion;


    private bool isGameExeExists;



    private async void CheckGameVersion()
    {
        try
        {
            ClearGameVersionState();
            GameInstallPath = GameLauncherService.GetGameInstallPath(CurrentGameBiz);
            if (GameInstallPath is null)
            {
                if (!IsHoYoPlayGame && GameLauncherService.CanDirectLaunchGame(CurrentGameBiz))
                {
                    GameState = GameState.StartGame;
                    return;
                }
                GameState = GameLauncherService.CanInstallGamePackage(CurrentGameBiz)
                    ? GameState.InstallGame
                    : GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz) ? GameState.ConfigureLaunch : GameState.LocateGame;
                return;
            }
            if (!IsHoYoPlayGame)
            {
                if (GameLauncherService.CanInstallGamePackage(CurrentGameBiz))
                {
                    GameInstallPath = GameLauncherService.GetGameInstallPath(CurrentGameBiz, out bool arknightsStorageRemoved);
                    IsInstallPathRemovableTipEnabled = arknightsStorageRemoved;
                    if (GameInstallPath is null || arknightsStorageRemoved)
                    {
                        GameState = GameState.InstallGame;
                        return;
                    }
                    isGameExeExists = await _gameLauncherService.IsGameExeExistsAsync(CurrentGameBiz);
                    localGameVersion = await _gameLauncherService.GetLocalGameVersionAsync(CurrentGameBiz);
                    if (isGameExeExists)
                    {
                        GameState = GameState.StartGame;
                    }
                    else
                    {
                        GameState = GameState.ResumeDownload;
                        return;
                    }
                    await CheckGameRunningAsync();
                    if (localGameVersion is not null)
                    {
                        (latestGameVersion, predownloadGameVersion) = await _gameLauncherService.GetLatestGameVersionAsync(CurrentGameBiz);
                        if (latestGameVersion > localGameVersion)
                        {
                            GameState = GameState.UpdateGame;
                        }
                    }
                    return;
                }
                if (GameLauncherService.CanDirectLaunchGame(CurrentGameBiz))
                {
                    GameState = GameState.StartGame;
                }
                else
                {
                    GameState = GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz) ? GameState.ConfigureLaunch : GameState.LocateGame;
                    if (GameState is GameState.LocateGame)
                    {
                        ShowUnsupportedFeatureMessage();
                    }
                }
                return;
            }
            GameId? currentGameId = CurrentHoYoPlayGameId;
            if (currentGameId is null)
            {
                GameState = GameState.InstallGame;
                return;
            }
            GameInstallPath = GameLauncherService.GetGameInstallPath(currentGameId, out bool storageRemoved);
            IsInstallPathRemovableTipEnabled = storageRemoved;
            if (GameInstallPath is null || storageRemoved)
            {
                GameState = GameState.InstallGame;
                return;
            }
            isGameExeExists = await _gameLauncherService.IsGameExeExistsAsync(currentGameId);
            localGameVersion = await _gameLauncherService.GetLocalGameVersionAsync(currentGameId);
            if (isGameExeExists && localGameVersion != null)
            {
                GameState = GameState.StartGame;
            }
            else
            {
                GameState = GameState.ResumeDownload;
                return;
            }
            await CheckGameRunningAsync();
            (latestGameVersion, predownloadGameVersion) = await _gameLauncherService.GetLatestGameVersionAsync(currentGameId);
            if (latestGameVersion > localGameVersion)
            {
                GameState = GameState.UpdateGame;
                return;
            }
            if (predownloadGameVersion > localGameVersion)
            {
                IsPredownloadButtonEnabled = true;
                IsPredownloadFinished = await _gamePackageService.CheckPreDownloadFinishedAsync(currentGameId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Check game version");
        }
    }


    private void ClearGameVersionState()
    {
        localGameVersion = null;
        latestGameVersion = null;
        predownloadGameVersion = null;
        isGameExeExists = false;
        IsPredownloadButtonEnabled = false;
        IsPredownloadFinished = false;
        IsInstallPathRemovableTipEnabled = false;
    }





    /// <summary>
    /// 定位游戏路径
    /// </summary>
    /// <returns></returns>
    private async Task LocateGameAsync()
    {
        try
        {
            if (GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz))
            {
                await ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.StartupArguments);
                return;
            }
            string? folder = await FileDialogHelper.PickFolderAsync(this.XamlRoot);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                if (DriveHelper.GetDriveType(folder) is DriveType.Network && !new Uri(folder).IsUnc)
                {
                    InAppToast.MainWindow?.Warning(null, Lang.InstallGameDialog_MappedNetworkDrivesAreNotSupportedPleaseUseANetworkSharePathStartingWithDoubleBackslashes, 0);
                }
                else
                {
                    if (!IsHoYoPlayGame)
                    {
                        GameLauncherService.ChangeGameInstallPath(CurrentGameBiz, folder);
                        CheckGameVersion();
                        WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
                        return;
                    }
                    GameId? currentGameId = CurrentHoYoPlayGameId;
                    if (currentGameId is null)
                    {
                        return;
                    }
                    GameLauncherService.ChangeGameInstallPath(currentGameId, folder);
                    CheckGameVersion();
                    WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Locate game");
        }
    }



    /// <summary>
    /// 定位游戏路径
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="args"></param>
    private async void Hyperlink_LocateGame_Click(Microsoft.UI.Xaml.Documents.Hyperlink sender, Microsoft.UI.Xaml.Documents.HyperlinkClickEventArgs args)
    {
        await LocateGameAsync();
    }




    private void OnGameInstallPathChanged(object _, GameInstallPathChangedMessage message)
    {
        CheckGameVersion();
    }




    private void OnMainWindowStateChanged(object _, MainWindowStateChangedMessage message)
    {
        try
        {
            if (message.Activate && (message.ElapsedOver(TimeSpan.FromMinutes(10)) || message.IsCrossingHour))
            {
                CheckGameVersion();
            }
        }
        catch { }
    }




    private void OnRemovableStorageDeviceChanged(object _, RemovableStorageDeviceChangedMessage message)
    {
        try
        {
            CheckGameVersion();
        }
        catch { }
    }




    [RelayCommand]
    private void OpenHypergryphAnnouncementWindow()
    {
        try
        {
            if (!HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow))
            {
                return;
            }
            new ArknightsAnnouncementWindow(CurrentGameBiz)
            {
                ParentWindowHandle = (nint)this.XamlRoot.ContentIslandEnvironment.AppWindowId.Value,
            }.Activate();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open Hypergryph announcement window {GameBiz}", CurrentGameBiz);
        }
    }


    [RelayCommand]
    private async Task OpenOfficialWebsiteAsync()
    {
        try
        {
            Uri? uri = GetOfficialWebsiteUri(CurrentGameBiz);
            if (uri is null)
            {
                return;
            }
            await Launcher.LaunchUriAsync(uri);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open official website {GameBiz}", CurrentGameBiz);
        }
    }


    [RelayCommand]
    private async Task OpenSklandCommunityAsync()
    {
        try
        {
            Uri? uri = GetSklandCommunityUri(CurrentGameBiz);
            if (uri is null)
            {
                return;
            }
            await Launcher.LaunchUriAsync(uri);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open Skland community {GameBiz}", CurrentGameBiz);
        }
    }


    [RelayCommand]
    private async Task OpenHypergryphServerSwitchSettingAsync()
    {
        if (!HypergryphServerSwitchService.IsSupported(CurrentGameBiz))
        {
            return;
        }
        await ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.StartupArguments);
    }


    private static Uri? GetOfficialWebsiteUri(GameBiz gameBiz)
    {
        string? url = gameBiz.Value switch
        {
            GameBiz.arknights_cn or GameBiz.arknights_bilibili => "https://ak.hypergryph.com/",
            GameBiz.arknights_global => "https://www.arknights.global/",
            GameBiz.endfield_cn or GameBiz.endfield_bilibili => "https://endfield.hypergryph.com/",
            GameBiz.endfield_global => "https://endfield.gryphline.com/",
            _ => null,
        };
        return url is null ? null : new Uri(url);
    }


    private static Uri? GetSklandCommunityUri(GameBiz gameBiz)
    {
        string? url = gameBiz.Value switch
        {
            GameBiz.arknights_cn or GameBiz.arknights_bilibili => "https://www.skland.com/game/arknights",
            GameBiz.endfield_cn or GameBiz.endfield_bilibili => "https://www.skland.com/game/endfield",
            _ => null,
        };
        return url is null ? null : new Uri(url);
    }




    #endregion




    #region Start Game




    private Timer processTimer;


    [ObservableProperty]
    private partial Process? GameProcess { get; set; }
    partial void OnGameProcessChanged(Process? oldValue, Process? newValue)
    {
        processTimer?.Stop();
        if (processTimer is null)
        {
            processTimer = new(1000);
            processTimer.Elapsed += (_, _) => CheckGameExited();
        }
        if (newValue != null)
        {
            processTimer?.Start();
            RunningGameInfo = $"{newValue.ProcessName}.exe ({newValue.Id})";
            RunningGameService.AddRuninngGame(CurrentGameBiz, newValue);
        }
        else
        {
            RunningGameInfo = null;
            _logger.LogInformation("Game process exited");
        }
    }



    public string? RunningGameInfo { get; set => SetProperty(ref field, value); }





    private async Task<bool> CheckGameRunningAsync()
    {
        try
        {
            GameId? currentGameId = CurrentHoYoPlayGameId;
            if (currentGameId is null && !GameLauncherService.CanDirectLaunchGame(CurrentGameBiz))
            {
                return false;
            }
            GameProcess = currentGameId is not null
                ? await _gameLauncherService.GetGameProcessAsync(currentGameId)
                : await _gameLauncherService.GetGameProcessAsync(CurrentGameBiz);
            if (GameProcess != null)
            {
                GameState = GameState.GameIsRunning;
                _logger.LogInformation("Game is running ({name}, {pid})", GameProcess.ProcessName, GameProcess.Id);
                return true;
            }
        }
        catch { }
        return false;
    }




    private void CheckGameExited()
    {
        try
        {
            if (GameProcess != null)
            {
                if (GameProcess.HasExited)
                {
                    DispatcherQueue.TryEnqueue(CheckGameVersion);
                    GameProcess = null;
                }
            }
        }
        catch { }
    }




    [RelayCommand]
    private async Task StartGameAsync()
    {
        try
        {
            if (!IsHoYoPlayGame)
            {
                if (!await TrySwitchHypergryphServerAsync())
                {
                    return;
                }
                var arknightsProcess = await _gameLauncherService.StartGameAsync(CurrentGameBiz);
                if (arknightsProcess is not null)
                {
                    GameState = GameState.GameIsRunning;
                    GameProcess = arknightsProcess;
                    WeakReferenceMessenger.Default.Send(new GameStartedMessage());
                }
                return;
            }
            GameId? currentGameId = CurrentHoYoPlayGameId;
            if (currentGameId is null)
            {
                return;
            }
            var process = await _gameLauncherService.StartGameAsync(currentGameId);
            if (process is not null)
            {
                GameState = GameState.GameIsRunning;
                GameProcess = process;
                WeakReferenceMessenger.Default.Send(new GameStartedMessage());
            }
        }
        catch (FileNotFoundException)
        {
            CheckGameVersion();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Start game");
        }
    }


    private async Task<bool> TrySwitchHypergryphServerAsync()
    {
        if (!HypergryphServerSwitchService.IsSupported(CurrentGameBiz))
        {
            return true;
        }
        string? payloadPath = AppConfig.GetHypergryphServerSwitchPayloadPath(CurrentGameBiz);
        if (string.IsNullOrWhiteSpace(payloadPath))
        {
            return true;
        }
        try
        {
            string? installPath = GameLauncherService.GetGameInstallPath(CurrentGameBiz);
            string? exeName = GameLauncherService.GetGameExeName(CurrentGameBiz);
            string? expectedExecutablePath = string.IsNullOrWhiteSpace(installPath) || string.IsNullOrWhiteSpace(exeName)
                ? null
                : Path.Join(installPath, exeName);
            if (string.IsNullOrWhiteSpace(installPath) && AppConfig.GetEnableCustomLaunch(CurrentGameBiz))
            {
                string? customLaunchPath = GameLauncherService.GetThirdPartyToolPath(CurrentGameBiz);
                if (File.Exists(customLaunchPath))
                {
                    installPath = Path.GetDirectoryName(customLaunchPath);
                    expectedExecutablePath = customLaunchPath;
                }
            }
            LocalServerSwitchPlan plan = _hypergryphServerSwitchService.CreatePlan(CurrentGameBiz, installPath, payloadPath, expectedExecutablePath);
            if (_hypergryphServerSwitchService.IsExpectedGameRunning(plan))
            {
                InAppToast.MainWindow?.Warning(null, "Close the game before switching server files.");
                return false;
            }

            string content = string.Format(
                Lang.GameLauncherPage_ServerSwitchConfirm,
                plan.Files.Count,
                FormatServerSwitchBytes(plan.TotalBytes),
                plan.PayloadPath,
                plan.GameRootPath,
                plan.ExistingTargetFileCount);
            var dialog = new ContentDialog
            {
                Title = Lang.Common_Attention,
                Content = new TextBlock { Text = content, TextWrapping = TextWrapping.Wrap },
                PrimaryButtonText = Lang.Common_Confirm,
                SecondaryButtonText = Lang.Common_Cancel,
                DefaultButton = ContentDialogButton.Secondary,
                XamlRoot = this.XamlRoot,
            };
            if (await dialog.ShowAsync() is not ContentDialogResult.Primary)
            {
                return false;
            }

            LocalServerSwitchResult result = await _hypergryphServerSwitchService.SwitchAsync(plan);
            string message = result.UsedCopyFallback
                ? string.Format(Lang.GameLauncherPage_ServerSwitchCopyFallbackFinished, result.FileCount)
                : string.Format(Lang.GameLauncherPage_ServerSwitchFinished, result.FileCount);
            InAppToast.MainWindow?.Success(null, message);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Switch Hypergryph server files {GameBiz}", CurrentGameBiz);
            InAppToast.MainWindow?.Error(ex, "Switch server files");
            return false;
        }
    }


    private static string FormatServerSwitchBytes(long bytes)
    {
        const double KiB = 1024;
        const double MiB = KiB * 1024;
        const double GiB = MiB * 1024;
        return bytes switch
        {
            >= (long)GiB => $"{bytes / GiB:F2} GB",
            >= (long)MiB => $"{bytes / MiB:F1} MB",
            >= (long)KiB => $"{bytes / KiB:F1} KB",
            _ => $"{bytes} B",
        };
    }




    #endregion




    #region Install Game




    private async Task InstallGameAsync()
    {
        try
        {
            if (!GameLauncherService.CanInstallGamePackage(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                return;
            }
            if (_gameInstallTask is null)
            {
                await new InstallGameDialog { CurrentGameBiz = CurrentGameBiz, CurrentGameId = CurrentHoYoPlayGameId, XamlRoot = this.XamlRoot, }.ShowAsync();
            }
            else
            {
                await ChangeGameInstallTaskStateAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Install game {GameBiz}", CurrentGameBiz);
        }
    }



    private async Task ResumeDownloadAsync()
    {
        try
        {
            if (!GameLauncherService.CanInstallGamePackage(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                CheckGameVersion();
                return;
            }
            if (!Directory.Exists(GameInstallPath))
            {
                CheckGameVersion();
                return;
            }
            GameInstallContext? task;
            GameId? currentGameId = CurrentHoYoPlayGameId;
            if (currentGameId is not null)
            {
                AudioLanguage audio = await _gamePackageService.GetAudioLanguageAsync(currentGameId, GameInstallPath);
                task = await _gameInstallService.StartInstallAsync(currentGameId, GameInstallPath, audio);
            }
            else
            {
                task = await _gameInstallService.StartInstallAsync(CurrentGameBiz, GameInstallPath, AudioLanguage.None);
            }
            if (task is not null)
            {
                _gameInstallTask = task;
                _dispatchTimer.Start();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Resume download {GameBiz}", CurrentGameBiz);
        }
    }






    #endregion




    #region Predownload




    [RelayCommand]
    private async Task PredownloadAsync()
    {
        try
        {
            if (!GameLauncherService.CanPreDownloadGame(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                return;
            }
            if (_gameInstallTask is null)
            {
                GameId? currentGameId = CurrentHoYoPlayGameId;
                if (currentGameId is null)
                {
                    return;
                }
                await new PreDownloadDialog { CurrentGameId = currentGameId, XamlRoot = this.XamlRoot }.ShowAsync();
            }
            else if (_gameInstallTask.Operation is GameInstallOperation.Predownload)
            {
                if (_gameInstallTask.State is GameInstallState.Stop or GameInstallState.Paused or GameInstallState.Error or GameInstallState.Queueing)
                {
                    await _gameInstallService.ContinueTaskAsync(_gameInstallTask);
                    _dispatchTimer.Start();
                }
                else if (_gameInstallTask.State is GameInstallState.Waiting or GameInstallState.Downloading or GameInstallState.Decompressing or GameInstallState.Merging or GameInstallState.Verifying)
                {
                    await _gameInstallService.PauseTaskAsync(_gameInstallTask);
                    _dispatchTimer.Start();
                }
                else
                {
                    // GameInstallState.Stop
                    CheckGameVersion();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, nameof(PredownloadAsync));
            if (_gameInstallTask?.Operation is GameInstallOperation.Predownload)
            {
                _gameInstallTask.State = GameInstallState.Error;
                _gameInstallTask.ErrorMessage = ex.Message;
            }
        }
    }





    #endregion



    #region Update



    private async Task UpdateGameAsync()
    {
        try
        {
            if (!GameLauncherService.CanInstallGamePackage(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                CheckGameVersion();
                return;
            }
            if (localGameVersion is not null && latestGameVersion > localGameVersion)
            {
                GameInstallContext? task;
                GameId? currentGameId = CurrentHoYoPlayGameId;
                if (currentGameId is not null)
                {
                    AudioLanguage audio = await _gamePackageService.GetAudioLanguageAsync(currentGameId, GameInstallPath);
                    task = await _gameInstallService.StartUpdateAsync(currentGameId, GameInstallPath!, audio);
                }
                else
                {
                    task = await _gameInstallService.StartUpdateAsync(CurrentGameBiz, GameInstallPath!, AudioLanguage.None);
                }
                if (task is not null)
                {
                    _gameInstallTask = task;
                    _dispatchTimer.Start();
                }
            }
            else
            {
                CheckGameVersion();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Update game {GameBiz}", CurrentGameBiz);
        }
    }



    #endregion



    #region Game Install Task




    private GameInstallContext? _gameInstallTask;



    private async Task ChangeGameInstallTaskStateAsync()
    {
        try
        {
            if (_gameInstallTask is null)
            {
                CheckGameVersion();
            }
            else if (_gameInstallTask.Operation is not GameInstallOperation.Predownload)
            {
                if (_gameInstallTask.State is GameInstallState.Stop or GameInstallState.Paused or GameInstallState.Error or GameInstallState.Queueing)
                {
                    await _gameInstallService.ContinueTaskAsync(_gameInstallTask);
                    _dispatchTimer.Start();
                }
                else if (_gameInstallTask.State is GameInstallState.Waiting or GameInstallState.Downloading or GameInstallState.Decompressing or GameInstallState.Merging or GameInstallState.Verifying)
                {
                    await _gameInstallService.PauseTaskAsync(_gameInstallTask);
                    _dispatchTimer.Start();
                }
                else
                {
                    // GameInstallState.Stop
                    CheckGameVersion();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change game install task state {GameBiz}", CurrentGameBiz);
        }
    }



    private void UpdateGameInstallTask()
    {
        try
        {
            _gameInstallTask ??= GetCurrentGameInstallTask();
            if (_gameInstallTask is not null)
            {
                if (_gameInstallTask.Operation is GameInstallOperation.Predownload)
                {
                    IsPredownloadButtonEnabled = true;
                }
                _dispatchTimer.Start();
            }
        }
        catch { }
    }


    private GameInstallContext? GetCurrentGameInstallTask()
    {
        GameInstallContext? task = _gameInstallService.GetGameInstallTask(CurrentGameBiz);
        return CanAcceptGameInstallTask(task) ? task : null;
    }


    private bool CanAcceptGameInstallTask(GameInstallContext? task)
    {
        if (task is null)
        {
            return false;
        }
        if (task.GameId.GameBiz != CurrentGameBiz)
        {
            return false;
        }
        return task.Operation switch
        {
            GameInstallOperation.Predownload => GameLauncherService.CanPreDownloadGame(CurrentGameBiz),
            GameInstallOperation.Repair => GameLauncherService.CanRepairGame(CurrentGameBiz),
            GameInstallOperation.Install or GameInstallOperation.Update => GameLauncherService.CanInstallGamePackage(CurrentGameBiz),
            _ => false,
        };
    }



    private void OnGameInstallTaskStarted(object _, GameInstallTaskStartedMessage message)
    {
        if (!CanAcceptGameInstallTask(message.InstallTask))
        {
            return;
        }
        GameId? currentGameId = CurrentHoYoPlayGameId;
        if ((currentGameId is not null && IsSameGameId(message.InstallTask.GameId, currentGameId)) || (currentGameId is null && message.InstallTask.GameId.GameBiz == CurrentGameBiz))
        {
            _gameInstallTask = message.InstallTask;
            _dispatchTimer.Start();
        }
    }


    private static bool IsSameGameId(GameId left, GameId right)
    {
        return string.Equals(left.Id, right.Id, StringComparison.Ordinal)
            && string.Equals(left.GameBiz.Value, right.GameBiz.Value, StringComparison.Ordinal);
    }



    private void UpdateGameInstallTaskProgress(Microsoft.UI.Dispatching.DispatcherQueueTimer sender, object args)
    {
        if (_gameInstallTask is null)
        {
            _dispatchTimer.Stop();
            return;
        }
        try
        {
            if (_gameInstallTask.Operation is GameInstallOperation.Predownload)
            {
                Button_Predownload.UpdateGameInstallTaskState(_gameInstallTask);
            }
            else
            {
                GameState = GameState.Installing;
                Button_StartGame.UpdateGameInstallTaskState(_gameInstallTask);
            }
            if (_gameInstallTask.State is GameInstallState.Error)
            {
                _dispatchTimer.Stop();
            }
            else if (_gameInstallTask.State is GameInstallState.Stop or GameInstallState.Finish)
            {
                _dispatchTimer.Stop();
                _gameInstallTask = null;
                CheckGameVersion();
            }
        }
        catch { }
    }




    #endregion




    #region Drop Background File




    private void RootGrid_DragOver(object sender, Microsoft.UI.Xaml.DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            Border_BackgroundDragIn.Opacity = 1;
        }
    }




    private async void RootGrid_Drop(object sender, Microsoft.UI.Xaml.DragEventArgs e)
    {
        Border_BackgroundDragIn.Opacity = 0;
        var defer = e.GetDeferral();
        try
        {
            if ((await e.DataView.GetStorageItemsAsync()).FirstOrDefault() is StorageFile file)
            {
                string? name = await BackgroundService.ChangeCustomBackgroundFileAsync(file);
                if (string.IsNullOrWhiteSpace(name))
                {
                    return;
                }
                AppConfig.SetCustomBg(CurrentGameBiz, name);
                AppConfig.SetEnableCustomBg(CurrentGameBiz, true);
                WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage());
            }
        }
        catch (COMException ex)
        {
            InAppToast.MainWindow?.Error(Lang.GameLauncherSettingDialog_CannotDecodeFile);
            _logger.LogError(ex, "Change custom background failed");
        }
        catch (Exception ex)
        {
            InAppToast.MainWindow?.Error(Lang.GameLauncherSettingDialog_AnUnknownErrorOccurredPleaseCheckTheLogs);
            _logger.LogError(ex, "Change custom background failed");
        }
        defer.Complete();
    }



    private void RootGrid_DragLeave(object sender, Microsoft.UI.Xaml.DragEventArgs e)
    {
        Border_BackgroundDragIn.Opacity = 0;
    }



    #endregion




    #region Game Setting



    [RelayCommand]
    private async Task OpenGameLauncherSettingDialogAsync()
    {
        await ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.BasicInformation);
    }


    private async Task ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage initialPage)
    {
        await new GameLauncherSettingDialog
        {
            CurrentGameBiz = this.CurrentGameBiz,
            CurrentGameId = CurrentHoYoPlayGameId,
            InitialPage = initialPage,
            XamlRoot = this.XamlRoot,
        }.ShowAsync();
        CheckGameVersion();
    }




    #endregion



    #region Switch Background Image


    private const string PlayIcon = "\uF5B0";

    private const string PauseIcon = "\uE62E";


    public List<GameBackground> BackgroundImages { get; set => SetProperty(ref field, value); }

    public bool CanStopVideo { get; set => SetProperty(ref field, value); }

    public string StartStopButtonIcon { get; set => SetProperty(ref field, value); }


    private int currentBackgroundImageIndex;
    public int CurrentBackgroundImageIndex
    {
        get => currentBackgroundImageIndex;
        set
        {
            if (SetProperty(ref currentBackgroundImageIndex, value))
            {
                ChangeBackgroundImageIndex(value);
            }
        }
    }


    private void OnBackgroundChanged(object _, BackgroundChangedMessage message)
    {
        if (message.GameBackground is null)
        {
            _ = InitializeBackgameImageSwitcherAsync();
        }
    }


    private async Task InitializeBackgameImageSwitcherAsync()
    {
        try
        {
            CanStopVideo = false;
            GameId? currentGameId = CurrentHoYoPlayGameId;
            BackgroundImages = currentGameId is null
                ? await _backgroundService.GetGameBackgroundsAsync(CurrentGameBiz)
                : await _backgroundService.GetGameBackgroundsAsync(currentGameId);
            if (currentGameId is null && BackgroundImages.Count == 1 && BackgroundService.IsHypergryphMainBackground(BackgroundImages[0]))
            {
                string? fallback = BackgroundService.GetFallbackBackgroundImage(CurrentGameBiz);
                if (!string.IsNullOrWhiteSpace(fallback))
                {
                    BackgroundImages.Add(GameBackground.FromCustomFile(fallback));
                }
            }
            if (BackgroundImages.Count > 1)
            {
                Border_SwitchBackgroundImage.Visibility = Visibility.Visible;
                GameBackground? currentBackground = currentGameId is null
                    ? await _backgroundService.GetSuggestedGameBackgroundAsync(CurrentGameBiz)
                    : await _backgroundService.GetSuggestedGameBackgroundAsync(currentGameId);
                if (currentBackground != null && BackgroundImages.FirstOrDefault(x => x.Id == currentBackground.Id) is GameBackground current)
                {
                    currentBackgroundImageIndex = Math.Clamp(BackgroundImages.IndexOf(current), 0, BackgroundImages.Count - 1);
                    OnPropertyChanged(nameof(CurrentBackgroundImageIndex));
                    CanStopVideo = current.Type is GameBackground.BACKGROUND_TYPE_VIDEO;
                    if (CanStopVideo)
                    {
                        current.StopVideo = currentBackground.StopVideo;
                        StartStopButtonIcon = current.StopVideo ? PlayIcon : PauseIcon;
                    }
                }
            }
            else
            {
                Border_SwitchBackgroundImage.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize background image switcher {GameBiz}", CurrentGameBiz);
        }
    }


    private void ChangeBackgroundImageIndex(int index)
    {
        try
        {
            if (index < 0 || index >= BackgroundImages.Count)
            {
                return;
            }
            GameBackground current = BackgroundImages[index];
            WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage(current));
            CanStopVideo = current.Type is GameBackground.BACKGROUND_TYPE_VIDEO;
            if (CanStopVideo)
            {
                StartStopButtonIcon = current.StopVideo ? PlayIcon : PauseIcon;
            }
        }
        catch { }
    }


    private void Border_SwitchBackgroundImage_PointerEntered(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        Border_SwitchBackgroundImage.Opacity = 1;
    }


    private void Border_SwitchBackgroundImage_PointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        Border_SwitchBackgroundImage.Opacity = 0;
    }


    int _switchBackgroundTotalDelta = 0;

    private void Border_SwitchBackgroundImage_PointerWheelChanged(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        int delta = e.GetCurrentPoint(this).Properties.MouseWheelDelta;
        _switchBackgroundTotalDelta += delta;
        if (_switchBackgroundTotalDelta <= -120)
        {
            CurrentBackgroundImageIndex++;
            _switchBackgroundTotalDelta = 0;
        }
        else if (_switchBackgroundTotalDelta >= 120)
        {
            CurrentBackgroundImageIndex--;
            _switchBackgroundTotalDelta = 0;
        }
    }


    [RelayCommand]
    public void OpenBackgroundViewWindow()
    {
        try
        {
            new BackgroundViewWindow().Show();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open background view window.");
        }
    }


    [RelayCommand]
    private async Task CopyCurrentBackgroundImageAsync()
    {
        try
        {
            string? path = null;
            GameBackground? background = AppBackground.Current.CurrentGameBackground;
            if (background?.Type is GameBackground.BACKGROUND_TYPE_CUSTOM)
            {
                path = background.Background.Url;
            }
            else if (background?.Type is GameBackground.BACKGROUND_TYPE_VIDEO && !background.StopVideo)
            {
                string name = UrlFileName.GetFromUrlPath(background.Video.Url);
                path = BackgroundService.GetBgFilePath(name);
            }
            else if (background is not null)
            {
                string name = UrlFileName.GetFromUrlPath(background.Background.Url);
                path = BackgroundService.GetBgFilePath(name);
            }
            if (File.Exists(path))
            {
                var file = await StorageFile.GetFileFromPathAsync(path);
                ClipboardHelper.SetStorageItems(DataPackageOperation.Copy, file);
                InAppToast.MainWindow?.Information(Lang.Common_CopiedToClipboard);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Copy current background image {GameBiz}", CurrentGameBiz);
        }
    }


    [RelayCommand]
    private async Task SaveCurrentBackgroundImageAsync()
    {
        try
        {
            string? path = null;
            GameBackground? background = AppBackground.Current.CurrentGameBackground;
            if (background?.Type is GameBackground.BACKGROUND_TYPE_CUSTOM)
            {
                path = background.Background.Url;
            }
            else if (background?.Type is GameBackground.BACKGROUND_TYPE_VIDEO && !background.StopVideo)
            {
                string name = UrlFileName.GetFromUrlPath(background.Video.Url);
                path = BackgroundService.GetBgFilePath(name);
            }
            else if (background is not null)
            {
                string name = UrlFileName.GetFromUrlPath(background.Background.Url);
                path = BackgroundService.GetBgFilePath(name);
            }
            if (File.Exists(path))
            {
                var savePath = await FileDialogHelper.OpenSaveFileDialogAsync(this.XamlRoot, Path.GetFileName(path));
                if (!string.IsNullOrWhiteSpace(savePath))
                {
                    File.Copy(path, savePath, true);
                    var file = await StorageFile.GetFileFromPathAsync(savePath);
                    var options = new FolderLauncherOptions();
                    options.ItemsToSelect.Add(file);
                    await Launcher.LaunchFolderAsync(await file.GetParentAsync(), options);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Save as current background image {GameBiz}", CurrentGameBiz);
        }
    }


    [RelayCommand]
    private void StartOrStopVideoBackground()
    {
        try
        {
            GameBackground current = BackgroundImages[CurrentBackgroundImageIndex];
            if (current.Type is GameBackground.BACKGROUND_TYPE_VIDEO)
            {
                current.StopVideo = !current.StopVideo;
                StartStopButtonIcon = current.StopVideo ? PlayIcon : PauseIcon;
                WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage(current));
            }
        }
        catch { }
    }


    #endregion



    #region Cloud Game


    private void CheckCloudGame()
    {
        try
        {
            GameId? currentGameId = CurrentHoYoPlayGameId;
            if (currentGameId is null)
            {
                return;
            }
            if (!GameFeatureConfig.FromGameId(currentGameId).SupportCloudGame)
            {
                return;
            }
            Process? process = CloudGameService.GetCloudGameProcess(currentGameId);
            if (process is not null)
            {
                RunningGameService.AddRuninngGame(CurrentGameBiz, process);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Check cloud game {GameBiz}", CurrentGameBiz);
        }
    }


    #endregion


}
