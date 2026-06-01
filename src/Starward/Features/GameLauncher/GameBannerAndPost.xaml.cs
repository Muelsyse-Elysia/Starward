// 文件说明：GameBannerAndPost XAML 控件的代码后置，负责交互事件和绑定状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Features.HoYoPlay;
using Starward.Features.ViewHost;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vanara.PInvoke;
using Windows.System;


namespace Starward.Features.GameLauncher;

[INotifyPropertyChanged]
public sealed partial class GameBannerAndPost : UserControl
{


    private Microsoft.UI.Dispatching.DispatcherQueueTimer _bannerTimer;


    private readonly ILogger<GameBannerAndPost> _logger = AppConfig.GetLogger<GameBannerAndPost>();


    private readonly HoYoPlayService _hoYoPlayService = AppConfig.GetService<HoYoPlayService>();


    private readonly HypergryphLauncherContentService _hypergryphLauncherContentService = AppConfig.GetService<HypergryphLauncherContentService>();


    private readonly GameNoticeService _gameNoticeService = AppConfig.GetService<GameNoticeService>();


    public GameBiz CurrentGameBiz { get; set; }


    public GameId? CurrentGameId { get; set; }


    private GameId? CurrentHoYoPlayGameId => CurrentGameId is not null
        && CurrentGameId.GameBiz == CurrentGameBiz
        && GameId.IsSupportedHoYoPlayGameId(CurrentGameId)
            ? CurrentGameId
            : GameId.FromGameBiz(CurrentGameBiz);



    public GameBannerAndPost()
    {
        this.InitializeComponent();
        this.Loaded += GameBannerAndPost_Loaded;
        this.Unloaded += GameBannerAndPost_Unloaded;
        _bannerTimer = DispatcherQueue.CreateTimer();
        _bannerTimer.Interval = TimeSpan.FromSeconds(5);
        _bannerTimer.IsRepeating = true;
        _bannerTimer.Tick += _bannerTimer_Tick;
    }






    private async void GameBannerAndPost_Loaded(object sender, RoutedEventArgs e)
    {
        WeakReferenceMessenger.Default.Register<MainWindowStateChangedMessage>(this, OnMainWindowStateChanged);
        WeakReferenceMessenger.Default.Register<GameNoticeWindowClosedMessage>(this, OnGameNoticeWindowClosed);
        WeakReferenceMessenger.Default.Register<GameAnnouncementSettingChangedMessage>(this, OnGameAnnouncementSettingChanged);
        await UpdateGameContentAsync();
        await UpdateGameNoticeAlertAsync();
    }


    private void GameBannerAndPost_Unloaded(object sender, RoutedEventArgs e)
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _bannerTimer.Stop();
        _bannerTimer.Tick -= _bannerTimer_Tick;
        ClearGameContentState();
    }



    private void OnMainWindowStateChanged(object _, MainWindowStateChangedMessage message)
    {
        try
        {
            if (message.Activate)
            {
                StartBannerTimerIfNeeded();
            }
            else if (message.Hide || message.SessionLock)
            {
                _bannerTimer.Stop();
            }
        }
        catch { }
    }



    private async void OnGameNoticeWindowClosed(object _, GameNoticeWindowClosedMessage message)
    {
        User32.SetForegroundWindow(XamlRoot.GetWindowHandle());
        await UpdateGameNoticeAlertAsync();
    }



    private async void OnGameAnnouncementSettingChanged(object _, GameAnnouncementSettingChangedMessage message)
    {
        // 没有设置取消，网络不好时可能会造成状态异常，懒得写了
        if (AppConfig.EnableBannerAndPost)
        {
            await UpdateGameContentAsync();
            await UpdateGameNoticeAlertAsync();
        }
        else
        {
            ClearGameContentState();
        }
    }



    public List<GameBanner>? Banners { get; set => SetProperty(ref field, value); }





    public List<GamePostGroup>? PostGroups { get; set => SetProperty(ref field, value); }





    public bool HasPostGroups { get; set => SetProperty(ref field, value); }





    public double BannerAndPostHeight { get; set => SetProperty(ref field, value); } = 304;





    public GridLength PostRowHeight { get; set => SetProperty(ref field, value); } = new(124);





    public bool IsGameNoticesAlert { get; set => SetProperty(ref field, value); }




    public bool ShowBannerAndPost
    {
        get => this.Opacity == 1;
        set
        {
            if (value && Banners?.Count > 0)
            {
                StartBannerTimerIfNeeded();
                this.Opacity = 1;
                this.IsHitTestVisible = true;
            }
            else
            {
                _bannerTimer.Stop();
                this.Opacity = 0;
                this.IsHitTestVisible = false;
            }
        }
    }




    private async Task UpdateGameContentAsync()
    {
        try
        {
            if (!AppConfig.EnableBannerAndPost)
            {
                ClearGameContentState();
                return;
            }
            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is not null)
            {
                var content = await _hoYoPlayService.GetGameContentAsync(gameId);
                if (content is null)
                {
                    ClearGameContentState();
                    return;
                }
                Banners = content.Banners;
                PostGroups = GamePostGroup.FromGameContent(content);
            }
            else
            {
                GameLauncherFeedContent? content = await _hypergryphLauncherContentService.GetLauncherContentAsync(CurrentGameBiz);
                if (content is null)
                {
                    ClearGameContentState();
                    return;
                }
                Banners = content.Banners;
                PostGroups = content.PostGroups;
            }
            UpdatePostLayout();
            ShowBannerAndPost = true;
        }
        catch (Exception ex)
        {
            ClearGameContentState();
            _logger.LogError(ex, "Get game launcher content ({CurrentGameBiz}, {CurrentGameId})", CurrentGameBiz, CurrentGameId);
        }
    }


    private void ClearGameContentState()
    {
        Banners = null;
        PostGroups = null;
        IsGameNoticesAlert = false;
        UpdatePostLayout();
        ShowBannerAndPost = false;
        Button_InGameNotices.Visibility = Visibility.Collapsed;
    }




    private void UpdatePostLayout()
    {
        HasPostGroups = PostGroups?.Any(x => x.List?.Count > 0) is true;
        BannerAndPostHeight = HasPostGroups ? 304 : 176;
        PostRowHeight = HasPostGroups ? new GridLength(124) : new GridLength(0);
    }




    private void StartBannerTimerIfNeeded()
    {
        if (Banners?.Count > 1)
        {
            _bannerTimer.Start();
        }
    }




    private async Task UpdateGameNoticeAlertAsync()
    {
        try
        {
            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is null)
            {
                IsGameNoticesAlert = false;
                Button_InGameNotices.Visibility = HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow) && HasPostGroups
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                return;
            }
            if (GameFeatureConfig.FromGameId(gameId).InGameNoticesWindow)
            {
                Button_InGameNotices.Visibility = Visibility.Visible;
            }
            else
            {
                Button_InGameNotices.Visibility = Visibility.Collapsed;
                return;
            }
            if (AppConfig.DisableGameNoticeRedHot)
            {
                IsGameNoticesAlert = false;
            }
            else
            {
                IsGameNoticesAlert = await _gameNoticeService.IsNoticeAlertAsync(gameId.GameBiz);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get game launcher content ({CurrentGameId})", CurrentGameId);
        }
    }




    private void _bannerTimer_Tick(Microsoft.UI.Dispatching.DispatcherQueueTimer sender, object args)
    {
        try
        {
            if (Banners?.Count > 0)
            {
                FlipView_Banner.SelectedIndex = (FlipView_Banner.SelectedIndex + 1) % Banners.Count;
            }
        }
        catch { }
    }



    private async void Image_Banner_Tapped(object sender, TappedRoutedEventArgs e)
    {
        try
        {
            if (sender is FrameworkElement fe && fe.DataContext is GameBanner banner && Uri.TryCreate(banner.Image.Link, UriKind.Absolute, out Uri? uri))
            {
                if ((CurrentHoYoPlayGameId is not null && uri.Scheme is ("http" or "https"))
                    || HypergryphLauncherContentService.IsAllowedPublicNavigationUri(uri))
                {
                    await Launcher.LaunchUriAsync(uri);
                }
            }
        }
        catch { }
    }



    /// <summary>
    /// 隐藏 FilpView 中自动出现的翻页按键
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void FlipView_Banner_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var grid = VisualTreeHelper.GetChild(FlipView_Banner, 0);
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
                    }
                }
            }
        }
        catch { }
    }




    private void Grid_BannerContainer_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _bannerTimer.Stop();
        Border_PipsPager.Visibility = Visibility.Visible;
    }



    private void Grid_BannerContainer_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (ShowBannerAndPost)
        {
            StartBannerTimerIfNeeded();
        }
        Border_PipsPager.Visibility = Visibility.Collapsed;
    }






    [RelayCommand]
    private void OpenGameNoticeWindow()
    {
        try
        {
            GameId? gameId = CurrentHoYoPlayGameId;
            if (gameId is null)
            {
                if (HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow) && HasPostGroups)
                {
                    new ArknightsAnnouncementWindow(CurrentGameBiz)
                    {
                        ParentWindowHandle = (nint)this.XamlRoot.ContentIslandEnvironment.AppWindowId.Value
                    }.Activate();
                }
                return;
            }
            if (!GameFeatureConfig.FromGameId(gameId).InGameNoticesWindow)
            {
                return;
            }
            new GameNoticeWindow
            {
                CurrentGameBiz = gameId.GameBiz,
                ParentWindowHandle = (nint)this.XamlRoot.ContentIslandEnvironment.AppWindowId.Value
            }.Activate();
        }
        catch { }
    }





    public static string AddOne(int number)
    {
        return (number + 1).ToString();
    }




}
