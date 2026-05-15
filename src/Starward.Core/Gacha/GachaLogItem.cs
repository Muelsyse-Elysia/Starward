// 文件说明：GachaLogItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha;

public class GachaLogItem
{

    [JsonPropertyName("uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }


    [JsonPropertyName("id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Id { get; set; }


    [JsonPropertyName("gacha_type")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int GachaType { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonPropertyName("item_type")]
    public string ItemType { get; set; }


    [JsonPropertyName("rank_type")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int RankType { get; set; }


    [JsonPropertyName("time")]
    [JsonConverter(typeof(DateTimeStringJsonConverter))]
    public DateTime Time { get; set; }


    [JsonPropertyName("item_id")]
    [JsonConverter(typeof(GachaItemIdJsonConverter))]
    public int ItemId { get; set; }


    [JsonPropertyName("count")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int Count { get; set; }


    [JsonPropertyName("lang")]
    public string Lang { get; set; }



    public virtual IGachaType GetGachaType() => new UndefinedGachaType(GachaType);


    public virtual GachaLogItem Clone() => (GachaLogItem)MemberwiseClone();


}
