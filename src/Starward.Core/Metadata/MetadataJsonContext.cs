// 文件说明：MetadataJsonContext 上下文模型，集中保存一次任务或流程运行所需的状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Metadata.Github;
using System.Text.Json.Serialization;

namespace Starward.Core.Metadata;

[JsonSerializable(typeof(ReleaseVersion))]
[JsonSerializable(typeof(GithubRelease))]
[JsonSerializable(typeof(List<GithubRelease>))]
[JsonSerializable(typeof(GithubMarkdownRequest))]
internal partial class MetadataJsonContext : JsonSerializerContext
{

}
