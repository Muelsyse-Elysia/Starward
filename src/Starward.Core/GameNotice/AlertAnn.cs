// 文件说明：AlertAnn 源文件，属于 Starward.Core 项目的一部分。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameNotice;

internal class AlertAnn
{
    [JsonPropertyName("alert")]
    public bool Alert { get; set; }

    [JsonPropertyName("alert_id")]
    public int AlertId { get; set; }

    [JsonPropertyName("remind")]
    public bool Remind { get; set; }

    [JsonPropertyName("extra_remind")]
    public bool ExtraRemind { get; set; }
}
