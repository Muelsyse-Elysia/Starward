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
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Web;


namespace Starward.Features.Gacha;

public sealed partial class ArknightsGachaCredentialWindow : WindowEx
{

    private const string AccountCenterUrl = "https://ak.hypergryph.com/user/headhunting";

    private const string EndfieldCnAccountUrl = "https://user.hypergryph.com/bindCharacters?game=endfield";

    private readonly ILogger<ArknightsGachaCredentialWindow> _logger = AppConfig.GetLogger<ArknightsGachaCredentialWindow>();

    private readonly ArknightsGachaClient _gachaClient = AppConfig.GetService<ArknightsGachaClient>();

    private bool isEndfieldCredentialCapturing;


    public event EventHandler<ArknightsGachaCredentials>? CredentialsCaptured;

    public event EventHandler<EndfieldGachaCredentials>? EndfieldCredentialsCaptured;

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
                webview.CoreWebView2.WebMessageReceived -= CoreWebView2_WebMessageReceived;
            }
        }
        catch { }
    }


    private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            CoreWebView2 coreWebView2 = await InitializeCoreWebView2Async();
            if (!ArknightsGachaService.SupportsOnlineSync(GameBiz))
            {
                TextBlock_Status.Text = Lang.ArknightsGachaCredentialWindow_OnlineSyncNotVerified;
                ProgressRing_Capturing.IsActive = false;
                return;
            }
            coreWebView2.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            coreWebView2.WebResourceRequested += CoreWebView2_WebResourceRequested;
            if (ArknightsGachaService.SupportsEndfieldGachaSync(GameBiz))
            {
                coreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
                await coreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(GetEndfieldLoginCaptureScript(GameBiz));
            }
            coreWebView2.Navigate(GetInitialUrl(GameBiz));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize Arknights account center webview");
            TextBlock_Status.Text = ex.Message;
            ProgressRing_Capturing.IsActive = false;
            if (ArknightsGachaService.SupportsEndfieldGachaSync(GameBiz))
            {
                Close();
            }
        }
    }


    private async Task<CoreWebView2> InitializeCoreWebView2Async()
    {
        await webview.EnsureCoreWebView2Async();
        CoreWebView2 coreWebView2 = webview.CoreWebView2
            ?? throw new InvalidOperationException("Arknights account center WebView2 was not initialized.");
        coreWebView2.Profile.PreferredColorScheme = ShouldAppsUseDarkMode()
            ? CoreWebView2PreferredColorScheme.Dark
            : CoreWebView2PreferredColorScheme.Light;
        return coreWebView2;
    }


    private async void CoreWebView2_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)
    {
        try
        {
            if (TryGetCredentials(args, GameBiz, out var credentials))
            {
                CompleteArknightsCredentialCapture(sender, credentials);
                return;
            }
            if (ArknightsGachaService.SupportsEndfieldGachaSync(GameBiz) && isEndfieldCredentialCapturing)
            {
                return;
            }
            if (TryGetEndfieldCredentials(args, GameBiz, out var endfieldCredentials))
            {
                CompleteEndfieldCredentialCapture(sender, endfieldCredentials);
                return;
            }
            if (TryGetEndfieldOAuthToken(args, GameBiz, out string oauthToken))
            {
                await CompleteEndfieldOAuthCredentialCaptureAsync(sender, oauthToken);
            }
        }
        catch (Exception ex)
        {
            isEndfieldCredentialCapturing = false;
            _logger.LogError(ex, "Capture Hypergryph gacha credentials from webview request");
            DispatcherQueue.TryEnqueue(() =>
            {
                TextBlock_Status.Text = ex.Message;
                ProgressRing_Capturing.IsActive = false;
            });
        }
    }


    private async void CoreWebView2_WebMessageReceived(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        try
        {
            if (!ArknightsGachaService.SupportsEndfieldGachaSync(GameBiz) || isEndfieldCredentialCapturing)
            {
                return;
            }
            var message = JsonNode.Parse(args.WebMessageAsJson);
            if (message?["action"]?.ToString() is not "endfield-login-token")
            {
                return;
            }
            string? loginToken = message["token"]?.ToString();
            if (string.IsNullOrWhiteSpace(loginToken))
            {
                return;
            }

            isEndfieldCredentialCapturing = true;
            DispatcherQueue.TryEnqueue(() => TextBlock_Status.Text = Lang.GachaLogService_GettingUid);
            long preferredUid = AppConfig.GetArknightsGachaUid(GameBiz);
            var credentials = await _gachaClient.GetEndfieldGachaCredentialsFromLoginTokenAsync(GameBiz, loginToken, preferredUid);
            CompleteEndfieldCredentialCapture(sender, credentials);
        }
        catch (Exception ex)
        {
            isEndfieldCredentialCapturing = false;
            _logger.LogError(ex, "Capture Endfield webview credential response");
            DispatcherQueue.TryEnqueue(() =>
            {
                TextBlock_Status.Text = ex.Message;
                ProgressRing_Capturing.IsActive = false;
            });
        }
    }


    private void CompleteArknightsCredentialCapture(CoreWebView2 sender, ArknightsGachaCredentials credentials)
    {
        sender.WebResourceRequested -= CoreWebView2_WebResourceRequested;
        sender.WebMessageReceived -= CoreWebView2_WebMessageReceived;
        DispatcherQueue.TryEnqueue(() =>
        {
            TextBlock_Status.Text = string.Format(Lang.ArknightsGachaCredentialWindow_CapturedUid, credentials.Uid);
            ProgressRing_Capturing.IsActive = false;
            CredentialsCaptured?.Invoke(this, credentials);
            Close();
        });
    }


    private async Task CompleteEndfieldOAuthCredentialCaptureAsync(CoreWebView2 sender, string oauthToken)
    {
        if (!ArknightsGachaService.SupportsEndfieldGachaSync(GameBiz) || isEndfieldCredentialCapturing)
        {
            return;
        }
        isEndfieldCredentialCapturing = true;
        DispatcherQueue.TryEnqueue(() => TextBlock_Status.Text = Lang.GachaLogService_GettingUid);
        long preferredUid = AppConfig.GetArknightsGachaUid(GameBiz);
        EndfieldGachaCredentials credentials = await _gachaClient.GetEndfieldGachaCredentialsFromOAuthTokenAsync(GameBiz, oauthToken, preferredUid);
        CompleteEndfieldCredentialCapture(sender, credentials);
    }


    private void CompleteEndfieldCredentialCapture(CoreWebView2 sender, EndfieldGachaCredentials credentials)
    {
        sender.WebResourceRequested -= CoreWebView2_WebResourceRequested;
        sender.WebMessageReceived -= CoreWebView2_WebMessageReceived;
        DispatcherQueue.TryEnqueue(() =>
        {
            TextBlock_Status.Text = string.Format(Lang.ArknightsGachaCredentialWindow_CapturedUid, credentials.Uid);
            ProgressRing_Capturing.IsActive = false;
            EndfieldCredentialsCaptured?.Invoke(this, credentials);
            Close();
        });
    }


    internal static string GetInitialUrl(GameBiz gameBiz)
    {
        return gameBiz.Value switch
        {
            GameBiz.arknights_cn => AccountCenterUrl,
            GameBiz.endfield_cn or GameBiz.endfield_bilibili => EndfieldCnAccountUrl,
            _ => AccountCenterUrl,
        };
    }


    internal static string GetEndfieldLoginCaptureScript(GameBiz gameBiz)
    {
        string authUrlMatch = "as.hypergryph.com/user/auth";
        string pollUrl = "https://web-api.hypergryph.com/account/info/hg";
        return $$"""
            (() => {
                let hasSent = false;
                const authUrlMatch = "{{authUrlMatch}}";
                const pollUrl = "{{pollUrl}}";
                const sendToken = (token) => {
                    if (hasSent || !token || typeof chrome === "undefined" || !chrome.webview) {
                        return;
                    }
                    hasSent = true;
                    chrome.webview.postMessage({ action: "endfield-login-token", token });
                };
                const readToken = (data) => {
                    if (!data || typeof data !== "object") {
                        return "";
                    }
                    if (data.status === 0 && data.data && data.data.token) {
                        return data.data.token;
                    }
                    if (data.code === 0 && data.data && data.data.content) {
                        return data.data.content;
                    }
                    return "";
                };

                const originalOpen = XMLHttpRequest.prototype.open;
                const originalSend = XMLHttpRequest.prototype.send;
                XMLHttpRequest.prototype.open = function(method, url) {
                    this.__starwardUrl = String(url || "");
                    return originalOpen.apply(this, arguments);
                };
                XMLHttpRequest.prototype.send = function(body) {
                    this.addEventListener("load", function() {
                        try {
                            if (this.__starwardUrl && this.__starwardUrl.includes(authUrlMatch)) {
                                sendToken(readToken(JSON.parse(this.responseText)));
                            }
                        } catch (_) {
                        }
                    });
                    return originalSend.apply(this, arguments);
                };

                const originalFetch = window.fetch;
                window.fetch = async function(...args) {
                    const response = await originalFetch.apply(this, args);
                    try {
                        const url = String(response && response.url || args[0] || "");
                        if (url.includes(authUrlMatch)) {
                            response.clone().json().then((data) => sendToken(readToken(data))).catch(() => {});
                        }
                    } catch (_) {
                    }
                    return response;
                };

                const timer = window.setInterval(() => {
                    if (hasSent) {
                        window.clearInterval(timer);
                        return;
                    }
                    fetch(pollUrl, { method: "GET", credentials: "include" })
                        .then((response) => response.json())
                        .then((data) => {
                            const token = readToken(data);
                            if (token) {
                                sendToken(token);
                                window.clearInterval(timer);
                            }
                        })
                        .catch(() => {});
                }, 1500);
            })();
            """;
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


    internal static bool TryGetEndfieldCredentials(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out EndfieldGachaCredentials credentials)
    {
        credentials = null!;
        if (!ArknightsGachaService.SupportsEndfieldGachaSync(gameBiz))
        {
            return false;
        }
        if (!Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out var uri))
        {
            return false;
        }
        if (!IsEndfieldGachaRecordApi(uri, gameBiz))
        {
            return false;
        }

        var query = HttpUtility.ParseQueryString(uri.Query);
        string? token = query["token"] ?? query["u8_token"];
        string? serverId = query["server_id"] ?? query["server"] ?? query["serverId"];
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }
        if (gameBiz.Value is GameBiz.endfield_cn or GameBiz.endfield_bilibili)
        {
            serverId = "1";
        }
        if (string.IsNullOrWhiteSpace(serverId))
        {
            return false;
        }

        long uid = 0;
        _ = long.TryParse(query["uid"], out uid);
        credentials = new EndfieldGachaCredentials
        {
            GameBiz = gameBiz,
            Uid = uid,
            U8Token = token,
            ServerId = serverId,
        };
        return true;
    }


    internal static bool TryGetEndfieldOAuthToken(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out string oauthToken)
    {
        oauthToken = "";
        if (!ArknightsGachaService.SupportsEndfieldGachaSync(gameBiz))
        {
            return false;
        }
        if (!Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out var uri))
        {
            return false;
        }
        if (!IsEndfieldBindingListApi(uri))
        {
            return false;
        }

        var query = HttpUtility.ParseQueryString(uri.Query);
        if (!string.Equals(query["appCode"], "endfield", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        string? token = query["token"];
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        oauthToken = token;
        return true;
    }


    private static bool IsGachaInquiryApi(Uri uri)
    {
        return string.Equals(uri.Host, "ak.hypergryph.com", StringComparison.OrdinalIgnoreCase)
            && (uri.AbsolutePath.EndsWith("/api/inquiry/gacha/cate", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.EndsWith("/api/inquiry/gacha/history", StringComparison.OrdinalIgnoreCase));
    }


    private static bool IsEndfieldGachaRecordApi(Uri uri, GameBiz gameBiz)
    {
        const string expectedHost = "ef-webview.hypergryph.com";
        return string.Equals(uri.Host, expectedHost, StringComparison.OrdinalIgnoreCase)
            && (uri.AbsolutePath.EndsWith("/api/record/char", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.EndsWith("/api/record/weapon", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.EndsWith("/api/record/weapon/pool", StringComparison.OrdinalIgnoreCase));
    }


    private static bool IsEndfieldBindingListApi(Uri uri)
    {
        return string.Equals(uri.Host, "binding-api-account-prod.hypergryph.com", StringComparison.OrdinalIgnoreCase)
            && uri.AbsolutePath.EndsWith("/account/binding/v1/binding_list", StringComparison.OrdinalIgnoreCase);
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
