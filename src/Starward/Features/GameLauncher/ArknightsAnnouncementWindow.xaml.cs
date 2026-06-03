// 文件说明：明日方舟游戏内公告 WebView 窗口，提供 Starward 内嵌入口。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Starward.Core;
using Starward.Core.Gacha.Arknights;
using Starward.Core.Hypergryph;
using Starward.Features.Gacha;
using Starward.Frameworks;
using Starward.Helpers;
using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Web;
using Vanara.PInvoke;
using Windows.Graphics;
using Windows.System;

namespace Starward.Features.GameLauncher;

public sealed partial class ArknightsAnnouncementWindow : WindowEx
{

    private static readonly Uri ArknightsWindowsAnnouncementCenterUri = new("https://ak-webview.hypergryph.com/gameBulletin?target=Windows");


    private const string EndfieldAnnouncementCenterBaseUrl = "https://ef-webview.hypergryph.com/page/gate_bulletin";


    private static readonly TimeSpan EndfieldSilentCredentialCaptureTimeout = TimeSpan.FromSeconds(5);


    private static readonly TimeSpan EndfieldInteractiveCredentialCaptureTimeout = TimeSpan.FromMinutes(2);


    private readonly ILogger<ArknightsAnnouncementWindow> _logger = AppConfig.GetLogger<ArknightsAnnouncementWindow>();


    private readonly ArknightsGachaClient _gachaClient = AppConfig.GetService<ArknightsGachaClient>();


    private readonly GameBiz _gameBiz;


    private bool _cancelledNavigation;


    private bool _isClosed;


    private bool _isEndfieldCredentialCapturing;


    private Exception? _announcementWebViewInitializationException;


    private TaskCompletionSource<EndfieldGachaCredentials>? _endfieldCredentialCompletion;


    public nint ParentWindowHandle { get; set; }


    public ArknightsAnnouncementWindow() : this(GameBiz.arknights_cn)
    {

    }


    public ArknightsAnnouncementWindow(GameBiz gameBiz)
    {
        _gameBiz = gameBiz;
        EnsureSupportedAnnouncementWindow(gameBiz);
        this.InitializeComponent();
        SystemBackdrop = new TransparentBackdrop();
        InitializeWindow();
        Closed += ArknightsAnnouncementWindow_Closed;
    }



    private void InitializeWindow()
    {
        try
        {
            Title = "Starward";
            AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
            AppWindow.TitleBar.IconShowOptions = IconShowOptions.ShowIconAndSystemMenu;
            AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            AppWindow.TitleBar.SetDragRectangles([new RectInt32(0, 0, 0, 0)]);
            AdaptTitleBarButtonColorToActuallTheme();
            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsMaximizable = false;
                presenter.IsResizable = false;
                presenter.SetBorderAndTitleBar(false, false);
            }
            User32.SetWindowLong(WindowHandle, User32.WindowLongFlags.GWL_STYLE, User32.GetWindowLong(WindowHandle, User32.WindowLongFlags.GWL_STYLE) & ~(nint)User32.WindowStyles.WS_DLGFRAME);
        }
        catch { }
    }



    public new void Activate()
    {
        try
        {
            AppWindow? appWindow = AppWindow.GetFromWindowId(new WindowId((ulong)ParentWindowHandle));
            if (appWindow is null)
            {
                Close();
                return;
            }
            var pos = appWindow.Position;
            var size = appWindow.Size;
            int edge = (int)(8 * UIScale);
            AppWindow.MoveAndResize(new RectInt32(pos.X + edge, pos.Y, size.Width - 2 * edge, size.Height - edge));
            User32.SetWindowLong(WindowHandle, User32.WindowLongFlags.GWL_HWNDPARENT, ParentWindowHandle);
        }
        catch { }
        base.Activate();
    }



    protected override nint InputSiteSubclassProc(HWND hWnd, uint uMsg, nint wParam, nint lParam, nuint uIdSubclass, nint dwRefData)
    {
        if (uMsg == (uint)User32.WindowMessage.WM_KEYDOWN)
        {
            var key = (VirtualKey)wParam;
            if (key == VirtualKey.Escape)
            {
                Close();
                return 0;
            }
        }
        return base.InputSiteSubclassProc(hWnd, uMsg, wParam, lParam, uIdSubclass, dwRefData);
    }



    private async void Grid_Loaded(object sender, RoutedEventArgs e)
    {
        if (ParentWindowHandle is 0)
        {
            Close();
            return;
        }

        Uri announcementCenterUri;
        try
        {
            announcementCenterUri = await GetAnnouncementCenterUriAsync();
        }
        catch (OperationCanceledException)
        {
            if (!_isClosed)
            {
                Close();
            }
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Create Hypergryph announcement center URL ({GameBiz}) failed.", _gameBiz);
            Close();
            return;
        }

        if (_isClosed)
        {
            return;
        }

        try
        {
            _announcementWebViewInitializationException = null;
            webview.CoreWebView2Initialized += WebView_CoreWebView2Initialized;
            try
            {
                await webview.EnsureCoreWebView2Async();
            }
            finally
            {
                webview.CoreWebView2Initialized -= WebView_CoreWebView2Initialized;
            }
            if (webview.CoreWebView2 is null)
            {
                throw new InvalidOperationException("Arknights announcement WebView2 was not initialized.", _announcementWebViewInitializationException);
            }
            webview.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
            await webview.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(ArknightsBridgeScript);
        }
        catch (Exception ex)
        {
            if (webview.CoreWebView2 is null)
            {
                LogAnnouncementWebView2InitializationDiagnostics(_announcementWebViewInitializationException ?? ex);
            }
            _logger.LogError(ex, "Initialize Arknights announcement WebView2 failed.");
            Close();
            return;
        }

        webview.CoreWebView2.ProcessFailed += (_, _) => Close();
        webview.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
        webview.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
        webview.CoreWebView2.NewWindowRequested += CoreWebView2_NewWindowRequested;
        webview.Source = announcementCenterUri;
    }


    private void WebView_CoreWebView2Initialized(WebView2 sender, CoreWebView2InitializedEventArgs args)
    {
        _announcementWebViewInitializationException = args.Exception;
    }


    private void LogAnnouncementWebView2InitializationDiagnostics(Exception? exception)
    {
        _logger.LogWarning(
            exception,
            "Arknights announcement WebView2 core stayed null. GameBiz: {GameBiz}; ProcessUserDataFolder: {ProcessUserDataFolder}; CredentialWebViewInitialized: {CredentialWebViewInitialized}",
            _gameBiz,
            Environment.GetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER"),
            credentialWebView.CoreWebView2 is not null);
    }



    private const string ArknightsBridgeScript =
        """
        (() => {
            const send = (message) => {
                try {
                    chrome.webview.postMessage(message);
                } catch (_) {
                }
            };
            const getCallbackName = (callback) => callback && callback.split(".").pop();
            const removeCallback = (callback) => {
                const callbackName = getCallbackName(callback);
                if (callbackName && window.HgGameJsBridge && window.HgGameJsBridge.callback) {
                    delete window.HgGameJsBridge.callback[callbackName];
                }
            };

            window.HGSDK = window.HGSDK || {};
            window.HGSDK.postMessage = (message) => {
                let payload = {};
                try {
                    payload = typeof message === "string" ? JSON.parse(message) : message || {};
                } catch (_) {
                }

                if (payload.type === "close") {
                    send({ action: "close" });
                    return;
                }

                if (payload.type === "openUrl") {
                    const url = payload.data && (payload.data.url || payload.data.href || payload.data);
                    send({ action: "url", param: url });
                    return;
                }

                if (payload.type === "getToken" || payload.type === "getPlayerToken" || payload.type === "getPlayerInfo") {
                    removeCallback(payload.callback);
                    return;
                }

                removeCallback(payload.callback);
            };

            const isTopRightCloseClick = (event) => {
                const edge = 96;
                return event.clientX >= window.innerWidth - edge && event.clientY <= edge;
            };

            document.addEventListener("click", (event) => {
                if ((event.target && event.target.closest && event.target.closest(".tUP_0J")) || isTopRightCloseClick(event)) {
                    send({ action: "close" });
                }
            }, true);
        })();
        """;



    private void ArknightsAnnouncementWindow_Closed(object sender, WindowEventArgs args)
    {
        _isClosed = true;
        _endfieldCredentialCompletion?.TrySetCanceled();
        _endfieldCredentialCompletion = null;
        try
        {
            if (credentialWebView.CoreWebView2 is not null)
            {
                credentialWebView.CoreWebView2.WebResourceRequested -= CredentialWebView_WebResourceRequested;
                credentialWebView.CoreWebView2.WebMessageReceived -= CredentialWebView_WebMessageReceived;
            }
        }
        catch { }
    }



    private async void CoreWebView2_NavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs args)
    {
        if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out Uri? uri))
        {
            args.Cancel = true;
            return;
        }
        if (IsAllowedInternalUri(uri))
        {
            return;
        }
        args.Cancel = true;
        _cancelledNavigation = true;
        await LaunchExternalUriIfAllowedAsync(uri);
    }



    private void CoreWebView2_NavigationCompleted(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs args)
    {
        if (args.IsSuccess)
        {
            ShowAnnouncementWebView();
        }
        else if (_cancelledNavigation)
        {
            _cancelledNavigation = false;
        }
        else
        {
            _logger.LogWarning("Load Arknights announcement center ({GameBiz}) failed. Error: {ErrorStatus}", _gameBiz, args.WebErrorStatus);
            Close();
        }
    }



    private void ShowAnnouncementWebView()
    {
        LoadingOverlay.Visibility = Visibility.Collapsed;
        credentialWebView.Visibility = Visibility.Collapsed;
        webview.IsHitTestVisible = true;
        webview.Opacity = 1;
    }



    private async Task<Uri> GetAnnouncementCenterUriAsync()
    {
        return _gameBiz.Value switch
        {
            GameBiz.arknights_cn or GameBiz.arknights_bilibili => ArknightsWindowsAnnouncementCenterUri,
            GameBiz.endfield_cn or GameBiz.endfield_bilibili => await CreateEndfieldAnnouncementCenterUriAsync(),
            _ => throw new NotSupportedException($"Unsupported Hypergryph announcement GameBiz: {_gameBiz.Value}"),
        };
    }


    private async Task<Uri> CreateEndfieldAnnouncementCenterUriAsync()
    {
        EndfieldGachaCredentials credentials = await CaptureEndfieldCredentialsAsync();
        if (string.IsNullOrWhiteSpace(credentials.U8Token))
        {
            throw new InvalidOperationException("Endfield announcement U8 token is empty.");
        }
        HypergryphGameDescriptor descriptor = HypergryphGameRegistry.FromGameBiz(_gameBiz)
            ?? throw new NotSupportedException($"Unsupported Endfield announcement GameBiz: {_gameBiz.Value}");
        HypergryphLauncherIdentity identity = descriptor.LauncherIdentity
            ?? throw new NotSupportedException($"Endfield announcement identity is not verified for {_gameBiz.Value}.");

        var query = HttpUtility.ParseQueryString(string.Empty);
        query["platform"] = "Windows";
        query["u8_token"] = credentials.U8Token;
        query["channel"] = identity.Channel.ToString(System.Globalization.CultureInfo.InvariantCulture);
        query["lang"] = "zh-cn";
        query["subChannel"] = identity.SubChannel.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new Uri($"{EndfieldAnnouncementCenterBaseUrl}?{query}");
    }


    private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()
    {
        _endfieldCredentialCompletion = new TaskCompletionSource<EndfieldGachaCredentials>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await credentialWebView.EnsureCoreWebView2Async();
            CoreWebView2 coreWebView2 = credentialWebView.CoreWebView2
                ?? throw new InvalidOperationException("Endfield announcement credential WebView2 was not initialized.");
            coreWebView2.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            coreWebView2.WebResourceRequested += CredentialWebView_WebResourceRequested;
            coreWebView2.WebMessageReceived += CredentialWebView_WebMessageReceived;
            await coreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(ArknightsGachaCredentialWindow.GetEndfieldLoginCaptureScript(_gameBiz));
            coreWebView2.Navigate(ArknightsGachaCredentialWindow.GetInitialUrl(_gameBiz));

            Task completedTask = await Task.WhenAny(_endfieldCredentialCompletion.Task, Task.Delay(EndfieldSilentCredentialCaptureTimeout));
            if (!ReferenceEquals(completedTask, _endfieldCredentialCompletion.Task))
            {
                ShowEndfieldCredentialWebView();
                completedTask = await Task.WhenAny(_endfieldCredentialCompletion.Task, Task.Delay(EndfieldInteractiveCredentialCaptureTimeout));
                if (!ReferenceEquals(completedTask, _endfieldCredentialCompletion.Task))
                {
                    throw new TimeoutException("Endfield announcement credential capture timed out.");
                }
            }
            return await _endfieldCredentialCompletion.Task;
        }
        finally
        {
            HideEndfieldCredentialWebView();
            _endfieldCredentialCompletion = null;
            _isEndfieldCredentialCapturing = false;
            try
            {
                if (credentialWebView.CoreWebView2 is not null)
                {
                    credentialWebView.CoreWebView2.WebResourceRequested -= CredentialWebView_WebResourceRequested;
                    credentialWebView.CoreWebView2.WebMessageReceived -= CredentialWebView_WebMessageReceived;
                }
            }
            catch { }
        }
    }


    private void ShowEndfieldCredentialWebView()
    {
        LoadingOverlay.Visibility = Visibility.Collapsed;
        credentialWebView.Width = double.NaN;
        credentialWebView.Height = double.NaN;
        credentialWebView.HorizontalAlignment = HorizontalAlignment.Stretch;
        credentialWebView.VerticalAlignment = VerticalAlignment.Stretch;
        credentialWebView.IsHitTestVisible = true;
        credentialWebView.Opacity = 1;
        credentialWebView.Visibility = Visibility.Visible;
    }


    private void HideEndfieldCredentialWebView()
    {
        LoadingOverlay.Visibility = Visibility.Visible;
        credentialWebView.Visibility = Visibility.Collapsed;
        credentialWebView.Width = 1;
        credentialWebView.Height = 1;
        credentialWebView.HorizontalAlignment = HorizontalAlignment.Left;
        credentialWebView.VerticalAlignment = VerticalAlignment.Top;
        credentialWebView.IsHitTestVisible = false;
        credentialWebView.Opacity = 0;
    }


    private async void CredentialWebView_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)
    {
        try
        {
            if (_isEndfieldCredentialCapturing)
            {
                return;
            }
            if (ArknightsGachaCredentialWindow.TryGetEndfieldCredentials(args, _gameBiz, out EndfieldGachaCredentials endfieldCredentials))
            {
                CompleteEndfieldCredentialCapture(endfieldCredentials);
                return;
            }
            if (ArknightsGachaCredentialWindow.TryGetEndfieldOAuthToken(args, _gameBiz, out string oauthToken))
            {
                await CompleteEndfieldOAuthCredentialCaptureAsync(oauthToken);
            }
        }
        catch (Exception ex)
        {
            _isEndfieldCredentialCapturing = false;
            _logger.LogError(ex, "Capture Endfield announcement credentials from silent WebView request failed.");
            _endfieldCredentialCompletion?.TrySetException(ex);
        }
    }


    private async void CredentialWebView_WebMessageReceived(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        try
        {
            if (_isEndfieldCredentialCapturing)
            {
                return;
            }
            JsonNode? message = JsonNode.Parse(args.WebMessageAsJson);
            if (message?["action"]?.ToString() is not "endfield-login-token")
            {
                return;
            }
            string? loginToken = message["token"]?.ToString();
            if (string.IsNullOrWhiteSpace(loginToken))
            {
                return;
            }

            _isEndfieldCredentialCapturing = true;
            long preferredUid = AppConfig.GetArknightsGachaUid(_gameBiz);
            EndfieldGachaCredentials credentials = await _gachaClient.GetEndfieldGachaCredentialsFromLoginTokenAsync(_gameBiz, loginToken, preferredUid);
            CompleteEndfieldCredentialCapture(credentials);
        }
        catch (Exception ex)
        {
            _isEndfieldCredentialCapturing = false;
            _logger.LogError(ex, "Capture Endfield announcement credentials from silent WebView message failed.");
            _endfieldCredentialCompletion?.TrySetException(ex);
        }
    }


    private async Task CompleteEndfieldOAuthCredentialCaptureAsync(string oauthToken)
    {
        if (_isEndfieldCredentialCapturing)
        {
            return;
        }
        _isEndfieldCredentialCapturing = true;
        long preferredUid = AppConfig.GetArknightsGachaUid(_gameBiz);
        EndfieldGachaCredentials credentials = await _gachaClient.GetEndfieldGachaCredentialsFromOAuthTokenAsync(_gameBiz, oauthToken, preferredUid);
        CompleteEndfieldCredentialCapture(credentials);
    }


    private void CompleteEndfieldCredentialCapture(EndfieldGachaCredentials credentials)
    {
        _endfieldCredentialCompletion?.TrySetResult(credentials);
    }


    private static void EnsureSupportedAnnouncementWindow(GameBiz gameBiz)
    {
        if (!HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.AnnouncementWindow))
        {
            throw new NotSupportedException($"Hypergryph announcement window is not verified for {gameBiz.Value}.");
        }
    }



    private async void CoreWebView2_NewWindowRequested(CoreWebView2 sender, CoreWebView2NewWindowRequestedEventArgs args)
    {
        args.Handled = true;
        if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out Uri? uri))
        {
            return;
        }
        if (IsAllowedInternalUri(uri))
        {
            sender.Navigate(uri.ToString());
            return;
        }
        await LaunchExternalUriIfAllowedAsync(uri);
    }



    private async void CoreWebView2_WebMessageReceived(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        try
        {
            JsonNode? node = JsonNode.Parse(args.WebMessageAsJson);
            string? action = node?["action"]?.ToString();
            string? param = node?["param"]?.ToString();
            if (action is "close")
            {
                Close();
                return;
            }
            if (action is "url" && Uri.TryCreate(param, UriKind.Absolute, out Uri? uri))
            {
                await LaunchExternalUriIfAllowedAsync(uri);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Handle Arknights announcement WebView message failed.");
        }
    }



    private static bool IsAllowedInternalUri(Uri uri)
    {
        if (uri.Scheme is not "https")
        {
            return false;
        }
        if (string.Equals(uri.Host, "ak-webview.hypergryph.com", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath is "/" or "/gameBulletin" or "/analytics/collect"
                || uri.AbsolutePath.StartsWith("/api/game/bulletin", StringComparison.OrdinalIgnoreCase);
        }
        if (string.Equals(uri.Host, "ef-webview.hypergryph.com", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath is "/page/gate_bulletin" or "/analytics/collect";
        }
        if (string.Equals(uri.Host, "game-hub.hypergryph.com", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath.StartsWith("/bulletin/", StringComparison.OrdinalIgnoreCase);
        }
        if (string.Equals(uri.Host, "web.hycdn.cn", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath.StartsWith("/arknights/webview/", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.StartsWith("/announce/images/", StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }


    private static async Task LaunchExternalUriIfAllowedAsync(Uri uri)
    {
        if (HypergryphLauncherContentService.IsAllowedPublicNavigationUri(uri))
        {
            await Launcher.LaunchUriAsync(uri);
        }
    }



    private new void Close()
    {
        AppWindow?.Hide();
        base.Close();
    }

}
