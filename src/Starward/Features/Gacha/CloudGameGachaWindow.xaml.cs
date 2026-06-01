// 文件说明：CloudGameGachaWindow 窗口的代码后置，负责窗口生命周期、事件处理和交互逻辑。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;
using Starward.Core;
using Starward.Frameworks;
using System;
using System.Text.Json.Nodes;
using System.Web;


namespace Starward.Features.Gacha;

public sealed partial class CloudGameGachaWindow : WindowEx
{


    private const string SPAN_WEB_PREFIX_YS_CN = "https://webstatic.mihoyo.com/hk4e/event/e20190909gacha-v3/index.html";

    private const string SPAN_WEB_PREFIX_SR_CN = "https://webstatic.mihoyo.com/hkrpg/event/e20211215gacha-v2/index.html";



    public GameBiz GameBiz { get; set; }




    public CloudGameGachaWindow()
    {
        this.InitializeComponent();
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



    private void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!IsCloudGameGachaSupported(GameBiz))
            {
                Close();
                return;
            }
            // todo WinAppSDK 升级到 1.5 后，为云游戏的网页缓存设置单独的文件夹
            if (GameBiz.Value is GameBiz.hk4e_cn or GameBiz.hk4e_global)
            {
                webview.Source = new Uri("https://ys.mihoyo.com/cloud/");
            }
            if (GameBiz.Value is GameBiz.hkrpg_cn)
            {
                webview.Source = new Uri("https://sr.mihoyo.com/cloud/");
            }
        }
        catch (Exception)
        {

        }

    }





    private async void Button_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!IsCloudGameGachaSupported(GameBiz))
            {
                Close();
                return;
            }
            await webview.EnsureCoreWebView2Async();
            string result = await webview.CoreWebView2.ExecuteScriptAsync("document.documentElement.outerHTML");
            string? html = JsonNode.Parse(result)?.ToString();
            if (!string.IsNullOrWhiteSpace(html))
            {
                string? url = GetMatchUrl(GameBiz, html);
                if (!string.IsNullOrWhiteSpace(url))
                {
                    url = HttpUtility.HtmlDecode(url);
                    WeakReferenceMessenger.Default.Send(new UpdateGachaLogMessage(GameBiz, url));
                    TextBlock_Info.Visibility = Visibility.Visible;
                    TextBlock_Error.Visibility = Visibility.Collapsed;
                    return;
                }
            }
            TextBlock_Info.Visibility = Visibility.Collapsed;
            TextBlock_Error.Visibility = Visibility.Visible;
            TextBlock_Error.Text = Lang.GachaLogPage_CannotFindURL;
        }
        catch (Exception ex)
        {
            TextBlock_Info.Visibility = Visibility.Collapsed;
            TextBlock_Error.Visibility = Visibility.Visible;
            TextBlock_Error.Text = ex.Message;
        }
    }




    private static string? GetMatchUrl(GameBiz gameBiz, string html)
    {
        string? prefix = gameBiz.Value switch
        {
            GameBiz.hk4e_cn or GameBiz.hk4e_global => SPAN_WEB_PREFIX_YS_CN,
            GameBiz.hkrpg_cn => SPAN_WEB_PREFIX_SR_CN,
            _ => null
        };
        if (prefix is not null)
        {
            ReadOnlySpan<char> span = html.AsSpan();
            int index = span.LastIndexOf(prefix);
            if (index >= 0)
            {
                var length = span[index..].IndexOfAny("\"");
                return new(span.Slice(index, length));
            }
        }
        return null;
    }


    private static bool IsCloudGameGachaSupported(GameBiz gameBiz)
    {
        return gameBiz.Value is GameBiz.hk4e_cn or GameBiz.hk4e_global or GameBiz.hkrpg_cn;
    }




}
