// 文件说明：GachaLogResult 结果模型，封装接口调用或业务处理后的返回数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha;

internal class GachaLogResult<T> where T : GachaLogItem
{

    [JsonPropertyName("page")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int Page { get; set; }


    [JsonPropertyName("size")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public int Size { get; set; }


    [JsonPropertyName("list")]
    public List<T> List { get; set; }


    [JsonPropertyName("region")]
    public string Region { get; set; }


}
