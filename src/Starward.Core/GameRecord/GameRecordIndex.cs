// 文件说明：GameRecordIndex 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord;

/// <summary>
/// 暂时仅用于获取游戏角色头像
/// </summary>
internal class GameRecordIndex : IJsonOnDeserialized
{

    [JsonPropertyName("cur_head_icon_url")]
    public string CurHeadIconUrl { get; set; }


    [JsonPropertyName("role")]
    public GameRecordIndexRole Role { get; set; }


    [JsonIgnore]
    public string HeadIcon { get; set; }


    public void OnDeserialized()
    {
        if (!string.IsNullOrWhiteSpace(CurHeadIconUrl))
        {
            HeadIcon = CurHeadIconUrl;
        }
        else if (!string.IsNullOrWhiteSpace(Role?.AvatarUrl))
        {
            HeadIcon = Role.AvatarUrl;
        }
        else if (!string.IsNullOrWhiteSpace(Role?.GameHeadIcon))
        {
            HeadIcon = Role.GameHeadIcon;
        }
        else
        {
            HeadIcon = string.Empty;
        }
    }

}


internal class GameRecordIndexRole
{

    [JsonPropertyName("AvatarUrl")]
    public string AvatarUrl { get; set; }


    [JsonPropertyName("nickname")]
    public string Nickname { get; set; }

    [JsonPropertyName("region")]
    public string RegionName { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }


    [JsonPropertyName("game_head_icon")]
    public string GameHeadIcon { get; set; }

}