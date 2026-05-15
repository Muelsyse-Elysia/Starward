// 文件说明：LogUploadRequestBase 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System;
using System.Text.Json.Serialization;

namespace Starward.Features.Update;

public class LogUploadRequestBase
{
    [JsonPropertyName("time")]
    public DateTimeOffset Time { get; set; }

    [JsonPropertyName("app_name")]
    public string AppName { get; set; }

    [JsonPropertyName("app_version")]
    public string AppVersion { get; set; }

    [JsonPropertyName("architecture")]
    public string Architecture { get; set; }

    [JsonPropertyName("system_version")]
    public string SystemVersion { get; set; }

    [JsonPropertyName("device_id")]
    public string DeviceId { get; set; }

    [JsonPropertyName("session_id")]
    public string SessionId { get; set; }

    [JsonPropertyName("event_category")]
    public string EventCategory { get; set; }

    [JsonPropertyName("event_name")]
    public string EventName { get; set; }

    [JsonPropertyName("event_param")]
    public object? EventParam { get; set; }


    public LogUploadRequestBase() { }

    public LogUploadRequestBase(string eventCategory, string eventName, object? eventParam = null)
    {
        EventCategory = eventCategory;
        EventName = eventName;
        EventParam = eventParam;
    }

}