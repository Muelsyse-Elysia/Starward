// 文件说明：ImaginariumTheaterSplendourBuffItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.ImaginariumTheater;

public class ImaginariumTheaterSplendourBuffItem
{

    [JsonPropertyName("name")]
    public string Name { get; set; }


    [JsonPropertyName("icon")]
    public string Icon { get; set; }


    [JsonPropertyName("level")]
    public int Level { get; set; }

    /// <summary>
    /// 祝福不同等级的效果
    /// </summary>
    [JsonPropertyName("level_effect")]
    public List<ImaginariumTheaterSplendourBuffEffect> LevelEffect { get; set; }

}
