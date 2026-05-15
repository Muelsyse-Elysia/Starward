// 文件说明：ChallengePeakRole 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.ChallengePeak;

public class ChallengePeakRole
{
    [JsonPropertyName("server")]
    public string Server { get; set; }

    [JsonPropertyName("nickname")]
    public string Nickname { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("role_id")]
    public string RoleId { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}