// 文件说明：InterKnotReportMonthData 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.InterKnotReport;

public class InterKnotReportMonthData
{
    [JsonPropertyName("list")]
    public List<InterKnotReportSummaryAward> List { get; set; }

    [JsonPropertyName("income_components")]
    public List<InterKnotReportIncomeComponent> IncomeComponents { get; set; }
}


