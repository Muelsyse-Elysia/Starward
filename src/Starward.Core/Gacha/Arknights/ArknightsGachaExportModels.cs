// 文件说明：ArknightsGachaExportModels 定义明日方舟寻访记录导出的文件元数据与派生字段结构。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaExportFile<T>
{

    [JsonPropertyName("info")]
    public ArknightsGachaExportInfo Info { get; set; } = new();


    [JsonPropertyName("list")]
    public List<T> List { get; set; } = [];

}


public class ArknightsGachaExportInfo
{

    [JsonPropertyName("uid")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public long Uid { get; set; }


    [JsonPropertyName("lang")]
    public string Lang { get; set; } = "zh-cn";


    [JsonPropertyName("export_timestamp")]
    public long ExportTimestamp { get; set; }


    [JsonPropertyName("export_time")]
    public string ExportTime { get; set; } = "";


    [JsonPropertyName("export_app")]
    public string ExportApp { get; set; } = "Starward";


    [JsonPropertyName("export_app_version")]
    public string ExportAppVersion { get; set; } = "";


    [JsonPropertyName("region_time_zone")]
    public int RegionTimeZone { get; set; } = 8;


    [JsonPropertyName("export_mode")]
    public string ExportMode { get; set; } = "official";


    [JsonPropertyName("contains_derived_fields")]
    public bool ContainsDerivedFields { get; set; }

}


public class ArknightsGachaDerivedExportRecord : ArknightsGachaRecord
{

    [JsonPropertyName("gacha_type")]
    public int GachaType { get; set; }


    [JsonPropertyName("gacha_type_name")]
    public string GachaTypeName { get; set; } = "";


    [JsonPropertyName("gacha_pool_id")]
    public new string? GachaPoolId { get; set; }


    [JsonPropertyName("rank_type")]
    public int RankType { get; set; }


    [JsonPropertyName("time")]
    public string Time { get; set; } = "";

}
