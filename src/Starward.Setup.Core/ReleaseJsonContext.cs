// 文件说明：ReleaseJsonContext 上下文模型，集中保存一次任务或流程运行所需的状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Setup.Core.Github;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Starward.Setup.Core;

[JsonSerializable(typeof(ReleaseInfo))]
[JsonSerializable(typeof(ReleaseManifest))]
[JsonSerializable(typeof(GithubRelease))]
[JsonSerializable(typeof(List<GithubRelease>))]
[JsonSerializable(typeof(GithubMarkdownRequest))]
internal partial class ReleaseJsonContext : JsonSerializerContext { }
