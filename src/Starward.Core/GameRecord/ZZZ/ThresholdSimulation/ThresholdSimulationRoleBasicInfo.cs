// 文件说明：ThresholdSimulationRoleBasicInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ThresholdSimulation;

public class ThresholdSimulationRoleBasicInfo
{

    [JsonPropertyName("server")]
    public string Server { get; set; }


    [JsonPropertyName("nickname")]
    public string NickName { get; set; }


    [JsonPropertyName("icon")]
    public string Icon { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}