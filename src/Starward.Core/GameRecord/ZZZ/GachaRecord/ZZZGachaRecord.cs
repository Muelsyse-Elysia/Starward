// 文件说明：ZZZGachaRecord 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.GachaRecord;

public class ZZZGachaRecordData
{

    [JsonPropertyName("gacha_item_list")]
    public List<ZZZGachaRecordItem> GachaItemList { get; set; } = new();


    [JsonPropertyName("has_more")]
    public bool HasMore { get; set; }

}


public class ZZZGachaRecordItem
{

    [JsonPropertyName("id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Id { get; set; }


    [JsonPropertyName("item_type")]
    public string ItemType { get; set; } = "";


    [JsonPropertyName("item_id")]
    public int ItemId { get; set; }


    [JsonPropertyName("item_name")]
    public string ItemName { get; set; } = "";


    [JsonPropertyName("rarity")]
    public string Rarity { get; set; } = "";


    [JsonPropertyName("date")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime Date { get; set; }

}
