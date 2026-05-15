// 文件说明：InterKnotReportDetailItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.InterKnotReport;

public class InterKnotReportDetailItem
{

    [JsonIgnore]
    public long Uid { get; set; }

    [JsonPropertyName("id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Id { get; set; }

    [JsonIgnore]
    public string DataMonth { get; set; }

    [JsonIgnore]
    public string DataType { get; set; }


    [JsonPropertyName("action")]
    public string Action { get; set; }


    [JsonPropertyName("time")]
    [JsonConverter(typeof(TimestampStringJsonConverter))]
    public DateTimeOffset Time { get; set; }


    [JsonPropertyName("num")]
    public int Number { get; set; }

}
