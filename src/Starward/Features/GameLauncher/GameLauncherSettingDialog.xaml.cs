// 文件说明：GameLauncherSettingDialog 对话框的代码后置，负责弹窗数据绑定、确认/取消和校验逻辑。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.WinUI.Controls;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Starward.Core;
using Starward.Core.Hypergryph;
using Starward.Core.HoYoPlay;
using Starward.Features;
using Starward.Features.Background;
using Starward.Features.GameInstall;
using Starward.Features.GameSelector;
using Starward.Features.HoYoPlay;
using Starward.Helpers;
using Starward.RPC.GameInstall;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.System;

#pragma warning disable MVVMTK0034 // Direct field reference to [ObservableProperty] backing field
#pragma warning disable MVVMTK0045 // Using [ObservableProperty] on fields is not AOT compatible for WinRT


namespace Starward.Features.GameLauncher;

public enum GameLauncherSettingDialogPage
{
    BasicInformation = 0,
    StartupArguments = 1,
    CustomBackground = 2,
    GamePackages = 3,
}


[INotifyPropertyChanged]
public sealed partial class GameLauncherSettingDialog : ContentDialog
{


    private readonly ILogger<GameLauncherSettingDialog> _logger = AppConfig.GetLogger<GameLauncherSettingDialog>();


    private readonly HoYoPlayService _hoyoPlayService = AppConfig.GetService<HoYoPlayService>();


    private readonly GameLauncherService _gameLauncherService = AppConfig.GetService<GameLauncherService>();


    private readonly GamePackageService _gamePackageService = AppConfig.GetService<GamePackageService>();

    private readonly GameInstallService _gameInstallService = AppConfig.GetService<GameInstallService>();

    private readonly HypergryphClient _hypergryphClient = AppConfig.GetService<HypergryphClient>();


    private readonly BackgroundService _backgroundService = AppConfig.GetService<BackgroundService>();


    public GameLauncherSettingDialog()
    {
        this.InitializeComponent();
        this.Loaded += GameLauncherSettingDialog_Loaded;
        this.Unloaded += GameLauncherSettingDialog_Unloaded;
    }



    public GameId? CurrentGameId { get; set; }


    public GameBiz CurrentGameBiz { get; set; }


    public GameLauncherSettingDialogPage InitialPage { get; set; }


    private GameId? CurrentHoYoPlayGameId => CurrentGameId is not null
        && CurrentGameId.GameBiz == CurrentGameBiz
        && GameId.IsSupportedHoYoPlayGameId(CurrentGameId)
            ? CurrentGameId
            : GameId.FromGameBiz(CurrentGameBiz);


    private bool IsHoYoPlayGame => GameLauncherService.IsHoYoPlayGame(CurrentGameBiz);


    private void ShowUnsupportedFeatureMessage()
    {
        string? message = GameLauncherService.GetUnsupportedGameFeatureMessage(CurrentGameBiz);
        if (!string.IsNullOrWhiteSpace(message))
        {
            InAppToast.MainWindow?.Warning(null, message, 0);
        }
    }



    private void FlipView_Settings_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var grid = VisualTreeHelper.GetChild(FlipView_Settings, 0);
            if (grid != null)
            {
                var count = VisualTreeHelper.GetChildrenCount(grid);
                if (count > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var child = VisualTreeHelper.GetChild(grid, i);
                        if (child is Button button)
                        {
                            button.IsHitTestVisible = false;
                            button.Opacity = 0;
                        }
                        else if (child is ScrollViewer scrollViewer)
                        {
                            scrollViewer.PointerWheelChanged += (_, e) => e.Handled = true;
                        }
                    }
                }
            }
        }
        catch { }
    }



    private void NavigationView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        try
        {
            if (args.InvokedItemContainer?.Tag is string index && int.TryParse(index, out int target))
            {
                int steps = target - FlipView_Settings.SelectedIndex;
                if (steps > 0)
                {
                    for (int i = 0; i < steps; i++)
                    {
                        FlipView_Settings.SelectedIndex++;
                    }
                }
                else
                {
                    for (int i = 0; i < -steps; i++)
                    {
                        FlipView_Settings.SelectedIndex--;
                    }
                }
            }
        }
        catch { }
    }




    private async void GameLauncherSettingDialog_Loaded(object sender, RoutedEventArgs e)
    {
        if (!CurrentGameBiz.IsKnown() && CurrentGameId is not null)
        {
            CurrentGameBiz = CurrentGameId.GameBiz;
        }
        bool hasHoYoPlayNoticeWindow = GameFeatureConfig.FromGameBiz(CurrentGameBiz).InGameNoticesWindow;
        bool hasHypergryphAnnouncementWindow = HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow);
        GameAnnouncementSettingVisibility = hasHoYoPlayNoticeWindow || hasHypergryphAnnouncementWindow ? Visibility.Visible : Visibility.Collapsed;
        GameNoticeRedHotSettingVisibility = hasHoYoPlayNoticeWindow ? Visibility.Visible : Visibility.Collapsed;
        CheckCanRepairGame();
        await InitializeBasicInfoAsync();
        InitializeStartArgument();
        InitializeCustomBg();
        if (GameLauncherService.CanCheckGamePackage(CurrentGameBiz))
        {
            NavigationViewItem_GamePackages.Visibility = Visibility.Visible;
            await InitializeGamePackagesAsync();
        }
        else
        {
            NavigationViewItem_GamePackages.Visibility = Visibility.Collapsed;
            ClearGamePackageState();
        }
        SelectInitialPage();
    }


    private void SelectInitialPage()
    {
        int target = Math.Clamp((int)InitialPage, 0, FlipView_Settings.Items.Count - 1);
        if (target == (int)GameLauncherSettingDialogPage.GamePackages && NavigationViewItem_GamePackages.Visibility is not Visibility.Visible)
        {
            target = (int)GameLauncherSettingDialogPage.BasicInformation;
        }
        FlipView_Settings.SelectedIndex = target;
        if (target < NavigationView_Settings.MenuItems.Count)
        {
            NavigationView_Settings.SelectedItem = NavigationView_Settings.MenuItems[target];
        }
    }


    private void GameLauncherSettingDialog_Unloaded(object sender, RoutedEventArgs e)
    {
        ClearGamePackageState();
        FlipView_Settings.Items.Clear();
    }




    [RelayCommand]
    private void Close()
    {
        this.Hide();
    }





    #region 基本信息



    private bool? _hasAudioPackages;


    public bool CanRepairGame { get; set => SetProperty(ref field, value); } = true;


    public GameBizIcon CurrentGameBizIcon { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 安装路径
    /// </summary>
    public string? InstallPath
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(LocateGameButtonVisibility));
                OnPropertyChanged(nameof(RelocateGameButtonVisibility));
            }
        }
    }


    private bool CanLocateGameInstallFolder => !GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz);


    public Visibility LocateGameButtonVisibility => CanLocateGameInstallFolder && string.IsNullOrWhiteSpace(InstallPath) ? Visibility.Visible : Visibility.Collapsed;


    public Visibility RelocateGameButtonVisibility => CanLocateGameInstallFolder && !string.IsNullOrWhiteSpace(InstallPath) ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// 文件夹大小
    /// </summary>
    public string? GameSize { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 是否可以卸载
    /// </summary>
    public Visibility UninstallEnabled { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;

    /// <summary>
    /// 是否可以修复
    /// </summary>
    public Visibility RepairEnabled { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;

    /// <summary>
    /// 是否启用公告
    /// </summary>
    public bool EnableBannerAndPost
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.EnableBannerAndPost = value;
                WeakReferenceMessenger.Default.Send(new GameAnnouncementSettingChangedMessage());
            }
        }
    } = AppConfig.EnableBannerAndPost;


    /// <summary>
    /// 是否启用游戏公告红点
    /// </summary>
    public bool DisableGameNoticeRedHot
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.DisableGameNoticeRedHot = value;
                WeakReferenceMessenger.Default.Send(new GameAnnouncementSettingChangedMessage());
            }
        }
    } = AppConfig.DisableGameNoticeRedHot;


    /// <summary>
    /// 使用 CMD 启动游戏
    /// </summary>
    public bool StartGameWithCMD
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.StartGameWithCMD = value;
            }
        }
    } = AppConfig.StartGameWithCMD;


    public Visibility GameAnnouncementSettingVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;


    public Visibility GameNoticeRedHotSettingVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;




    private async Task InitializeBasicInfoAsync()
    {
        try
        {
            CurrentGameBizIcon = new GameBizIcon(CurrentGameBiz);
            InstallPath = GameLauncherService.GetGameInstallPath(CurrentGameBiz);
            GameSize = GetSize(InstallPath);
            bool storageRemoved = AppConfig.GetGameInstallPathRemovable(CurrentGameBiz) && !Directory.Exists(InstallPath);
            if (GameLauncherService.CanInstallGamePackage(CurrentGameBiz)
                && InstallPath != null
                && !storageRemoved
                && await GetGameProcessAsync() is null)
            {
                UninstallEnabled = Visibility.Visible;
            }
            else
            {
                UninstallEnabled = Visibility.Collapsed;
            }
            RepairEnabled = GameLauncherService.CanRepairGame(CurrentGameBiz) ? UninstallEnabled : Visibility.Collapsed;
            await InitializeAudioLanguageAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "InitializeBasicInfoAsync ({biz})", CurrentGameBiz);
        }
    }



    private static string? GetSize(string? path)
    {
        if (!Directory.Exists(path))
        {
            return null;
        }
        var size = new DirectoryInfo(path).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
        var gb = (double)size / (1 << 30);
        return $"{gb:F2}GB";
    }



    private async Task InitializeAudioLanguageAsync()
    {
        try
        {
            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is null || !IsHoYoPlayGame)
            {
                _hasAudioPackages = false;
                return;
            }
            GameConfig? config = await _hoyoPlayService.GetGameConfigAsync(gameId);
            if (config is not null)
            {
                if (!string.IsNullOrWhiteSpace(config.AudioPackageScanDir))
                {
                    _hasAudioPackages = true;
                    Segmented_SelectLanguage.SelectedItems.Clear();
                    AudioLanguage audioLanguage = await _gamePackageService.GetAudioLanguageAsync(gameId, InstallPath);
                    if (audioLanguage.HasFlag(AudioLanguage.Chinese))
                    {
                        Segmented_SelectLanguage.SelectedItems.Add(SegmentedItem_Chinese);
                    }
                    if (audioLanguage.HasFlag(AudioLanguage.English))
                    {
                        Segmented_SelectLanguage.SelectedItems.Add(SegmentedItem_English);
                    }
                    if (audioLanguage.HasFlag(AudioLanguage.Japanese))
                    {
                        Segmented_SelectLanguage.SelectedItems.Add(SegmentedItem_Japanese);
                    }
                    if (audioLanguage.HasFlag(AudioLanguage.Korean))
                    {
                        Segmented_SelectLanguage.SelectedItems.Add(SegmentedItem_Korean);
                    }
                }
                else
                {
                    _hasAudioPackages = false;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "InitializeAudioLanguageAsync ({biz})", CurrentGameBiz);
        }
    }



    /// <summary>
    /// 打开游戏安装文件夹
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenInstalGameFolderAsync()
    {
        try
        {
            if (Directory.Exists(InstallPath))
            {
                await Launcher.LaunchUriAsync(new Uri(InstallPath));
            }
        }
        catch { }
    }


    /// <summary>
    /// 删除游戏安装路径
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task DeleteGameInstllPathAsync()
    {
        try
        {
            GameLauncherService.ChangeGameInstallPath(CurrentGameBiz, null);
            WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
            await InitializeBasicInfoAsync();
            await TryStopGameInstallTaskAsync();
        }
        catch { }
    }



    /// <summary>
    /// 定位游戏路径
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task LocateGameAsync()
    {
        try
        {
            if (!CanLocateGameInstallFolder)
            {
                return;
            }
            string? previousInstallPath = InstallPath;
            string? folder = await FileDialogHelper.PickFolderAsync(this.XamlRoot);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                if (DriveHelper.GetDriveType(folder) is DriveType.Network && !new Uri(folder).IsUnc)
                {
                    TextBlock_NetworkDriveWarning.Visibility = Visibility.Visible;
                }
                else
                {
                    TextBlock_NetworkDriveWarning.Visibility = Visibility.Collapsed;
                    GameLauncherService.ChangeGameInstallPath(CurrentGameBiz, folder);
                    await InitializeBasicInfoAsync();
                    WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
                    if (previousInstallPath != folder)
                    {
                        await TryStopGameInstallTaskAsync();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Locate game failed {GameBiz}", CurrentGameBiz);
        }
    }



    /// <summary>
    /// 检查是否可以修复游戏
    /// </summary>
    private void CheckCanRepairGame()
    {
        if (!GameLauncherService.CanRepairGame(CurrentGameBiz))
        {
            CanRepairGame = false;
            Button_RepairGame.Visibility = Visibility.Collapsed;
            return;
        }
        Button_RepairGame.Visibility = Visibility.Visible;
        CanRepairGame = true;
        GameId? gameId = CurrentHoYoPlayGameId;
        if (gameId is null)
        {
            return;
        }
        if (_gameInstallService.GetGameInstallTask(gameId) is GameInstallContext task)
        {
            if (task.State is not GameInstallState.Stop and not GameInstallState.Finish)
            {
                Button_RepairGame.IsEnabled = false;
            }
        }
    }



    /// <summary>
    /// 修复游戏
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task RepairGameAsync()
    {
        if (!GameLauncherService.CanRepairGame(CurrentGameBiz))
        {
            ShowUnsupportedFeatureMessage();
            return;
        }
        if (_hasAudioPackages is null)
        {
            return;
        }
        if (_hasAudioPackages.Value && Button_StartRepairing.Visibility is Visibility.Collapsed)
        {
            Segmented_SelectLanguage.Visibility = Visibility.Visible;
            Button_StartRepairing.Visibility = Visibility.Visible;
            Button_RepairGame.Visibility = Visibility.Collapsed;
        }
        else
        {
            await RepairGameInternalAsync();
        }
    }



    [RelayCommand]
    private async Task RepairGameInternalAsync()
    {
        try
        {
            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is null || !GameLauncherService.CanRepairGame(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                return;
            }
            if (!Directory.Exists(InstallPath))
            {
                return;
            }
            AudioLanguage audio = AudioLanguage.None;
            foreach (SegmentedItem item in Segmented_SelectLanguage.SelectedItems.Cast<SegmentedItem>())
            {
                audio |= item.Tag switch
                {
                    "zh-cn" => AudioLanguage.Chinese,
                    "en-us" => AudioLanguage.English,
                    "ja-jp" => AudioLanguage.Japanese,
                    "ko-kr" => AudioLanguage.Korean,
                    _ => AudioLanguage.None,
                };
            }
            GameInstallContext? task = await _gameInstallService.StartRepairAsync(gameId, InstallPath, audio);
            if (task is not null && task.State is not GameInstallState.Stop and not GameInstallState.Error)
            {
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(task));
                Close();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Repair game internal {GameBiz}", CurrentGameBiz);
        }
    }




    public string? UninstallError { get; set => SetProperty(ref field, value); }



    [RelayCommand]
    private void ShowUninstallGameWarning()
    {
        try
        {
            if (!GameLauncherService.CanInstallGamePackage(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                return;
            }
            if (Directory.Exists(InstallPath))
            {
                string installPath = Path.GetFullPath(InstallPath);
                if (Path.GetPathRoot(InstallPath) == InstallPath)
                {
                    // 不能删除驱动器根目录
                    UninstallError = Lang.GameLauncherSettingDialog_CannotDeleteTheDriveRootDirectory;
                    return;
                }
                if (Directory.Exists(AppConfig.UserDataFolder))
                {
                    string userDataFolder = Path.GetFullPath(AppConfig.UserDataFolder);
                    if (userDataFolder.StartsWith(installPath))
                    {
                        // Starward 数据文件夹位于游戏文件夹内，删除游戏时会一并删除。请在设置页面修改数据文件夹位置后重试。
                        UninstallError = Lang.GameLauncherSettingDialog_UninstallGameUserDataFolderWarning;
                        return;
                    }
                }
                string baseFolder = AppContext.BaseDirectory.TrimEnd('/', '\\');
                if (baseFolder.StartsWith(installPath))
                {
                    // Starward 程序位于游戏文件夹内，删除游戏时会一并被删除。请将程序移出游戏文件夹后重试。
                    UninstallError = Lang.GameLauncherSettingDialog_UninstallGameStarwardProgramFolderWarning;
                    return;
                }
                Grid_UninstallWarning.Visibility = Visibility.Visible;
            }
            else
            {
                _ = InitializeBasicInfoAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Show uninstall game warning {GameBiz}", CurrentGameBiz);
        }
    }



    [RelayCommand]
    private async Task UninstallGameAsync()
    {
        try
        {
            UninstallError = null;
            if (!GameLauncherService.CanInstallGamePackage(CurrentGameBiz))
            {
                ShowUnsupportedFeatureMessage();
                await InitializeBasicInfoAsync();
                return;
            }
            if (await GetGameProcessAsync() is not null)
            {
                UninstallError = Lang.LauncherPage_GameIsRunning;
                await InitializeBasicInfoAsync();
                return;
            }
            if (Directory.Exists(InstallPath))
            {
                if (await _gameInstallService.StartUninstallAsync(CurrentGameBiz, InstallPath))
                {
                    _logger.LogInformation("""
                        Uninstall game finished:
                        GameBiz: {gameBiz}
                        InstallPath: {installPath}
                        """, CurrentGameBiz, InstallPath);
                    Grid_UninstallWarning.Visibility = Visibility.Collapsed;
                    WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
                    CheckCanRepairGame();
                    await InitializeBasicInfoAsync();
                }
            }
            else
            {
                await InitializeBasicInfoAsync();
            }
        }
        catch (Exception ex)
        {
            UninstallError = ex.Message;
            _logger.LogError(ex, "Uninstall game failed {GameBiz}", CurrentGameBiz);
        }
    }



    private void Segmented_SelectLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is Segmented segmented)
        {
            if (segmented.SelectedItems.Count > 0)
            {
                CanRepairGame = true;
            }
            else
            {
                CanRepairGame = GameLauncherService.CanRepairGame(CurrentGameBiz) && _hasAudioPackages is false;
            }
        }
    }



    private async Task TryStopGameInstallTaskAsync()
    {
        try
        {
            if (_gameInstallService.GetGameInstallTask(CurrentGameBiz) is GameInstallContext task)
            {
                if (task.State is not GameInstallState.Stop and not GameInstallState.Finish)
                {
                    await _gameInstallService.StopTaskAsync(task);
                    await Task.Delay(1000);
                    CheckCanRepairGame();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Try stop game install task {GameBiz}", CurrentGameBiz);
        }
    }


    private async Task<System.Diagnostics.Process?> GetGameProcessAsync()
    {
        GameId? gameId = CurrentHoYoPlayGameId;
        return gameId is not null
            ? await _gameLauncherService.GetGameProcessAsync(gameId)
            : await _gameLauncherService.GetGameProcessAsync(CurrentGameBiz);
    }




    #endregion




    #region 启动参数


    /// <summary>
    /// 命令行启动参数
    /// </summary>
    [ObservableProperty]
    public string? _StartGameArgument;
    partial void OnStartGameArgumentChanged(string? value)
    {
        AppConfig.SetStartArgument(CurrentGameBiz, value);
    }


    /// <summary>
    /// 启动游戏后的操作
    /// </summary>
    public int StartGameAction
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.StartGameAction = (StartGameAction)value;
            }
        }
    } = Math.Clamp((int)AppConfig.StartGameAction, 0, 2);


    /// <summary>
    /// 是否启用第三方工具
    /// </summary>
    [ObservableProperty]
    public bool _EnableThirdPartyTool;
    partial void OnEnableThirdPartyToolChanged(bool value)
    {
        if (GameLauncherService.IsHypergryphGame(CurrentGameBiz))
        {
            AppConfig.SetEnableCustomLaunch(CurrentGameBiz, value);
        }
        else
        {
            AppConfig.SetEnableThirdPartyTool(CurrentGameBiz, value);
        }
    }


    /// <summary>
    /// 第三方工具路径
    /// </summary>
    [ObservableProperty]
    public string? _ThirdPartyToolPath;
    partial void OnThirdPartyToolPathChanged(string? value)
    {
        try
        {
            GameLauncherService.SetThirdPartyToolPath(CurrentGameBiz, value);
        }
        catch { }
    }



    public Visibility ServerSwitchPayloadVisibility => HypergryphServerSwitchService.IsSupported(CurrentGameBiz) ? Visibility.Visible : Visibility.Collapsed;


    /// <summary>
    /// Hypergryph 本地切服 payload 目录
    /// </summary>
    [ObservableProperty]
    public string? _ServerSwitchPayloadPath;
    partial void OnServerSwitchPayloadPathChanged(string? value)
    {
        AppConfig.SetHypergryphServerSwitchPayloadPath(CurrentGameBiz, value);
    }


    private void InitializeStartArgument()
    {
        _StartGameArgument = AppConfig.GetStartArgument(CurrentGameBiz);
        bool enableThirdPartyTool = GameLauncherService.IsHypergryphGame(CurrentGameBiz)
            ? AppConfig.GetEnableCustomLaunch(CurrentGameBiz)
            : AppConfig.GetEnableThirdPartyTool(CurrentGameBiz);
        _ThirdPartyToolPath = GameLauncherService.GetThirdPartyToolPath(CurrentGameBiz);
        _ServerSwitchPayloadPath = AppConfig.GetHypergryphServerSwitchPayloadPath(CurrentGameBiz);
        OnPropertyChanged(nameof(StartGameArgument));
        OnPropertyChanged(nameof(ThirdPartyToolPath));
        OnPropertyChanged(nameof(ServerSwitchPayloadPath));
        OnPropertyChanged(nameof(ServerSwitchPayloadVisibility));
        if (InitialPage is GameLauncherSettingDialogPage.StartupArguments && GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz))
        {
            EnableThirdPartyTool = true;
        }
        else
        {
            _EnableThirdPartyTool = enableThirdPartyTool;
            OnPropertyChanged(nameof(EnableThirdPartyTool));
        }
    }



    /// <summary>
    /// 修改第三方启动工具路径
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task ChangeThirdPartyPathAsync()
    {
        try
        {
            var file = await FileDialogHelper.PickSingleFileAsync(this.XamlRoot);
            if (File.Exists(file))
            {
                ThirdPartyToolPath = file;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change third party tool path ({biz})", CurrentGameBiz);
        }
    }


    /// <summary>
    /// 打开第三方工具文件夹
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenThirdPartyToolFolderAsync()
    {
        try
        {
            if (File.Exists(ThirdPartyToolPath))
            {
                var folder = Path.GetDirectoryName(ThirdPartyToolPath);
                var file = await StorageFile.GetFileFromPathAsync(ThirdPartyToolPath);
                var option = new FolderLauncherOptions();
                option.ItemsToSelect.Add(file);
                await Launcher.LaunchFolderPathAsync(folder, option);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open third party tool folder {folder}", ThirdPartyToolPath);
        }
    }


    /// <summary>
    /// 删除第三方工具路径
    /// </summary>
    [RelayCommand]
    private void DeleteThirdPartyToolPath()
    {
        ThirdPartyToolPath = null;
    }


    /// <summary>
    /// 修改 Hypergryph 本地切服 payload 目录
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task ChangeServerSwitchPayloadPathAsync()
    {
        try
        {
            string? folder = await FileDialogHelper.PickFolderAsync(this.XamlRoot);
            if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
            {
                ServerSwitchPayloadPath = folder;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change Hypergryph server switch payload path ({GameBiz})", CurrentGameBiz);
        }
    }


    /// <summary>
    /// 打开 Hypergryph 本地切服 payload 目录
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenServerSwitchPayloadFolderAsync()
    {
        try
        {
            if (Directory.Exists(ServerSwitchPayloadPath))
            {
                await Launcher.LaunchFolderPathAsync(ServerSwitchPayloadPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open Hypergryph server switch payload folder {Path}", ServerSwitchPayloadPath);
        }
    }


    /// <summary>
    /// 删除 Hypergryph 本地切服 payload 目录
    /// </summary>
    [RelayCommand]
    private void DeleteServerSwitchPayloadPath()
    {
        ServerSwitchPayloadPath = null;
    }





    #endregion




    #region 自定义背景



    /// <summary>
    /// 是否启用自定义背景
    /// </summary>
    [ObservableProperty]
    public bool _EnableCustomBg;
    partial void OnEnableCustomBgChanged(bool value)
    {
        AppConfig.SetEnableCustomBg(CurrentGameBiz, value);
        WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage());
    }


    /// <summary>
    /// 自定义背景，文件名，存储在 UserDataFolder/bg
    /// </summary>
    public string? CustomBg { get; set => SetProperty(ref field, value); }


    /// <summary>
    /// 修改背景错误信息
    /// </summary>
    public string? ChangeBgError { get; set => SetProperty(ref field, value); }


    private void InitializeCustomBg()
    {
        _EnableCustomBg = AppConfig.GetEnableCustomBg(CurrentGameBiz);
        CustomBg = AppConfig.GetCustomBg(CurrentGameBiz);
        OnPropertyChanged(nameof(EnableCustomBg));
    }



    /// <summary>
    /// 修改自定义背景
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task ChangeCustomBgAsync()
    {
        try
        {
            ChangeBgError = null;
            string? name = await _backgroundService.ChangeCustomBackgroundFileAsync(this.XamlRoot);
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }
            CustomBg = name;
            AppConfig.SetCustomBg(CurrentGameBiz, name);
            WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage());
        }
        catch (COMException ex)
        {
            ChangeBgError = Lang.GameLauncherSettingDialog_CannotDecodeFile;
            _logger.LogError(ex, "Change custom background failed");
        }
        catch (Exception ex)
        {
            ChangeBgError = Lang.GameLauncherSettingDialog_AnUnknownErrorOccurredPleaseCheckTheLogs;
            _logger.LogError(ex, "Change custom background failed");
        }
    }



    /// <summary>
    /// 打开自定义背景文件
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenCustomBgAsync()
    {
        try
        {
            string path = Path.Join(AppConfig.CacheFolder, "bg", CustomBg);
            if (File.Exists(path))
            {
                await Launcher.LaunchUriAsync(new Uri(path));
            }
        }
        catch { }
    }



    /// <summary>
    /// 删除自定义背景
    /// </summary>
    [RelayCommand]
    private void DeleteCustomBg()
    {
        CustomBg = null;
        AppConfig.SetCustomBg(CurrentGameBiz, null);
        WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage());
    }



    /// <summary>
    /// 视频背景音量
    /// </summary>
    public int VideoBgVolume
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(VideoBgVolumeButtonIcon));
                WeakReferenceMessenger.Default.Send(new VideoBgVolumeChangedMessage(value));
                AppConfig.VideoBgVolume = value;
            }
        }
    } = AppConfig.VideoBgVolume;



    /// <summary>
    /// 音量图标
    /// </summary>
    public string VideoBgVolumeButtonIcon => VideoBgVolume switch
    {
        > 66 => "\uE995",
        > 33 => "\uE994",
        > 1 => "\uE993",
        _ => "\uE992",
    };


    private int notMuteVolume = 100;

    /// <summary>
    /// 静音
    /// </summary>
    [RelayCommand]
    private void Mute()
    {
        if (VideoBgVolume > 0)
        {
            notMuteVolume = VideoBgVolume;
            VideoBgVolume = 0;
        }
        else
        {
            VideoBgVolume = notMuteVolume;
        }
    }





    /// <summary>
    /// 接受拖放文件
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void Grid_BackgroundDragIn_DragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = DataPackageOperation.Copy;
    }



    /// <summary>
    /// 拖放文件，修改自定义背景
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private async void Grid_BackgroundDragIn_Drop(object sender, DragEventArgs e)
    {
        ChangeBgError = null;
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
                CustomBg = name;
                AppConfig.SetCustomBg(CurrentGameBiz, name);
                if (EnableCustomBg)
                {
                    WeakReferenceMessenger.Default.Send(new BackgroundChangedMessage());
                }
                else
                {
                    EnableCustomBg = true;
                }
            }
        }
        catch (COMException ex)
        {
            ChangeBgError = Lang.GameLauncherSettingDialog_CannotDecodeFile;
            _logger.LogError(ex, "Change custom background failed");
        }
        catch (Exception ex)
        {
            ChangeBgError = Lang.GameLauncherSettingDialog_AnUnknownErrorOccurredPleaseCheckTheLogs;
            _logger.LogError(ex, "Change custom background failed");
        }
        defer.Complete();
    }



    #endregion




    #region 游戏包体



    /// <summary>
    /// 最新版本
    /// </summary>
    public string LatestVersion { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 最新版本包体
    /// </summary>
    public List<PackageGroup> LatestPackageGroups { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 预下载版本
    /// </summary>
    public string PreInstallVersion { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 预下载版本包体
    /// </summary>
    public List<PackageGroup> PreInstallPackageGroups { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 是否显示预下载包体页
    /// </summary>
    public bool IsPreInstallPackageVisible { get; set => SetProperty(ref field, value); }




    private async Task InitializeGamePackagesAsync()
    {
        try
        {
            ClearGamePackageState();
            if (!GameLauncherService.CanCheckGamePackage(CurrentGameBiz))
            {
                return;
            }
            if (HypergryphGameId.FromGameBiz(CurrentGameBiz) is HypergryphGameId hypergryphGameId)
            {
                HypergryphLatestGameInfo latest = await _hypergryphClient.GetLatestGameAsync(hypergryphGameId);
                var hypergryphPackage = HypergryphGamePackageConverter.ToGamePackage(latest, HypergryphGamePackageConverter.CreateGameId(hypergryphGameId));
                LatestVersion = hypergryphPackage.Main.Major!.Version;
                LatestPackageGroups = GetGameResourcePackageGroups(hypergryphPackage.Main);
                IsPreInstallPackageVisible = false;
                return;
            }
            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is null)
            {
                return;
            }
            var gamePackage = await _hoyoPlayService.GetGamePackageAsync(gameId);
            LatestVersion = gamePackage.Main.Major!.Version;
            var list = GetGameResourcePackageGroups(gamePackage.Main);
            var sdk = await _hoyoPlayService.GetGameChannelSDKAsync(gameId);
            if (sdk is not null)
            {
                list.Add(new PackageGroup
                {
                    Name = "Channel SDK",
                    Items = [new PackageItem
                    {
                        FileName = UrlFileName.GetFromUrlPath(sdk.ChannelSDKPackage.Url),
                        Url = sdk.ChannelSDKPackage.Url,
                        Md5 = sdk.ChannelSDKPackage.MD5,
                        PackageSize = sdk.ChannelSDKPackage.Size,
                        DecompressSize = sdk.ChannelSDKPackage.DecompressedSize,
                    }],
                });
            }
            // todo plugin
            LatestPackageGroups = list;
            if (!string.IsNullOrWhiteSpace(gamePackage.PreDownload?.Major?.Version))
            {
                PreInstallVersion = gamePackage.PreDownload.Major.Version;
                PreInstallPackageGroups = GetGameResourcePackageGroups(gamePackage.PreDownload);
                IsPreInstallPackageVisible = true;
            }
        }
        catch (Exception ex)
        {
            ClearGamePackageState();
            _logger.LogError(ex, "Get game resource failed, gameBiz: {gameBiz}", CurrentGameBiz);
        }
    }


    private void ClearGamePackageState()
    {
        LatestVersion = "";
        LatestPackageGroups = null!;
        PreInstallVersion = "";
        PreInstallPackageGroups = null!;
        IsPreInstallPackageVisible = false;
    }



    private List<PackageGroup> GetGameResourcePackageGroups(GamePackageVersion gameResource)
    {
        var list = new List<PackageGroup>();
        var fullPackageGroup = new PackageGroup
        {
            Name = Lang.GameResourcePage_FullPackages,
            Items = new List<PackageItem>()
        };
        foreach (var item in gameResource.Major?.GamePackages ?? [])
        {
            fullPackageGroup.Items.Add(new PackageItem
            {
                FileName = UrlFileName.GetFromUrlPath(item.Url),
                Url = item.Url,
                Md5 = item.MD5,
                PackageSize = item.Size,
                DecompressSize = item.DecompressedSize,
            });
        }
        foreach (var item in gameResource.Major?.AudioPackages ?? [])
        {
            fullPackageGroup.Items.Add(new PackageItem
            {
                FileName = UrlFileName.GetFromUrlPath(item.Url),
                Url = item.Url,
                Md5 = item.MD5,
                PackageSize = item.Size,
                DecompressSize = item.DecompressedSize,
            });
        }
        list.Add(fullPackageGroup);

        foreach (var patch in gameResource.Patches ?? [])
        {
            var diffPackageGroup = new PackageGroup
            {
                Name = $"{Lang.GameResourcePage_DiffPackages}  {patch.Version}",
                Items = new List<PackageItem>()
            };
            foreach (var item in patch.GamePackages ?? [])
            {
                diffPackageGroup.Items.Add(new PackageItem
                {
                    FileName = UrlFileName.GetFromUrlPath(item.Url),
                    Url = item.Url,
                    Md5 = item.MD5,
                    PackageSize = item.Size,
                    DecompressSize = item.DecompressedSize,
                });
            }
            foreach (var item in patch.AudioPackages ?? [])
            {
                diffPackageGroup.Items.Add(new PackageItem
                {
                    FileName = UrlFileName.GetFromUrlPath(item.Url),
                    Url = item.Url,
                    Md5 = item.MD5,
                    PackageSize = item.Size,
                    DecompressSize = item.DecompressedSize,
                });
            }
            list.Add(diffPackageGroup);
        }
        return list;
    }


    private async void Button_CopyUrl_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        try
        {
            if (sender is Button button)
            {
                if (button.DataContext is PackageGroup group)
                {
                    if (group.Items is not null)
                    {
                        var sb = new StringBuilder();
                        foreach (var item in group.Items)
                        {
                            if (!string.IsNullOrEmpty(item.Url))
                            {
                                sb.AppendLine(item.Url);
                            }
                        }
                        string url = sb.ToString().TrimEnd();
                        if (!string.IsNullOrWhiteSpace(url))
                        {
                            ClipboardHelper.SetText(url);
                            await CopySuccessAsync(button);
                        }
                    }
                }
                if (button.DataContext is PackageItem package)
                {
                    if (!string.IsNullOrEmpty(package.Url))
                    {
                        ClipboardHelper.SetText(package.Url);
                        await CopySuccessAsync(button);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Copy url failed");
        }
    }



    private async Task CopySuccessAsync(Button button)
    {
        try
        {
            button.IsEnabled = false;
            if (button.Content is FontIcon icon)
            {
                // Accpet
                icon.Glyph = "\uF78C";
                await Task.Delay(1000);
            }
        }
        finally
        {
            button.IsEnabled = true;
            if (button.Content is FontIcon icon)
            {
                // Link
                icon.Glyph = "\uE71B";
            }
        }
    }




    public class PackageGroup
    {
        public string Name { get; set; }

        public List<PackageItem> Items { get; set; }
    }



    public class PackageItem
    {
        public string FileName { get; set; }

        public string Url { get; set; }

        public string Md5 { get; set; }

        public long PackageSize { get; set; }

        public long DecompressSize { get; set; }

        public string PackageSizeString => GetSizeString(PackageSize);

        public string DecompressSizeString => GetSizeString(DecompressSize);

        private string GetSizeString(long size)
        {
            const double KB = 1 << 10;
            const double MB = 1 << 20;
            const double GB = 1 << 30;
            if (size >= GB)
            {
                return $"{size / GB:F2} GB";
            }
            else if (size >= MB)
            {
                return $"{size / MB:F2} MB";
            }
            else
            {
                return $"{size / KB:F2} KB";
            }
        }
    }



    #endregion





    private void TextBlock_IsTextTrimmedChanged(TextBlock sender, IsTextTrimmedChangedEventArgs args)
    {
        if (sender.FontSize > 12)
        {
            sender.FontSize -= 1;
        }
    }


}
