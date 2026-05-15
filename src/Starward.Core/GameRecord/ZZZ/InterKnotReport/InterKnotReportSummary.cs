// 文件说明：InterKnotReportSummary 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.InterKnotReport;

public class InterKnotReportSummaryAward
{
    [JsonPropertyName("data_type")]
    public string DataType { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("data_name")]
    public string DataName { get; set; }
}

public class InterKnotReportSummary
{

    [JsonPropertyName("uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }


    [JsonPropertyName("region")]
    public string Region { get; set; }


    [JsonPropertyName("current_month")]
    public string CurrentMonth { get; set; }


    [JsonPropertyName("data_month")]
    public string DataMonth { get; set; }


    [JsonPropertyName("month_data")]
    public InterKnotReportMonthData MonthData { get; set; }


    [JsonPropertyName("optional_month")]
    public List<string> OptionalMonth { get; set; }


    [JsonPropertyName("role_info")]
    public InterKnotReportRoleInfo RoleInfo { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}


