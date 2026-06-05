using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.Skland;
using Starward.Features.GameLauncher;
using Starward.Features.ViewHost;
using Starward.Frameworks;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.Skland;

public sealed partial class SklandPage : PageBase
{
    private readonly ILogger<SklandPage> _logger = AppConfig.GetLogger<SklandPage>();

    private readonly SklandService _sklandService = AppConfig.GetService<SklandService>();

    private CancellationTokenSource? _loginCts;

    private CancellationTokenSource? _refreshCts;

    private SklandLoginResult? _currentResult;


    public SklandPage()
    {
        this.InitializeComponent();
        ProfessionOptions = ["全部职业", "先锋", "近卫", "狙击", "重装", "医疗", "辅助", "术师", "特种"];
        RarityOptions = ["全部星级", "6 星", "5 星", "4 星", "3 星", "2 星", "1 星"];
        SortOptions = ["练度排序", "星级排序", "名称排序"];
        SelectedProfession = ProfessionOptions[0];
        SelectedRarity = RarityOptions[0];
        SelectedSort = SortOptions[0];
        OverviewItems = [];
        CollectionStats = [];
        RealtimeStats = [];
        BuildingStats = [];
        GameDataSections = [];
        FilteredCharacters = [];
    }


    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        bool isSupported = IsSklandSupported(CurrentGameBiz);
        IsUnsupportedVisible = isSupported ? Visibility.Collapsed : Visibility.Visible;
        IsContentVisible = isSupported ? Visibility.Visible : Visibility.Collapsed;
        if (!isSupported)
        {
            WeakReferenceMessenger.Default.Send(new MainViewNavigateMessage(typeof(GameLauncherPage)));
        }
    }


    protected override void OnUnloaded()
    {
        _loginCts?.Cancel();
        _loginCts?.Dispose();
        _loginCts = null;
        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = null;
        _currentResult = null;
        FilteredCharacters.Clear();
        OverviewItems.Clear();
        CollectionStats.Clear();
        RealtimeStats.Clear();
        BuildingStats.Clear();
        GameDataSections.Clear();
    }


    public Visibility IsUnsupportedVisible { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;

    public Visibility IsContentVisible { get; set => SetProperty(ref field, value); } = Visibility.Visible;

    public Visibility IsLoginPanelVisible { get; set => SetProperty(ref field, value); } = Visibility.Visible;

    public Visibility IsDataSectionVisible { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;

    public bool IsDataLoaded { get; set => SetProperty(ref field, value); }

    public string OverviewName { get; set => SetProperty(ref field, value); } = "未登录";

    public string OverviewLevel { get; set => SetProperty(ref field, value); } = "";

    public string OverviewLevelNumber { get; set => SetProperty(ref field, value); } = "-";

    public string RegisterDateText { get; set => SetProperty(ref field, value); } = "-";

    public string RegisterDateLabel { get; set => SetProperty(ref field, value); } = "入职日";

    public string OverviewSubtitle { get; set => SetProperty(ref field, value); } = "使用森空岛 App 扫码登录，凭据仅在本次页面会话中使用。";

    public string CollectionSectionTitle { get; set => SetProperty(ref field, value); } = "▪ 我的收藏进度";

    public string RealtimeSectionTitle { get; set => SetProperty(ref field, value); } = "▪ 实时数据";

    public string BuildingSectionTitle { get; set => SetProperty(ref field, value); } = "▪ 基建数据";

    public string CharacterSectionTitle { get; set => SetProperty(ref field, value); } = "▪ 我的干员";

    public string SearchPlaceholder { get; set => SetProperty(ref field, value); } = "搜索干员";

    public ObservableCollection<string> OverviewItems { get; set => SetProperty(ref field, value); }

    public ObservableCollection<SklandStatItem> CollectionStats { get; set => SetProperty(ref field, value); }

    public ObservableCollection<SklandStatItem> RealtimeStats { get; set => SetProperty(ref field, value); }

    public ObservableCollection<SklandStatItem> BuildingStats { get; set => SetProperty(ref field, value); }

    public ObservableCollection<SklandGameDataSection> GameDataSections { get; set => SetProperty(ref field, value); }

    public ObservableCollection<SklandCharacterView> FilteredCharacters { get; set => SetProperty(ref field, value); }

    public ObservableCollection<string> ProfessionOptions { get; }

    public ObservableCollection<string> RarityOptions { get; }

    public ObservableCollection<string> SortOptions { get; }

    [ObservableProperty]
    public partial string SelectedProfession { get; set; }
    partial void OnSelectedProfessionChanged(string value) => ApplyFilters();

    [ObservableProperty]
    public partial string SelectedRarity { get; set; }
    partial void OnSelectedRarityChanged(string value) => ApplyFilters();

    [ObservableProperty]
    public partial string SelectedSort { get; set; }
    partial void OnSelectedSortChanged(string value) => ApplyFilters();

    [ObservableProperty]
    public partial string? SearchText { get; set; }
    partial void OnSearchTextChanged(string? value) => ApplyFilters();


    [RelayCommand]
    private async Task LoginAsync()
    {
        if (!IsSklandSupported(CurrentGameBiz))
        {
            return;
        }
        _loginCts?.Cancel();
        _loginCts?.Dispose();
        _loginCts = new CancellationTokenSource();
        try
        {
            IsLoginPanelVisible = Visibility.Collapsed;
            OverviewName = "等待登录";
            OverviewLevel = "";
            OverviewSubtitle = "正在生成森空岛扫码登录二维码...";
            string scanUrl = await _sklandService.CreateLoginScanUrlAsync(_loginCts.Token);
            ContentDialog dialog = CreateLoginDialog(scanUrl, _loginCts);
            var progress = new Progress<string>(message => OverviewSubtitle = message);
            Task<SklandLoginResult> loginTask = _sklandService.CompleteLoginAsync(CurrentGameBiz, scanUrl, progress, _loginCts.Token);
            Task<ContentDialogResult> dialogTask = dialog.ShowAsync().AsTask();
            Task completed = await Task.WhenAny(loginTask, dialogTask);
            if (completed == loginTask)
            {
                try
                {
                    SklandLoginResult result = await loginTask;
                    ApplyResult(result);
                }
                finally
                {
                    dialog.Hide();
                }
            }
            else
            {
                _loginCts.Cancel();
                RestoreCurrentOrLoginState();
            }
        }
        catch (OperationCanceledException)
        {
            RestoreCurrentOrLoginState();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Skland login failed.");
            RestoreCurrentOrLoginState(GetUserMessage(ex));
        }
    }


    private static bool IsSklandSupported(GameBiz gameBiz)
    {
        return gameBiz.Value is GameBiz.arknights_cn or GameBiz.arknights_bilibili or GameBiz.endfield_cn or GameBiz.endfield_bilibili;
    }


    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (_currentResult is null)
        {
            return;
        }
        SklandLoginResult current = _currentResult;
        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        _refreshCts = cts;
        try
        {
            OverviewSubtitle = current.IsEndfield ? "正在刷新终末地角色资料..." : "正在刷新森空岛角色练度...";
            SklandLoginResult result = await _sklandService.RefreshPlayerInfoAsync(current, cts.Token);
            ApplyResult(result);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            if (ReferenceEquals(_refreshCts, cts) && _currentResult is not null)
            {
                ApplyResult(_currentResult);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Refresh Skland player info failed for uid {Uid}.", RedactUid(current.Uid));
            if (ReferenceEquals(_refreshCts, cts))
            {
                OverviewSubtitle = "刷新失败，请重新登录森空岛。";
            }
        }
        finally
        {
            if (ReferenceEquals(_refreshCts, cts))
            {
                _refreshCts = null;
            }
            cts.Dispose();
        }
    }


    private ContentDialog CreateLoginDialog(string scanUrl, CancellationTokenSource cts)
    {
        var qrImage = new Image
        {
            Width = 220,
            Height = 220,
            Source = SklandQrCode.CreateBitmap(scanUrl),
        };
        var textBlock = new TextBlock
        {
            Text = "请使用森空岛 App 扫码登录。二维码仅用于本次登录，请勿分享给他人。",
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 320,
        };
        var panel = new StackPanel
        {
            Spacing = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                textBlock,
                qrImage,
            },
        };
        var dialog = new ContentDialog
        {
            Title = "扫码登录森空岛",
            Content = panel,
            CloseButtonText = "取消",
            XamlRoot = XamlRoot,
        };
        dialog.Closed += (_, _) => cts.Cancel();
        return dialog;
    }


    private void ApplyResult(SklandLoginResult result)
    {
        _currentResult = result;
        IsDataLoaded = true;
        IsLoginPanelVisible = Visibility.Collapsed;
        IsDataSectionVisible = Visibility.Visible;
        OverviewName = result.Overview.Name;
        OverviewLevel = result.Overview.Level > 0 ? $"Lv.{result.Overview.Level}" : "";
        OverviewLevelNumber = result.Overview.Level > 0 ? result.Overview.Level.ToString() : "-";
        RegisterDateLabel = result.RegisterDateLabel;
        RegisterDateText = result.RegisterDateText;
        OverviewSubtitle = $"{(result.IsEndfield ? "角色" : "UID")} {RedactUid(result.Overview.Uid)} · 最后更新 {result.Overview.UpdatedAt:HH:mm}";
        CollectionSectionTitle = result.CollectionSectionTitle;
        RealtimeSectionTitle = result.RealtimeSectionTitle;
        BuildingSectionTitle = result.BuildingSectionTitle;
        CharacterSectionTitle = result.CharacterSectionTitle;
        SearchPlaceholder = result.SearchPlaceholder;
        ReplaceItems(OverviewItems, result.OverviewItems);
        UpdateFilterOptions(result);
        ReplaceItems(CollectionStats, result.CollectionStats);
        ReplaceItems(RealtimeStats, result.RealtimeStats);
        ReplaceItems(BuildingStats, result.BuildingStats);
        ReplaceItems(GameDataSections, result.GameDataSections);
        ApplyFilters();
    }


    private void RestoreCurrentOrLoginState(string? message = null)
    {
        if (_currentResult is null)
        {
            ResetToLoginState(message);
            return;
        }
        ApplyResult(_currentResult);
        if (!string.IsNullOrWhiteSpace(message))
        {
            OverviewSubtitle = message;
        }
    }


    private void ResetToLoginState(string? message = null)
    {
        IsDataLoaded = false;
        IsLoginPanelVisible = Visibility.Visible;
        IsDataSectionVisible = Visibility.Collapsed;
        OverviewName = "未登录";
        OverviewLevel = "";
        OverviewLevelNumber = "-";
        RegisterDateText = "-";
        RegisterDateLabel = "入职日";
        CollectionSectionTitle = "▪ 我的收藏进度";
        RealtimeSectionTitle = "▪ 实时数据";
        BuildingSectionTitle = "▪ 基建数据";
        CharacterSectionTitle = "▪ 我的干员";
        SearchPlaceholder = "搜索干员";
        OverviewSubtitle = message ?? "使用森空岛 App 扫码登录，凭据仅在本次页面会话中使用。";
        OverviewItems.Clear();
        CollectionStats.Clear();
        RealtimeStats.Clear();
        BuildingStats.Clear();
        GameDataSections.Clear();
        FilteredCharacters.Clear();
        UpdateFilterOptions(null);
    }


    private static void ReplaceItems<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }


    private void UpdateFilterOptions(SklandLoginResult? result)
    {
        string selectedProfession = SelectedProfession;
        string selectedRarity = SelectedRarity;
        string selectedSort = SelectedSort;
        if (result?.IsEndfield is true)
        {
            ReplaceItems(ProfessionOptions, ["全部职业", .. result.Characters.Select(x => x.ProfessionText).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x, StringComparer.CurrentCulture)]);
            ReplaceItems(RarityOptions, ["全部星级", .. result.Characters.Select(x => x.Rarity + 1).Where(x => x > 0).Distinct().OrderByDescending(x => x).Select(x => $"{x} 星")]);
            ReplaceItems(SortOptions, ["练度排序", "星级排序", "名称排序"]);
        }
        else
        {
            ReplaceItems(ProfessionOptions, ["全部职业", "先锋", "近卫", "狙击", "重装", "医疗", "辅助", "术师", "特种"]);
            ReplaceItems(RarityOptions, ["全部星级", "6 星", "5 星", "4 星", "3 星", "2 星", "1 星"]);
            ReplaceItems(SortOptions, ["练度排序", "星级排序", "名称排序"]);
        }
        SelectedProfession = ProfessionOptions.Contains(selectedProfession) ? selectedProfession : ProfessionOptions[0];
        SelectedRarity = RarityOptions.Contains(selectedRarity) ? selectedRarity : RarityOptions[0];
        SelectedSort = SortOptions.Contains(selectedSort) ? selectedSort : SortOptions[0];
    }


    private void ApplyFilters()
    {
        if (_currentResult is null)
        {
            return;
        }
        IEnumerable<SklandCharacterView> query = _currentResult.Characters;
        if (!string.IsNullOrWhiteSpace(SelectedProfession) && SelectedProfession != "全部职业")
        {
            query = query.Where(x => x.ProfessionText == SelectedProfession);
        }
        if (!string.IsNullOrWhiteSpace(SelectedRarity) && SelectedRarity != "全部星级" && int.TryParse(SelectedRarity.Split(' ')[0], out int rarity))
        {
            query = query.Where(x => x.Rarity + 1 == rarity);
        }
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            query = query.Where(x => x.Name.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase)
                                  || x.ProfessionText.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase)
                                  || x.PropertyText.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase));
        }
        query = SelectedSort switch
        {
            "星级排序" => query.OrderByDescending(x => x.Rarity).ThenBy(x => x.Name, StringComparer.CurrentCulture),
            "名称排序" => query.OrderBy(x => x.Name, StringComparer.CurrentCulture),
            _ => query.OrderByDescending(x => x.EvolvePhase)
                      .ThenByDescending(x => x.Level)
                      .ThenByDescending(x => x.Rarity)
                      .ThenByDescending(x => x.SpecializeTotal)
                      .ThenByDescending(x => x.MainSkillLevel)
                      .ThenByDescending(x => x.PotentialRank)
                      .ThenByDescending(x => x.FavorPercent)
                      .ThenBy(x => x.Name, StringComparer.CurrentCulture),
        };
        FilteredCharacters.Clear();
        foreach (var item in query)
        {
            FilteredCharacters.Add(item);
        }
    }


    private async void GridView_Characters_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not SklandCharacterView character)
        {
            return;
        }
        var dialog = new ContentDialog
        {
            Title = character.Name,
            Content = new TextBlock
            {
                Text = character.DetailText,
                TextWrapping = TextWrapping.Wrap,
                MinWidth = 320,
            },
            CloseButtonText = "关闭",
            XamlRoot = XamlRoot,
        };
        await dialog.ShowAsync();
    }


    private static string GetUserMessage(Exception exception)
    {
        return exception.Message switch
        {
            "森空岛账号未绑定终末地角色。" => exception.Message,
            "终末地角色信息不完整，请在森空岛 App 中确认绑定后重试。" => exception.Message,
            _ => "森空岛登录失败，请稍后重试。",
        };
    }


    private static string RedactUid(string? uid)
    {
        if (string.IsNullOrWhiteSpace(uid))
        {
            return "-";
        }
        return uid.Length <= 4 ? "****" : $"{uid[..2]}***{uid[^2..]}";
    }
}
