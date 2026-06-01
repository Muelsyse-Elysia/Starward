// 文件说明：HypergryphJsonContext 上下文模型，集中保存一次任务或流程运行所需的状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Hypergryph;

[JsonSerializable(typeof(HypergryphLatestGameInfo))]
[JsonSerializable(typeof(HypergryphLauncherBatchProxyRequest))]
[JsonSerializable(typeof(HypergryphLauncherBatchProxyResponse))]
[JsonSerializable(typeof(HypergryphLauncherBannerResponse))]
[JsonSerializable(typeof(HypergryphLauncherAnnouncementResponse))]
[JsonSerializable(typeof(HypergryphLauncherMainBackgroundImageResponse))]
[JsonSerializable(typeof(GryphlineOfficialNewsResponse))]
[JsonSerializable(typeof(GryphlineOfficialVideoResponse))]
[JsonSerializable(typeof(YostarOfficialNewsResponse))]
[JsonSerializable(typeof(YostarOfficialVersionResponse))]
internal partial class HypergryphJsonContext : JsonSerializerContext
{

}
