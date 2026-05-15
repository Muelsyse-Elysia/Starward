// 文件说明：SpiralAbyssBattle 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.SpiralAbyss;


/// <summary>
/// 深境螺旋一场战斗
/// </summary>
public class SpiralAbyssBattle
{

    [JsonPropertyName("index")]
    public int Index { get; set; }


    [JsonPropertyName("timestamp")]
    [JsonConverter(typeof(TimestampStringJsonConverter))]
    public DateTimeOffset Time { get; set; }


    [JsonPropertyName("avatars")]
    public List<SpiralAbyssAvatar> Avatars { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}
