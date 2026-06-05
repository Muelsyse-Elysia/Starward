using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Skland;

[JsonSerializable(typeof(SklandApiResponse<SklandScanData>))]
[JsonSerializable(typeof(SklandApiResponse<SklandTokenData>))]
[JsonSerializable(typeof(SklandApiResponse<SklandGrantCodeData>))]
[JsonSerializable(typeof(SklandApiResponse<SklandCredential>))]
[JsonSerializable(typeof(SklandApiResponse<SklandBindingData>))]
[JsonSerializable(typeof(SklandApiResponse<SklandPlayerInfo>))]
[JsonSerializable(typeof(SklandApiResponse<SklandCardsData>))]
[JsonSerializable(typeof(SklandApiResponse<SklandEndfieldCardData>))]
[JsonSerializable(typeof(SklandScanRequest))]
[JsonSerializable(typeof(SklandTokenByScanCodeRequest))]
[JsonSerializable(typeof(SklandOAuthGrantRequest))]
[JsonSerializable(typeof(SklandGenerateCredRequest))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(JsonElement))]
public partial class SklandJsonContext : JsonSerializerContext
{
}
