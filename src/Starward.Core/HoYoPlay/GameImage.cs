// 文件说明：GameImage HoYoPlay 元数据模型或客户端逻辑，描述游戏、资源、包体或启动器内容。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.HoYoPlay;

/// <summary>
/// 图片、带有链接的图片
/// </summary>
public class GameImage
{

    /// <summary>
    /// 图片链接
    /// </summary>
    [JsonPropertyName("url")]
    public string Url { get; set; }

    [JsonPropertyName("hover_url")]
    public string? HoverUrl { get; set; }

    /// <summary>
    /// 点击图片后打开的链接
    /// </summary>
    [JsonPropertyName("link")]
    public string Link { get; set; }

    [JsonPropertyName("login_state_in_link")]
    public bool LoginStateInLink { get; set; }

}
