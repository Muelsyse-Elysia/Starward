// 文件说明：明日方舟游戏内公告 WebView 窗口，提供 Starward 内嵌入口。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;
using Starward.Core;
using Starward.Frameworks;
using Starward.Helpers;
using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Vanara.PInvoke;
using Windows.Graphics;
using Windows.System;

namespace Starward.Features.GameLauncher;

public sealed partial class ArknightsAnnouncementWindow : WindowEx
{

    private static readonly Uri ArknightsWindowsAnnouncementCenterUri = new("https://ak-webview.hypergryph.com/gameBulletin?target=Windows");


    private static readonly Uri EndfieldNewsCenterUri = new("https://endfield.hypergryph.com/news");


    private readonly string _userDataFolder = Path.Combine(Path.GetTempPath(), "Starward", "ArknightsAnnouncementWebView2", Guid.NewGuid().ToString("N"));


    private readonly ILogger<ArknightsAnnouncementWindow> _logger = AppConfig.GetLogger<ArknightsAnnouncementWindow>();


    private readonly GameBiz _gameBiz;


    private readonly Uri _announcementCenterUri;


    private bool _cancelledNavigation;


    public nint ParentWindowHandle { get; set; }


    public ArknightsAnnouncementWindow() : this(GameBiz.arknights_cn)
    {

    }


    public ArknightsAnnouncementWindow(GameBiz gameBiz)
    {
        _gameBiz = gameBiz;
        _announcementCenterUri = GetAnnouncementCenterUri(gameBiz);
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
        try
        {
            CoreWebView2EnvironmentOptions options = new()
            {
                AllowSingleSignOnUsingOSPrimaryAccount = false,
            };
            CoreWebView2Environment environment = await CoreWebView2Environment.CreateWithOptionsAsync(null, _userDataFolder, options);
            await webview.EnsureCoreWebView2Async(environment);
            webview.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
            await webview.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(ArknightsBridgeScript);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize Arknights announcement WebView2 failed.");
            Close();
            return;
        }

        webview.CoreWebView2.ProcessFailed += (_, _) => Close();
        webview.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
        webview.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
        webview.CoreWebView2.NewWindowRequested += CoreWebView2_NewWindowRequested;
        webview.Source = _announcementCenterUri;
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

            document.addEventListener("click", (event) => {
                if (event.target && event.target.closest && event.target.closest(".tUP_0J")) {
                    send({ action: "close" });
                }
            }, true);
        })();
        """;



    private void ArknightsAnnouncementWindow_Closed(object sender, WindowEventArgs args)
    {
        CleanupUserDataFolderAsync();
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
            webview.Visibility = Visibility.Visible;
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



    private static Uri GetAnnouncementCenterUri(GameBiz gameBiz)
    {
        return gameBiz.Value switch
        {
            GameBiz.arknights_cn or GameBiz.arknights_bilibili => ArknightsWindowsAnnouncementCenterUri,
            GameBiz.endfield_cn or GameBiz.endfield_bilibili => EndfieldNewsCenterUri,
            _ => throw new NotSupportedException($"Unsupported Arknights announcement GameBiz: {gameBiz.Value}"),
        };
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
        if (string.Equals(uri.Host, "web.hycdn.cn", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath.StartsWith("/arknights/webview/", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.StartsWith("/announce/images/", StringComparison.OrdinalIgnoreCase);
        }
        if (string.Equals(uri.Host, "endfield.hypergryph.com", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath is "/" or "/news"
                || uri.AbsolutePath.StartsWith("/news/", StringComparison.OrdinalIgnoreCase);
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



    private void CleanupUserDataFolderAsync()
    {
        string tempRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Starward", "ArknightsAnnouncementWebView2"));
        string userDataFolder = Path.GetFullPath(_userDataFolder);
        if (!userDataFolder.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        Task.Run(async () =>
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    if (Directory.Exists(userDataFolder))
                    {
                        Directory.Delete(userDataFolder, true);
                    }
                    return;
                }
                catch (Exception ex) when (i < 2)
                {
                    _logger.LogDebug(ex, "Cleanup Arknights announcement WebView2 temp profile failed.");
                    await Task.Delay(500);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Cleanup Arknights announcement WebView2 temp profile failed.");
                }
            }
        });
    }



    private new void Close()
    {
        AppWindow?.Hide();
        base.Close();
    }

}
