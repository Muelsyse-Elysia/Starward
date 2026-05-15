// 文件说明：GenshinBeyondGachaResult 结果模型，封装接口调用或业务处理后的返回数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Genshin;

internal class GenshinBeyondGachaResult
{

    [JsonPropertyName("total")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int Total { get; set; }



    [JsonPropertyName("list")]
    public List<GenshinBeyondGachaItem> List { get; set; }

}