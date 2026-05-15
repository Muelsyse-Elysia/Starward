// 文件说明：DeviceFpResult 结果模型，封装接口调用或业务处理后的返回数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord;


internal class DeviceFpResult
{

    [JsonPropertyName("code")]
    public int Code { get; set; }


    [JsonPropertyName("msg")]
    public string Message { get; set; }


    [JsonPropertyName("device_fp")]
    public string DeviceFp { get; set; }

}
