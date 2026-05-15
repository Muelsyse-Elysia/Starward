// 文件说明：WeeklyTask 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.DailyNote;

/// <summary>
/// 丽都周纪积分
/// </summary>
public class WeeklyTask
{

    /// <summary>
    /// 剩余刷新时间，秒
    /// </summary>
    [JsonPropertyName("refresh_time")]
    [JsonConverter(typeof(TimeSpanSecondNumberJsonConverter))]
    public TimeSpan RefreshTime { get; set; }

    /// <summary>
    /// 当前积分
    /// </summary>
    [JsonPropertyName("cur_point")]
    public int CurPoint { get; set; }

    /// <summary>
    /// 最大积分
    /// </summary>
    [JsonPropertyName("max_point")]
    public int MaxPoint { get; set; }
}