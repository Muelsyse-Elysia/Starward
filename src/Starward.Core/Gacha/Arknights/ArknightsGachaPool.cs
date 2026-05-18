// 文件说明：ArknightsGachaPool 数据模型，保存公开资源中的寻访卡池最小摘要缓存。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaPool
{

    [JsonPropertyName("gachaPoolId")]
    public string GachaPoolId { get; set; } = "";


    [JsonPropertyName("gachaPoolName")]
    public string GachaPoolName { get; set; } = "";


    [JsonPropertyName("openTime")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long OpenTime { get; set; }


    [JsonPropertyName("endTime")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long EndTime { get; set; }


    [JsonPropertyName("gachaRuleType")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int? GachaRuleType { get; set; }


    [JsonPropertyName("guaranteeName")]
    public string? GuaranteeName { get; set; }

}


public class ArknightsGachaTable
{

    [JsonPropertyName("gachaPoolClient")]
    public List<ArknightsGachaPool> GachaPoolClient { get; set; } = [];

}
