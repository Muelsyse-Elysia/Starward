// 文件说明：GraphicsSettings_PCResolution_h431323223 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Features.GameSetting;

public class GraphicsSettings_PCResolution_h431323223
{
    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }

    [JsonPropertyName("isFullScreen")]
    public bool IsFullScreen { get; set; }
}