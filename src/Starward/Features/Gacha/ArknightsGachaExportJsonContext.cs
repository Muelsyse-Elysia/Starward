// 文件说明：ArknightsGachaExportJsonContext 提供明日方舟寻访记录导出的 JSON 源生成上下文。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha.Arknights;
using System.Text.Json.Serialization;

namespace Starward.Features.Gacha;

[JsonSerializable(typeof(ArknightsGachaExportFile<ArknightsGachaRecord>))]
[JsonSerializable(typeof(ArknightsGachaExportFile<ArknightsGachaDerivedExportRecord>))]
internal partial class ArknightsGachaExportJsonContext : JsonSerializerContext
{

}
