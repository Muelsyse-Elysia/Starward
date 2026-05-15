// 文件说明：ArknightsApiWrapper 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsApiWrapper<T>
{

    [JsonPropertyName("code")]
    public int Code { get; set; }


    [JsonPropertyName("msg")]
    public string? Message { get; set; }


    [JsonPropertyName("message")]
    public string? Message2 { get; set; }


    [JsonPropertyName("reason")]
    public string? Reason { get; set; }


    [JsonPropertyName("data")]
    public T? Data { get; set; }


    public string ErrorMessage => Message ?? Message2 ?? Reason ?? "Arknights API error";

}
