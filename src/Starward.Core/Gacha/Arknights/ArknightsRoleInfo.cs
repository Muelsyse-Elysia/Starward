// 文件说明：ArknightsRoleInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsRoleInfo
{

    [JsonPropertyName("uid")]
    public long Uid { get; set; }


    [JsonPropertyName("name")]
    public string? Name { get; set; }


    [JsonPropertyName("channelId")]
    public int ChannelId { get; set; }

}
