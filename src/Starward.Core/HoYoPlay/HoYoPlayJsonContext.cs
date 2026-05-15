// 文件说明：HoYoPlayJsonContext 上下文模型，集中保存一次任务或流程运行所需的状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Starward.Core.HoYoPlay;


[JsonSerializable(typeof(miHoYoApiWrapper<JsonNode>))]
[JsonSerializable(typeof(List<GameInfo>))]
[JsonSerializable(typeof(List<GameBackgroundInfo>))]
[JsonSerializable(typeof(GameContent))]
[JsonSerializable(typeof(List<GamePackage>))]
[JsonSerializable(typeof(List<GameChannelSDK>))]
[JsonSerializable(typeof(List<GameDeprecatedFileConfig>))]
[JsonSerializable(typeof(List<GameConfig>))]
[JsonSerializable(typeof(List<GameBranch>))]
[JsonSerializable(typeof(List<GameScanInfo>))]
[JsonSerializable(typeof(List<WPFPackageInfo>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GameSophonChunkBuild>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GameSophonPatchBuild>))]

internal partial class HoYoPlayJsonContext : JsonSerializerContext
{

}
