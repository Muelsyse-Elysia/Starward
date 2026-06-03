// 文件说明：GachaLogJsonContext 上下文模型，集中保存一次任务或流程运行所需的状态。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha.Genshin;
using Starward.Core.Gacha.Arknights;
using Starward.Core.Gacha.StarRail;
using Starward.Core.Gacha.ZZZ;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha;


[JsonSerializable(typeof(miHoYoApiWrapper<GachaLogResult<GachaLogItem>>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GachaLogResult<StarRailGachaItem>>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GachaLogResult<GenshinGachaItem>>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GachaLogResult<ZZZGachaItem>>))]
[JsonSerializable(typeof(ArknightsApiWrapper<List<ArknightsGachaCategory>>))]
[JsonSerializable(typeof(ArknightsApiWrapper<ArknightsGachaHistoryResult>))]
[JsonSerializable(typeof(ArknightsApiWrapper<ArknightsRoleInfo>))]
[JsonSerializable(typeof(List<ArknightsGachaCategory>))]
[JsonSerializable(typeof(ArknightsGachaHistoryResult))]
[JsonSerializable(typeof(ArknightsRoleInfo))]
[JsonSerializable(typeof(EndfieldConfirmServerRequest))]
[JsonSerializable(typeof(EndfieldQueryRoleListRequest))]
[JsonSerializable(typeof(EndfieldOAuthGrantRequest))]
[JsonSerializable(typeof(EndfieldOAuthGrantData))]
[JsonSerializable(typeof(EndfieldBindingListData))]
[JsonSerializable(typeof(EndfieldU8TokenByUidRequest))]
[JsonSerializable(typeof(EndfieldU8TokenData))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(EndfieldRoleInfo))]
[JsonSerializable(typeof(EndfieldGachaResult<EndfieldCharacterGachaItem>))]
[JsonSerializable(typeof(EndfieldGachaResult<EndfieldWeaponGachaItem>))]
[JsonSerializable(typeof(List<EndfieldWeaponPool>))]
[JsonSerializable(typeof(Dictionary<string, ArknightsCharacterInfo>))]
[JsonSerializable(typeof(ArknightsGachaTable))]
[JsonSerializable(typeof(List<ArknightsGachaPool>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GenshinBeyondGachaResult>))]
[JsonSerializable(typeof(miHoYoApiWrapper<GenshinGachaWiki>))]
[JsonSerializable(typeof(miHoYoApiWrapper<StarRailGachaWiki>))]
[JsonSerializable(typeof(miHoYoApiWrapper<StarRailGachaInfoWrapper>))]
[JsonSerializable(typeof(miHoYoApiWrapper<ZZZGachaWiki>))]
[JsonSerializable(typeof(List<GenshinBeyondGachaInfo>))]
internal partial class GachaLogJsonContext : JsonSerializerContext
{

}
