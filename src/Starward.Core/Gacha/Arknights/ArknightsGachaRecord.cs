// 文件说明：ArknightsGachaRecord 数据模型，保存鹰角个人中心寻访记录的官方字段与请求上下文。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaRecord
{

    [JsonIgnore]
    public GameBiz GameBiz { get; set; } = Starward.Core.GameBiz.arknights_cn;


    [JsonPropertyName("uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }


    [JsonPropertyName("category_id")]
    public string? CategoryId { get; set; }


    [JsonPropertyName("category_name")]
    public string? CategoryName { get; set; }


    [JsonPropertyName("poolName")]
    public string? PoolName { get; set; }


    [JsonPropertyName("gachaPoolId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GachaPoolId { get; set; }


    [JsonPropertyName("itemId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ItemId { get; set; }


    [JsonPropertyName("itemType")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ItemType { get; set; }


    [JsonPropertyName("charName")]
    public string CharName { get; set; } = "";


    [JsonPropertyName("rarity")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Rarity { get; set; }


    [JsonPropertyName("isNew")]
    public bool? IsNew { get; set; }


    [JsonPropertyName("pos")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long Position { get; set; }


    [JsonPropertyName("gachaTs")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long GachaTs { get; set; }


    [JsonPropertyName("seqId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SeqId { get; set; }


    [JsonPropertyName("lang")]
    public string? Lang { get; set; }

}
