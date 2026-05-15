// 文件说明：StygianOnslaughtSchedule 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.StygianOnslaught;

public class StygianOnslaughtSchedule
{

    [JsonPropertyName("schedule_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int ScheduleId { get; set; }


    [JsonPropertyName("start_time")]
    [JsonConverter(typeof(TimestampStringJsonConverter))]
    public DateTimeOffset StartTime { get; set; }


    [JsonPropertyName("end_time")]
    [JsonConverter(typeof(TimestampStringJsonConverter))]
    public DateTimeOffset EndTime { get; set; }


    [JsonPropertyName("start_date_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime StartDateTime { get; set; }


    [JsonPropertyName("end_date_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime EndDateTime { get; set; }


    [JsonPropertyName("is_valid")]
    public bool IsValid { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}