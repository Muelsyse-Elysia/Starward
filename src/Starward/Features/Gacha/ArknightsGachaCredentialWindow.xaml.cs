// 文件说明：ArknightsGachaCredentialWindow 窗口的代码后置，负责窗口生命周期、事件处理和交互逻辑。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;
using Starward.Core;
using Starward.Core.Gacha.Arknights;
using Starward.Frameworks;
using Starward.Language;
using System;
using System.Web;


namespace Starward.Features.Gacha;

public sealed partial class ArknightsGachaCredentialWindow : WindowEx
{

    private const string AccountCenterUrl = "https://ak.hypergryph.com/user/headhunting";


    private readonly ILogger<ArknightsGachaCredentialWindow> _logger = AppConfig.GetLogger<ArknightsGachaCredentialWindow>();


    public event EventHandler<ArknightsGachaCredentials>? CredentialsCaptured;

    public GameBiz GameBiz { get; }


    public ArknightsGachaCredentialWindow() : this(GameBiz.arknights_cn)
    {
    }


    public ArknightsGachaCredentialWindow(GameBiz gameBiz)
    {
        GameBiz = gameBiz;
        this.InitializeComponent();
        Closed += ArknightsGachaCredentialWindow_Closed;
        AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
        if (ShouldAppsUseDarkMode())
        {
            RootGrid.RequestedTheme = ElementTheme.Dark;
        }
        else
        {
            RootGrid.RequestedTheme = ElementTheme.Light;
        }
        AdaptTitleBarButtonColorToActuallTheme();
    }


    private void ArknightsGachaCredentialWindow_Closed(object sender, WindowEventArgs args)
    {
        try
        {
            if (webview.CoreWebView2 is not null)
            {
                webview.CoreWebView2.WebResourceRequested -= CoreWebView2_WebResourceRequested;
            }
        }
        catch { }
    }


    private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await webview.EnsureCoreWebView2Async();
            webview.CoreWebView2.Profile.PreferredColorScheme = ShouldAppsUseDarkMode()
                ? CoreWebView2PreferredColorScheme.Dark
                : CoreWebView2PreferredColorScheme.Light;
            if (!ArknightsGachaService.SupportsAccountCenterSync(GameBiz))
            {
                TextBlock_Status.Text = Lang.ArknightsGachaCredentialWindow_OnlineSyncNotVerified;
                ProgressRing_Capturing.IsActive = false;
                return;
            }
            webview.CoreWebView2.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            webview.CoreWebView2.WebResourceRequested += CoreWebView2_WebResourceRequested;
            webview.CoreWebView2.Navigate(AccountCenterUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize Arknights account center webview");
            TextBlock_Status.Text = ex.Message;
            ProgressRing_Capturing.IsActive = false;
        }
    }


    private void CoreWebView2_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)
    {
        try
        {
            if (!TryGetCredentials(args, GameBiz, out var credentials))
            {
                return;
            }

            sender.WebResourceRequested -= CoreWebView2_WebResourceRequested;
            DispatcherQueue.TryEnqueue(() =>
            {
                TextBlock_Status.Text = string.Format(Lang.ArknightsGachaCredentialWindow_CapturedUid, credentials.Uid);
                ProgressRing_Capturing.IsActive = false;
                CredentialsCaptured?.Invoke(this, credentials);
                Close();
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Capture Arknights gacha credentials from webview request");
        }
    }


    private static bool TryGetCredentials(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out ArknightsGachaCredentials credentials)
    {
        credentials = null!;
        if (!ArknightsGachaService.SupportsAccountCenterSync(gameBiz))
        {
            return false;
        }
        if (!Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out var uri))
        {
            return false;
        }
        if (!IsGachaInquiryApi(uri))
        {
            return false;
        }

        var query = HttpUtility.ParseQueryString(uri.Query);
        if (!long.TryParse(query["uid"], out long uid) || uid <= 0)
        {
            return false;
        }

        string? accountToken = GetHeader(args.Request.Headers, "x-account-token");
        string? roleToken = GetHeader(args.Request.Headers, "x-role-token");
        string? cookie = GetHeader(args.Request.Headers, "Cookie");
        if (string.IsNullOrWhiteSpace(accountToken) || string.IsNullOrWhiteSpace(roleToken))
        {
            return false;
        }

        credentials = new ArknightsGachaCredentials
        {
            GameBiz = gameBiz,
            Uid = uid,
            AccountToken = accountToken,
            RoleToken = roleToken,
            Cookie = cookie,
        };
        return true;
    }


    private static bool IsGachaInquiryApi(Uri uri)
    {
        return string.Equals(uri.Host, "ak.hypergryph.com", StringComparison.OrdinalIgnoreCase)
            && (uri.AbsolutePath.EndsWith("/api/inquiry/gacha/cate", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.EndsWith("/api/inquiry/gacha/history", StringComparison.OrdinalIgnoreCase));
    }


    private static string? GetHeader(CoreWebView2HttpRequestHeaders headers, string name)
    {
        try
        {
            return headers.Contains(name) ? headers.GetHeader(name) : null;
        }
        catch
        {
            return null;
        }
    }


}
