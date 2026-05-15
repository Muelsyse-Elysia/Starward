// 文件说明：TrailblazeCalendarDetail 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.TrailblazeCalendar;

/// <summary>
/// 开拓月历明细
/// </summary>
public class TrailblazeCalendarDetail : IJsonOnDeserialized
{

    [JsonPropertyName("uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }

    [JsonPropertyName("region")]
    public string Region { get; set; }

    /// <summary>
    /// 202304
    /// </summary>
    [JsonPropertyName("data_month")]
    public string DataMonth { get; set; }


    [JsonPropertyName("current_page")]
    public int CurrentPage { get; set; }


    [JsonPropertyName("list")]
    public List<TrailblazeCalendarDetailItem> List { get; set; }


    [JsonPropertyName("total")]
    public int Total { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }


    public void OnDeserialized()
    {
        foreach (var item in List)
        {
            item.Uid = Uid;
            item.Month = DataMonth;
        }
    }
}

