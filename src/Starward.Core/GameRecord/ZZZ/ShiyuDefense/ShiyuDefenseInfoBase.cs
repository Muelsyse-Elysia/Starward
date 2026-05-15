// 文件说明：ShiyuDefenseInfoBase 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ShiyuDefense;

public class ShiyuDefenseInfoBase
{

    [JsonIgnore]
    public int Uid { get; set; }


    [JsonIgnore]
    public string Version { get; set; }

    /// <summary>
    /// 最高评分
    /// </summary>
    [JsonIgnore]
    public string MaxRating { get; set; }

    /// <summary>
    /// 最高评分次数
    /// </summary>
    [JsonIgnore]
    public int MaxRatingTimes { get; set; }

    /// <summary>
    /// V2分数
    /// </summary>
    [JsonIgnore]
    public int V2Score { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}