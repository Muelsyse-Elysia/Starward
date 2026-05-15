// 文件说明：GenshinExpedition 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.DailyNote;

/// <summary>
/// 原神探索派遣
/// </summary>
public class GenshinExpedition
{
    /// <summary>
    /// 角色侧面图
    /// </summary>
    [JsonPropertyName("avatar_side_icon")]
    public string AvatarSideIcon { get; set; }

    /// <summary>
    /// 状态 Ongoing:派遣中 Finished:已完成
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; set; }

    /// <summary>
    /// 剩余时间，秒
    /// </summary>
    [JsonPropertyName("remained_time")]
    [JsonConverter(typeof(TimeSpanSecondStringJsonConverter))]
    public TimeSpan RemainedTime { get; set; }

}