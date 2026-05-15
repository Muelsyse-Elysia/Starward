// 文件说明：GithubMarkdownRequest 请求模型，封装发送给接口或服务的参数。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Metadata.Github;

internal class GithubMarkdownRequest
{

    [JsonPropertyName("text")]
    public string Text { get; set; }


    [JsonPropertyName("mode")]
    public string Mode { get; set; }


    [JsonPropertyName("context")]
    public string Context { get; set; }

}
