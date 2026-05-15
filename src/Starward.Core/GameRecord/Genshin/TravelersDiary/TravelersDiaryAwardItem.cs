// 文件说明：TravelersDiaryAwardItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.TravelersDiary;

/// <summary>
/// 旅行记录原石或摩拉获取记录
/// </summary>
public class TravelersDiaryAwardItem
{

    [JsonIgnore]
    public int Id { get; set; }

    public long Uid { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }

    /// <summary>
    /// 1原石，2摩拉
    /// </summary>
    public int Type { get; set; }


    [JsonPropertyName("action_id")]
    public int ActionId { get; set; }


    [JsonPropertyName("action")]
    public string ActionName { get; set; }

    /// <summary>
    /// 获取时间，UTC+8
    /// </summary>
    [JsonPropertyName("time")]
    [JsonConverter(typeof(DateTimeStringJsonConverter))]
    public DateTime Time { get; set; }


    [JsonPropertyName("num")]
    public int Number { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

