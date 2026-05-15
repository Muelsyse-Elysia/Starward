// 文件说明：TravelersDiaryBase 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.TravelersDiary;

public abstract class TravelersDiaryBase
{

    [JsonPropertyName("uid")]
    public long Uid { get; set; }


    [JsonPropertyName("region")]
    public string Region { get; set; }

    /// <summary>
    /// 米游社 ID
    /// </summary>
    [JsonPropertyName("account_id")]
    public long AccountId { get; set; }


    [JsonPropertyName("nickname")]
    public string Nickname { get; set; }

    /// <summary>
    /// 当前日期
    /// </summary>
    [JsonPropertyName("date")]
    [JsonConverter(typeof(DateTimeStringJsonConverter))]
    public DateTime Date { get; set; }

    /// <summary>
    /// 当前月
    /// </summary>
    [JsonPropertyName("month")]
    public int CurrentMonth { get; set; }

    /// <summary>
    /// 可查询月份
    /// </summary>
    [JsonPropertyName("optional_month")]
    public List<int> OptionalMonth { get; set; }

    /// <summary>
    /// 获取的数据所在的月份
    /// </summary>
    [JsonPropertyName("data_month")]
    public int DataMonth { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

