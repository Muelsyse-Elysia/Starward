// 文件说明：GameAuthLoginButton XAML 控件的代码后置，负责交互事件和绑定状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core.HoYoPlay;
using Starward.Features;
using System;
using System.Threading.Tasks;


namespace Starward.Features.GameLauncher;

[INotifyPropertyChanged]
public sealed partial class GameAuthLoginButton : UserControl
{

    private readonly ILogger<GameAuthLoginButton> _logger = AppConfig.GetLogger<GameAuthLoginButton>();


    private readonly GameAuthLoginService _gameAuthLoginService = AppConfig.GetService<GameAuthLoginService>();


    public GameAuthLoginButton()
    {
        this.InitializeComponent();
        this.Visibility = Visibility.Collapsed;
    }



    public GameId? CurrentGameId
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && !IsGameAuthLoginSupported)
            {
                ClearGameAuthLoginState();
            }
        }
    }


    private bool IsGameAuthLoginSupported => CurrentGameId is not null
        && GameId.IsSupportedHoYoPlayGameId(CurrentGameId)
        && CurrentGameId.GameBiz.Server is "cn"
        && GameFeatureConfig.FromGameId(CurrentGameId).SupportGameAccountSwitcher;


    public long? HyperionAid { get; set => SetProperty(ref field, value); }


    public string? ErrorMessage { get; set => SetProperty(ref field, value); }



    [ObservableProperty]
    public partial bool EnableLoginAuthTicket { get; set; } = AppConfig.EnableLoginAuthTicket ?? false;
    partial void OnEnableLoginAuthTicketChanged(bool value)
    {
        AppConfig.EnableLoginAuthTicket = value;
        AppConfig.SaveConfiguration();
    }


    private void Button_GameAuthLogin_Loaded(object sender, RoutedEventArgs e)
    {
        InitializeGameAuthLoginCommand.Execute(null);
    }


    private void ClearGameAuthLoginState()
    {
        HyperionAid = null;
        ErrorMessage = null;
        this.Visibility = Visibility.Collapsed;
    }



    [RelayCommand]
    private async Task InitializeGameAuthLoginAsync()
    {
        try
        {
            GameId? currentGameId = CurrentGameId;
            if (!IsGameAuthLoginSupported)
            {
                ClearGameAuthLoginState();
                return;
            }
            if (string.IsNullOrWhiteSpace(AppConfig.stoken) || string.IsNullOrWhiteSpace(AppConfig.mid))
            {
                ClearGameAuthLoginState();
                return;
            }
            this.Visibility = Visibility.Visible;
            ErrorMessage = null;
            HyperionAid = await _gameAuthLoginService.GetHyperionAidAsync(currentGameId!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "InitializeGameAuthLogin");
            ErrorMessage = ex.Message;
        }
    }


}
