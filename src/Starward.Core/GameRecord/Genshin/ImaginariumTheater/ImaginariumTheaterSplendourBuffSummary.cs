// 文件说明：ImaginariumTheaterSplendourBuffSummary 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.ImaginariumTheater;

public class ImaginariumTheaterSplendourBuffSummary
{

    [JsonPropertyName("total_level")]
    public int TotalLevel { get; set; }


    [JsonPropertyName("desc")]
    public string Desc { get; set; }

}
