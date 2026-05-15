// 文件说明：InterKnotReportIncomeComponent 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.InterKnotReport;

public class InterKnotReportIncomeComponent
{

    [JsonPropertyName("action")]
    public string Action { get; set; }


    [JsonPropertyName("num")]
    public int Num { get; set; }

    /// <summary>
    /// 百分比，单位 %
    /// </summary>
    [JsonPropertyName("percent")]
    public int Percent { get; set; }

}


