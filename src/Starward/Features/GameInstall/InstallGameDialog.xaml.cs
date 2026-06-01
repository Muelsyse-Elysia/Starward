// 文件说明：InstallGameDialog 对话框的代码后置，负责弹窗数据绑定、确认/取消和校验逻辑。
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
using Starward.Features.GameLauncher;
using Starward.Features.HoYoPlay;
using Starward.Helpers;
using Starward.RPC.GameInstall;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;


namespace Starward.Features.GameInstall;

[INotifyPropertyChanged]
public sealed partial class InstallGameDialog : ContentDialog
{

    private const double GB = 1 << 30;


    private readonly ILogger<InstallGameDialog> _logger = AppConfig.GetLogger<InstallGameDialog>();

    private readonly HoYoPlayService _hoYoPlayService = AppConfig.GetService<HoYoPlayService>();

    private readonly HypergryphClient _hypergryphClient = AppConfig.GetService<HypergryphClient>();

    private readonly GameInstallService _gameInstallService = AppConfig.GetService<GameInstallService>();


    public InstallGameDialog()
    {
        this.InitializeComponent();
        this.Loaded += InstallGameDialog_Loaded;
        this.Unloaded += InstallGameDialog_Unloaded;
    }



    public GameId? CurrentGameId { get; set; }

    public GameBiz CurrentGameBiz { get; set; }

    private GameBiz GameBiz => CurrentGameBiz;

    private GameId? CurrentHoYoPlayGameId => CurrentGameId is not null
        && CurrentGameId.GameBiz == CurrentGameBiz
        && GameId.IsSupportedHoYoPlayGameId(CurrentGameId)
            ? CurrentGameId
            : GameId.FromGameBiz(CurrentGameBiz);



    private void InstallGameDialog_Loaded(object sender, RoutedEventArgs e)
    {
        if (!CurrentGameBiz.IsKnown() && CurrentGameId is not null)
        {
            CurrentGameBiz = CurrentGameId.GameBiz;
        }
        if (!GameLauncherService.CanInstallGamePackage(GameBiz))
        {
            ErrorMessage = GameLauncherService.GetUnsupportedGameFeatureMessage(GameBiz);
            _logger.LogWarning("Package install is not verified for {GameBiz}.", GameBiz);
            Button_StartInstallation.IsEnabled = false;
            return;
        }
        SetDefaultInstallationPath();
        _ = GetGamePackageAsync();
    }



    private void InstallGameDialog_Unloaded(object sender, RoutedEventArgs e)
    {
        Segmented_SelectLanguage.SelectionChanged -= Segmented_SelectLanguage_SelectionChanged;
        Segmented_SelectLanguage.Items.Clear();
    }



    private void SetDefaultInstallationPath()
    {
        try
        {
            string? defaultFolder = AppConfig.DefaultGameInstallationPath;
            if (Directory.Exists(defaultFolder))
            {
                SetInstallationPath(Path.GetFullPath(Path.Combine(defaultFolder, GameBiz)));
                return;
            }
            string baseFolder = "";
            if (AppConfig.IsAppInRemovableStorage)
            {
                if (File.Exists(AppConfig.StarwardPortableLauncherExecutePath))
                {
                    baseFolder = Path.Combine(Path.GetDirectoryName(AppConfig.StarwardPortableLauncherExecutePath)!, "Games");
                }
                else
                {
                    baseFolder = Path.Combine(Path.GetDirectoryName(AppConfig.StarwardExecutePath)!, "Games");
                }
            }
            else
            {
                string? defaultPath = AppConfig.DefaultGameInstallationPath;
                if (Directory.Exists(defaultPath))
                {
                    baseFolder = defaultPath;
                }
                else
                {
                    baseFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Starward/Games");
                }
            }
            string target = Path.Combine(baseFolder, GameBiz);
            if (Path.IsPathFullyQualified(target))
            {
                SetInstallationPath(Path.GetFullPath(target));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Set default install path.");
        }
    }



    private async Task GetGamePackageAsync()
    {
        try
        {
            if (!GameLauncherService.CanInstallGamePackage(GameBiz))
            {
                ErrorMessage = GameLauncherService.GetUnsupportedGameFeatureMessage(GameBiz);
                _logger.LogWarning("Package install is not verified for {GameBiz}.", GameBiz);
                Button_StartInstallation.IsEnabled = false;
                return;
            }
            if (HypergryphGameId.FromGameBiz(GameBiz) is HypergryphGameId hypergryphGameId)
            {
                if (!HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.PackageMetadata))
                {
                    ErrorMessage = GameLauncherService.GetUnsupportedGameFeatureMessage(GameBiz);
                    _logger.LogWarning("Hypergryph package metadata is not verified for {GameBiz}.", GameBiz);
                    Button_StartInstallation.IsEnabled = false;
                    return;
                }
                HypergryphLatestGameInfo latest = await _hypergryphClient.GetLatestGameAsync(hypergryphGameId);
                _gamePackage = HypergryphGamePackageConverter.ToGamePackage(latest, HypergryphGamePackageConverter.CreateGameId(hypergryphGameId));
                ComputePackageSize();
                CheckCanStartInstallation();
                return;
            }

            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is null)
            {
                ErrorMessage = GameLauncherService.GetUnsupportedGameFeatureMessage(GameBiz);
                _logger.LogWarning("CurrentGameId is null and package metadata is not verified for {GameBiz}.", GameBiz);
                Button_StartInstallation.IsEnabled = false;
                return;
            }

            GameConfig? config = await _hoYoPlayService.GetGameConfigAsync(gameId);
            if (config is null)
            {
                _logger.LogWarning("GameConfig of ({GameBiz}) is null.", gameId.GameBiz);
                this.Hide();
                return;
            }
            if (!string.IsNullOrWhiteSpace(config.AudioPackageScanDir))
            {
                _needAudioPackage = true;
                Segmented_SelectLanguage.Visibility = Visibility.Visible;
                SetDefaultAudioPackage();
            }
            if (GameFeatureConfig.FromGameId(gameId).SupportHardLink)
            {
                StackPanel_HardLink.Visibility = Visibility.Visible;
            }
            if (config.DefaultDownloadMode is DownloadMode.DOWNLOAD_MODE_CHUNK)
            {
                var branch = await _hoYoPlayService.GetGameBranchAsync(gameId);
                if (branch is not null)
                {
                    _gameSophonChunkBuild = await _hoYoPlayService.GetGameSophonChunkBuildAsync(branch, branch.Main);
                }
            }
            if (_gameSophonChunkBuild is null)
            {
                _gamePackage = await _hoYoPlayService.GetGamePackageAsync(gameId);
            }
            ComputePackageSize();
            CheckCanStartInstallation();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get game package.");
        }
    }



    private void SetDefaultAudioPackage()
    {
        if (_needAudioPackage)
        {
            Segmented_SelectLanguage.SelectedIndex = CultureInfo.CurrentUICulture.Name[..2] switch
            {
                "zh" => 0,
                "en" => 1,
                "ja" => 2,
                "ko" => 3,
                _ => 2,
            };
        }
    }



    private bool _needAudioPackage;


    private AudioLanguage _audioLanguage;


    private GamePackage? _gamePackage;


    private GameSophonChunkBuild? _gameSophonChunkBuild;


    private string _selectPath;


    public string InstallationPath { get; set => SetProperty(ref field, value); }


    public string? ErrorMessage { get; set => SetProperty(ref field, value); }


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnzipSpaceText))]
    public partial long UnzipSpaceBytes { get; set; }

    public string UnzipSpaceText => UnzipSpaceBytes == 0 ? "..." : $"{UnzipSpaceBytes / GB:F2} GB";


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailableSpaceText))]
    public partial long AvailableSpaceBytes { get; set; }

    public string AvailableSpaceText => AvailableSpaceBytes == 0 ? "..." : $"{AvailableSpaceBytes / GB:F2} GB";


    [ObservableProperty]
    public partial bool AutomaticallyCreateSubfolderForInstall { get; set; } = AppConfig.AutomaticallyCreateSubfolderForInstall;
    partial void OnAutomaticallyCreateSubfolderForInstallChanged(bool value)
    {
        AppConfig.AutomaticallyCreateSubfolderForInstall = value;
        if (!string.IsNullOrWhiteSpace(_selectPath))
        {
            if (value)
            {
                SetInstallationPath(Path.Combine(_selectPath, GameBiz));
            }
            else
            {
                SetInstallationPath(_selectPath);
            }
        }
    }



    private void ComputePackageSize()
    {
        try
        {
            long size = 0;
            List<string?> langs = Segmented_SelectLanguage.SelectedItems.Cast<SegmentedItem>().Select(x => x.Tag as string).ToList();
            if (_gamePackage is not null)
            {
                size += _gamePackage.Main.Major!.GamePackages.Sum(x => x.DecompressedSize);
                foreach (string? lang in langs)
                {
                    if (_gamePackage.Main.Major.AudioPackages.FirstOrDefault(x => x.Language == lang) is GamePackageFile gamePackageFile)
                    {
                        size += gamePackageFile.DecompressedSize;
                    }
                }
            }
            else if (_gameSophonChunkBuild is not null)
            {
                foreach (GameSophonChunkManifest manifest in _gameSophonChunkBuild.Manifests)
                {
                    if (manifest.MatchingField.Length is 5 or 10 && manifest.MatchingField.Contains('-'))
                    {
                        // 跳过语音包 zh-cn or mini-zh-cn
                        continue;
                    }
                    size += manifest.Stats.UncompressedSize;
                }
                foreach (string? lang in langs)
                {
                    if (_gameSophonChunkBuild.Manifests.FirstOrDefault(x => x.MatchingField == lang) is GameSophonChunkManifest audioManifest)
                    {
                        size += audioManifest.Stats.UncompressedSize;
                    }
                }
            }
            UnzipSpaceBytes = size;
            if (AvailableSpaceBytes > 0 && UnzipSpaceBytes > AvailableSpaceBytes)
            {
                TextBlock_AvailableSpace.Foreground = App.Current.Resources["SystemFillColorCautionBrush"] as Brush;
            }
            else
            {
                TextBlock_AvailableSpace.Foreground = App.Current.Resources["TextFillColorSecondaryBrush"] as Brush;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Compute package size.");
        }
    }



    private void CheckCanStartInstallation()
    {
        try
        {
            ErrorMessage = null;
            Button_StartInstallation.IsEnabled = false;
            if (_gamePackage is not null || _gameSophonChunkBuild is not null)
            {
                if (DriveHelper.GetDriveType(InstallationPath) is DriveType.Network && !new Uri(InstallationPath).IsUnc)
                {
                    ErrorMessage = Lang.InstallGameDialog_MappedNetworkDrivesAreNotSupportedPleaseUseANetworkSharePathStartingWithDoubleBackslashes;
                }
                else if (Path.GetPathRoot(InstallationPath) == InstallationPath)
                {
                    ErrorMessage = Lang.LauncherPage_PleaseDoNotSelectTheRootDirectoryOfADrive;
                }
                else if (Path.IsPathFullyQualified(InstallationPath))
                {
                    if (!(_needAudioPackage ^ Segmented_SelectLanguage.SelectedItems.Count > 0))
                    {
                        Button_StartInstallation.IsEnabled = true;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Check can start installation.");
        }
    }



    [RelayCommand]
    private async Task ChangeInstallationPathAsync()
    {
        try
        {
            string? path = await FileDialogHelper.PickFolderAsync(this.XamlRoot);
            if (Directory.Exists(path))
            {
                _selectPath = path;
                if (AutomaticallyCreateSubfolderForInstall)
                {
                    path = Path.Combine(path, GameBiz);
                }
                SetInstallationPath(path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change installation path.");
        }
    }



    private void SetInstallationPath(string path)
    {
        try
        {
            TextBlock_InstallationPath.FontSize = 14;
            InstallationPath = path;
            AvailableSpaceBytes = DriveHelper.GetDriveAvailableSpace(path);
            CheckCanStartInstallation();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Set installation path.");
        }
    }



    private void Segmented_SelectLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _audioLanguage = AudioLanguage.None;
        foreach (SegmentedItem item in Segmented_SelectLanguage.SelectedItems.Cast<SegmentedItem>())
        {
            if (item.Tag is string lang)
            {
                _audioLanguage |= lang switch
                {
                    "zh-cn" => AudioLanguage.Chinese,
                    "en-us" => AudioLanguage.English,
                    "ja-jp" => AudioLanguage.Japanese,
                    "ko-kr" => AudioLanguage.Korean,
                    _ => AudioLanguage.None,
                };
            }
        }

        ComputePackageSize();
        CheckCanStartInstallation();
    }



    [RelayCommand]
    private async Task StartInstallationAsync()
    {
        try
        {
            if (!GameLauncherService.CanInstallGamePackage(GameBiz))
            {
                ErrorMessage = GameLauncherService.GetUnsupportedGameFeatureMessage(GameBiz);
                Button_StartInstallation.IsEnabled = false;
                return;
            }
            Button_StartInstallation.IsEnabled = false;
            GameId? gameId = CurrentHoYoPlayGameId;
            GameInstallContext? task = gameId is not null
                ? await _gameInstallService.StartInstallAsync(gameId, InstallationPath, _audioLanguage)
                : await _gameInstallService.StartInstallAsync(GameBiz, InstallationPath, _audioLanguage);
            if (task is not null && task.State is not GameInstallState.Stop and not GameInstallState.Error)
            {
                GameLauncherService.ChangeGameInstallPath(GameBiz, InstallationPath);
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(task));
                if (_selectPath is not null && InstallationPath.EndsWith(GameBiz))
                {
                    AppConfig.DefaultGameInstallationPath = _selectPath;
                }
                Close();
            }

        }
        catch (Exception ex)
        {
            CheckCanStartInstallation();
            ErrorMessage = ex.Message;
            _logger.LogError(ex, "Start installation.");
        }
    }




    [RelayCommand]
    private void Close()
    {
        this.Hide();
    }



    private void TextBlock_IsTextTrimmedChanged(TextBlock sender, IsTextTrimmedChangedEventArgs args)
    {
        if (sender.FontSize > 12)
        {
            sender.FontSize--;
        }
    }



}
