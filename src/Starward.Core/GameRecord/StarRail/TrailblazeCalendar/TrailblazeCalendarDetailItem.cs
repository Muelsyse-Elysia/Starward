// 文件说明：TrailblazeCalendarDetailItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.TrailblazeCalendar;

/// <summary>
/// 开拓月历明细单项
/// </summary>
public class TrailblazeCalendarDetailItem
{

    [JsonIgnore]
    public int Id { get; set; }

    [JsonPropertyName("uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }

    /// <summary>
    /// 202304
    /// </summary>
    public string Month { get; set; }

    /// <summary>
    /// 1 星琼  2 星轨票
    /// </summary>
    public int Type { get; set; }

    [JsonPropertyName("action")]
    public string Action { get; set; }

    [JsonPropertyName("action_name")]
    public string ActionName { get; set; }

    [JsonPropertyName("time")]
    [JsonConverter(typeof(DateTimeStringJsonConverter))]
    public DateTime Time { get; set; }

    [JsonPropertyName("num")]
    public int Number { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}

