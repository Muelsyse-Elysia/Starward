using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Skland;

public sealed class SklandPlayerInfo
{
    [JsonPropertyName("status")]
    public SklandPlayerStatus? Status { get; set; }

    [JsonPropertyName("chars")]
    public List<SklandCharacter> Characters { get; set; } = [];

    [JsonPropertyName("charInfoMap")]
    public Dictionary<string, SklandCharacterInfo> CharacterInfoMap { get; set; } = [];

    [JsonPropertyName("equipmentInfoMap")]
    public Dictionary<string, SklandEquipmentInfo> EquipmentInfoMap { get; set; } = [];

    [JsonPropertyName("medal")]
    public SklandMedal? Medal { get; set; }

    [JsonPropertyName("routine")]
    public SklandRoutine? Routine { get; set; }

    [JsonPropertyName("campaign")]
    public SklandCampaign? Campaign { get; set; }

    [JsonPropertyName("tower")]
    public SklandTower? Tower { get; set; }

    [JsonPropertyName("recruit")]
    public List<SklandRecruit> Recruit { get; set; } = [];

    [JsonPropertyName("building")]
    public SklandBuilding? Building { get; set; }

    [JsonPropertyName("rogue")]
    public SklandRogue? Rogue { get; set; }

    [JsonPropertyName("rogueInfoMap")]
    public Dictionary<string, SklandRogueInfo> RogueInfoMap { get; set; } = [];

    [JsonPropertyName("manufactureFormulaInfoMap")]
    public Dictionary<string, SklandManufactureFormulaInfo> ManufactureFormulaInfoMap { get; set; } = [];

    [JsonPropertyName("activity")]
    public List<SklandActivity> Activities { get; set; } = [];

    [JsonPropertyName("activityInfoMap")]
    public Dictionary<string, SklandActivityInfo> ActivityInfoMap { get; set; } = [];

    [JsonPropertyName("sandbox")]
    public List<SklandSandbox> Sandbox { get; set; } = [];

    [JsonPropertyName("bossRush")]
    public List<SklandBossRush> BossRush { get; set; } = [];

    [JsonPropertyName("stageInfoMap")]
    public Dictionary<string, SklandStageInfo> StageInfoMap { get; set; } = [];

    [JsonPropertyName("towerInfoMap")]
    public Dictionary<string, SklandTowerInfo> TowerInfoMap { get; set; } = [];

    [JsonPropertyName("campaignInfoMap")]
    public Dictionary<string, SklandCampaignInfo> CampaignInfoMap { get; set; } = [];

    [JsonPropertyName("campaignZoneInfoMap")]
    public Dictionary<string, SklandCampaignZoneInfo> CampaignZoneInfoMap { get; set; } = [];
}


public sealed class SklandPlayerStatus
{
    [JsonPropertyName("uid")]
    public string? Uid { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("avatar")]
    public SklandAvatar? Avatar { get; set; }

    [JsonPropertyName("registerTs")]
    public long RegisterTimestamp { get; set; }

    [JsonPropertyName("mainStageProgress")]
    public string? MainStageProgress { get; set; }

    [JsonPropertyName("ap")]
    public SklandAp? Ap { get; set; }

    [JsonPropertyName("charCnt")]
    public int CharacterCount { get; set; }

    [JsonPropertyName("furnitureCnt")]
    public int FurnitureCount { get; set; }

    [JsonPropertyName("skinCnt")]
    public int SkinCount { get; set; }

    [JsonPropertyName("lastOnlineTs")]
    public long LastOnlineTimestamp { get; set; }
}


public sealed class SklandAvatar
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }
}


public sealed class SklandAp
{
    [JsonPropertyName("current")]
    public int Current { get; set; }

    [JsonPropertyName("max")]
    public int Max { get; set; }

    [JsonPropertyName("lastApAddTime")]
    public long LastApAddTime { get; set; }

    [JsonPropertyName("completeRecoveryTime")]
    public long CompleteRecoveryTime { get; set; }
}


public sealed class SklandCharacter
{
    [JsonPropertyName("charId")]
    public string CharId { get; set; } = "";

    [JsonPropertyName("skinId")]
    public string? SkinId { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("evolvePhase")]
    public int EvolvePhase { get; set; }

    [JsonPropertyName("potentialRank")]
    public int PotentialRank { get; set; }

    [JsonPropertyName("mainSkillLvl")]
    public int MainSkillLevel { get; set; }

    [JsonPropertyName("skills")]
    public List<SklandSkill> Skills { get; set; } = [];

    [JsonPropertyName("equip")]
    public List<SklandEquip> Equipments { get; set; } = [];

    [JsonPropertyName("favorPercent")]
    public int FavorPercent { get; set; }

    [JsonPropertyName("defaultSkillId")]
    public string? DefaultSkillId { get; set; }

    [JsonPropertyName("defaultEquipId")]
    public string? DefaultEquipId { get; set; }

    [JsonPropertyName("gainTime")]
    public long GainTime { get; set; }

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; }

    [JsonPropertyName("sortId")]
    public int SortId { get; set; }
}


public sealed class SklandSkill
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("specializeLevel")]
    public int SpecializeLevel { get; set; }
}


public sealed class SklandEquip
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("locked")]
    public bool Locked { get; set; }
}


public sealed class SklandCharacterInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; }

    [JsonPropertyName("profession")]
    public string? Profession { get; set; }
}


public sealed class SklandEquipmentInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("typeIcon")]
    public string? TypeIcon { get; set; }

    [JsonPropertyName("shiningColor")]
    public string? ShiningColor { get; set; }
}


public sealed class SklandBaseCount
{
    [JsonPropertyName("current")]
    public int Current { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }
}


public sealed class SklandMedal
{
    [JsonPropertyName("total")]
    public int Total { get; set; }
}


public sealed class SklandRoutine
{
    [JsonPropertyName("daily")]
    public SklandBaseCount? Daily { get; set; }

    [JsonPropertyName("weekly")]
    public SklandBaseCount? Weekly { get; set; }
}


public sealed class SklandCampaign
{
    [JsonPropertyName("records")]
    public List<SklandCampaignRecord> Records { get; set; } = [];

    [JsonPropertyName("reward")]
    public SklandBaseCount? Reward { get; set; }
}


public sealed class SklandCampaignRecord
{
    [JsonPropertyName("campaignId")]
    public string CampaignId { get; set; } = "";

    [JsonPropertyName("maxKills")]
    public int MaxKills { get; set; }
}


public sealed class SklandTower
{
    [JsonPropertyName("records")]
    public List<SklandTowerRecord> Records { get; set; } = [];

    [JsonPropertyName("reward")]
    public SklandTowerReward? Reward { get; set; }
}


public sealed class SklandTowerRecord
{
    [JsonPropertyName("towerId")]
    public string TowerId { get; set; } = "";

    [JsonPropertyName("best")]
    public int Best { get; set; }
}


public sealed class SklandTowerReward
{
    [JsonPropertyName("higherItem")]
    public SklandBaseCount? HigherItem { get; set; }

    [JsonPropertyName("lowerItem")]
    public SklandBaseCount? LowerItem { get; set; }

    [JsonPropertyName("termTs")]
    public long TermTimestamp { get; set; }
}


public sealed class SklandRogue
{
    [JsonPropertyName("records")]
    public List<SklandRogueRecord> Records { get; set; } = [];
}


public sealed class SklandRogueRecord
{
    [JsonPropertyName("rogueId")]
    public string RogueId { get; set; } = "";

    [JsonPropertyName("bank")]
    public SklandBaseCount? Bank { get; set; }

    [JsonPropertyName("relicCnt")]
    public int RelicCount { get; set; }

    [JsonPropertyName("clearTime")]
    public int ClearTime { get; set; }

    [JsonPropertyName("bpLevel")]
    public int BattlePassLevel { get; set; }

    [JsonPropertyName("medal")]
    public SklandBaseCount? Medal { get; set; }
}


public sealed class SklandRogueInfo
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("sort")]
    public int Sort { get; set; }
}


public sealed class SklandActivity
{
    [JsonPropertyName("actId")]
    public string ActId { get; set; } = "";

    [JsonPropertyName("actReplicaId")]
    public string? ActReplicaId { get; set; }

    [JsonPropertyName("zones")]
    public List<SklandActivityZone> Zones { get; set; } = [];
}


public sealed class SklandActivityZone
{
    [JsonPropertyName("zoneId")]
    public string ZoneId { get; set; } = "";

    [JsonPropertyName("zoneReplicaId")]
    public string? ZoneReplicaId { get; set; }

    [JsonPropertyName("clearedStage")]
    public int ClearedStage { get; set; }

    [JsonPropertyName("totalStage")]
    public int TotalStage { get; set; }
}


public sealed class SklandActivityInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}


public sealed class SklandSandbox
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("maxDay")]
    public int MaxDay { get; set; }

    [JsonPropertyName("maxDayChallenge")]
    public int MaxDayChallenge { get; set; }

    [JsonPropertyName("mainQuest")]
    public int MainQuest { get; set; }

    [JsonPropertyName("subQuest")]
    public List<SklandSandboxSubQuest> SubQuest { get; set; } = [];

    [JsonPropertyName("baseLv")]
    public int BaseLevel { get; set; }

    [JsonPropertyName("unlockNode")]
    public int UnlockNode { get; set; }

    [JsonPropertyName("enemyKill")]
    public int EnemyKill { get; set; }
}


public sealed class SklandSandboxSubQuest
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("done")]
    public bool Done { get; set; }
}


public sealed class SklandBossRush
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("record")]
    public SklandBossRushRecord? Record { get; set; }
}


public sealed class SklandBossRushRecord
{
    [JsonPropertyName("played")]
    public bool Played { get; set; }

    [JsonPropertyName("stageId")]
    public string? StageId { get; set; }

    [JsonPropertyName("difficulty")]
    public string? Difficulty { get; set; }
}


public sealed class SklandStageInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("zoneId")]
    public string? ZoneId { get; set; }
}


public sealed class SklandTowerInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("subName")]
    public string? SubName { get; set; }
}


public sealed class SklandCampaignInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("campaignZoneId")]
    public string? CampaignZoneId { get; set; }
}


public sealed class SklandCampaignZoneInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}


public sealed class SklandRecruit
{
    [JsonPropertyName("startTs")]
    public long StartTimestamp { get; set; }

    [JsonPropertyName("finishTs")]
    public long FinishTimestamp { get; set; }

    [JsonPropertyName("state")]
    public int State { get; set; }
}


public sealed class SklandManufactureFormulaInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("itemId")]
    public string? ItemId { get; set; }

    [JsonPropertyName("weight")]
    public int Weight { get; set; }

    [JsonPropertyName("costPoint")]
    public int CostPoint { get; set; }
}


public sealed class SklandCardsData
{
    [JsonPropertyName("list")]
    public List<SklandGameCard> List { get; set; } = [];

    public SklandGameCardArknights? Arknights => List.FirstOrDefault(x => x.Arknights is not null)?.Arknights;
}


public sealed class SklandGameCard
{
    [JsonPropertyName("arknights")]
    public SklandGameCardArknights? Arknights { get; set; }
}


public sealed class SklandGameCardArknights
{
    [JsonPropertyName("charCnt")]
    public int CharacterCount { get; set; }

    [JsonPropertyName("furnitureCnt")]
    public int FurnitureCount { get; set; }

    [JsonPropertyName("skinCnt")]
    public int SkinCount { get; set; }
}


public sealed class SklandBuilding
{
    [JsonPropertyName("labor")]
    public SklandLabor? Labor { get; set; }

    [JsonPropertyName("dormitories")]
    public List<SklandDormitory> Dormitories { get; set; } = [];

    [JsonPropertyName("manufactures")]
    public List<SklandManufacture> Manufactures { get; set; } = [];

    [JsonPropertyName("tradings")]
    public List<SklandTrading> Tradings { get; set; } = [];

    [JsonPropertyName("tiredChars")]
    public List<SklandTiredChar> TiredCharacters { get; set; } = [];

    [JsonPropertyName("meeting")]
    public SklandMeeting? Meeting { get; set; }

    [JsonPropertyName("hire")]
    public SklandHire? Hire { get; set; }
}


public sealed class SklandLabor
{
    [JsonPropertyName("maxValue")]
    public int MaxValue { get; set; }

    [JsonPropertyName("value")]
    public int Value { get; set; }

    [JsonPropertyName("lastUpdateTime")]
    public long LastUpdateTime { get; set; }

    [JsonPropertyName("remainSecs")]
    public int RemainSeconds { get; set; }
}


public sealed class SklandDormitory
{
    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("chars")]
    public List<SklandBuildingChar> Characters { get; set; } = [];
}


public sealed class SklandManufacture
{
    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("chars")]
    public List<SklandBuildingChar> Characters { get; set; } = [];

    [JsonPropertyName("completeWorkTime")]
    public long CompleteWorkTime { get; set; }

    [JsonPropertyName("lastUpdateTime")]
    public long LastUpdateTime { get; set; }

    [JsonPropertyName("formulaId")]
    public string FormulaId { get; set; } = "";

    [JsonPropertyName("capacity")]
    public int Capacity { get; set; }

    [JsonPropertyName("complete")]
    public int Complete { get; set; }

    [JsonPropertyName("speed")]
    public double Speed { get; set; }
}


public sealed class SklandTrading
{
    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("chars")]
    public List<SklandBuildingChar> Characters { get; set; } = [];

    [JsonPropertyName("stock")]
    public List<JsonElement> Stock { get; set; } = [];

    [JsonPropertyName("stockLimit")]
    public int StockLimit { get; set; }
}


public sealed class SklandTiredChar
{
    [JsonPropertyName("charId")]
    public string? CharId { get; set; }
}


public sealed class SklandMeeting
{
    [JsonPropertyName("clue")]
    public SklandClue? Clue { get; set; }
}


public sealed class SklandClue
{
    [JsonPropertyName("own")]
    public int Own { get; set; }

    [JsonPropertyName("received")]
    public int Received { get; set; }

    [JsonPropertyName("board")]
    public List<string> Board { get; set; } = [];

    [JsonPropertyName("sharing")]
    public bool Sharing { get; set; }

    [JsonPropertyName("shareCompleteTime")]
    public long ShareCompleteTime { get; set; }
}


public sealed class SklandHire
{
    [JsonPropertyName("refreshCount")]
    public int RefreshCount { get; set; }

    [JsonPropertyName("completeWorkTime")]
    public long CompleteWorkTime { get; set; }
}


public sealed class SklandBuildingChar
{
    [JsonPropertyName("charId")]
    public string? CharId { get; set; }
}
