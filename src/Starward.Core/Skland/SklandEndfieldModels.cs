using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Skland;

public sealed class SklandEndfieldCardData
{
    [JsonPropertyName("detail")]
    public SklandEndfieldCard? Detail { get; set; }
}


public sealed class SklandEndfieldCard
{
    [JsonPropertyName("base")]
    public SklandEndfieldPlayerBase Base { get; set; } = new();

    [JsonPropertyName("chars")]
    public List<SklandEndfieldCharacter> Characters { get; set; } = [];

    [JsonPropertyName("achieve")]
    public SklandEndfieldAchieve Achieve { get; set; } = new();

    [JsonPropertyName("spaceShip")]
    public SklandEndfieldSpaceShip SpaceShip { get; set; } = new();

    [JsonPropertyName("domain")]
    public List<SklandEndfieldDomain> Domain { get; set; } = [];

    [JsonPropertyName("dungeon")]
    public SklandEndfieldDungeon Dungeon { get; set; } = new();

    [JsonPropertyName("bpSystem")]
    public SklandEndfieldBpSystem BpSystem { get; set; } = new();

    [JsonPropertyName("dailyMission")]
    public SklandEndfieldDailyMission DailyMission { get; set; } = new();

    [JsonPropertyName("weeklyMission")]
    public SklandEndfieldWeeklyMission WeeklyMission { get; set; } = new();

    [JsonPropertyName("config")]
    public SklandEndfieldUserConfig Config { get; set; } = new();

    [JsonPropertyName("currentTs")]
    public string? CurrentTs { get; set; }

    [JsonPropertyName("quickaccess")]
    public List<SklandEndfieldQuickAccess> QuickAccess { get; set; } = [];
}


public sealed class SklandEndfieldPlayerBase
{
    [JsonPropertyName("serverName")]
    public string? ServerName { get; set; }

    [JsonPropertyName("roleId")]
    public string? RoleId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("createTime")]
    public string? CreateTime { get; set; }

    [JsonPropertyName("saveTime")]
    public string? SaveTime { get; set; }

    [JsonPropertyName("lastLoginTime")]
    public string? LastLoginTime { get; set; }

    [JsonPropertyName("exp")]
    public int Exp { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("worldLevel")]
    public int WorldLevel { get; set; }

    [JsonPropertyName("gender")]
    public int Gender { get; set; }

    [JsonPropertyName("avatarUrl")]
    public string? AvatarUrl { get; set; }

    [JsonPropertyName("mainMission")]
    public SklandEndfieldMainMission MainMission { get; set; } = new();

    [JsonPropertyName("charNum")]
    public int CharacterCount { get; set; }

    [JsonPropertyName("weaponNum")]
    public int WeaponCount { get; set; }

    [JsonPropertyName("docNum")]
    public int DocumentCount { get; set; }
}


public sealed class SklandEndfieldMainMission
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}


public sealed class SklandEndfieldKeyValuePair
{
    [JsonPropertyName("key")]
    public string? Key { get; set; }

    [JsonPropertyName("value")]
    public string? Value { get; set; }
}


public sealed class SklandEndfieldSkill
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("type")]
    public SklandEndfieldKeyValuePair Type { get; set; } = new();

    [JsonPropertyName("property")]
    public SklandEndfieldKeyValuePair Property { get; set; } = new();

    [JsonPropertyName("iconUrl")]
    public string? IconUrl { get; set; }

    [JsonPropertyName("desc")]
    public string? Description { get; set; }

    [JsonPropertyName("descParams")]
    public Dictionary<string, JsonElement> DescriptionParameters { get; set; } = [];

    [JsonPropertyName("descLevelParams")]
    public Dictionary<string, JsonElement> DescriptionLevelParameters { get; set; } = [];
}


public sealed class SklandEndfieldCharData
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("avatarSqUrl")]
    public string? AvatarSquareUrl { get; set; }

    [JsonPropertyName("avatarRtUrl")]
    public string? AvatarRectangleUrl { get; set; }

    [JsonPropertyName("rarity")]
    public SklandEndfieldKeyValuePair Rarity { get; set; } = new();

    [JsonPropertyName("profession")]
    public SklandEndfieldKeyValuePair Profession { get; set; } = new();

    [JsonPropertyName("property")]
    public SklandEndfieldKeyValuePair Property { get; set; } = new();

    [JsonPropertyName("weaponType")]
    public SklandEndfieldKeyValuePair WeaponType { get; set; } = new();

    [JsonPropertyName("skills")]
    public List<SklandEndfieldSkill> Skills { get; set; } = [];

    [JsonPropertyName("labelType")]
    public string? LabelType { get; set; }

    [JsonPropertyName("illustrationUrl")]
    public string? IllustrationUrl { get; set; }

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = [];
}


public sealed class SklandEndfieldUserSkill
{
    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("unlockTs")]
    public string? UnlockTs { get; set; }
}


public sealed class SklandEndfieldEquipSuit
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("skillId")]
    public string? SkillId { get; set; }

    [JsonPropertyName("skillDesc")]
    public string? SkillDescription { get; set; }

    [JsonPropertyName("skillDescParams")]
    public Dictionary<string, string> SkillDescriptionParameters { get; set; } = [];
}


public sealed class SklandEndfieldEquipData
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("iconUrl")]
    public string? IconUrl { get; set; }

    [JsonPropertyName("rarity")]
    public SklandEndfieldKeyValuePair Rarity { get; set; } = new();

    [JsonPropertyName("type")]
    public SklandEndfieldKeyValuePair Type { get; set; } = new();

    [JsonPropertyName("level")]
    public SklandEndfieldKeyValuePair Level { get; set; } = new();

    [JsonPropertyName("properties")]
    public List<string> Properties { get; set; } = [];

    [JsonPropertyName("isAccessory")]
    public bool IsAccessory { get; set; }

    [JsonPropertyName("suit")]
    public SklandEndfieldEquipSuit? Suit { get; set; }

    [JsonPropertyName("function")]
    public string? Function { get; set; }

    [JsonPropertyName("pkg")]
    public string? Package { get; set; }

    [JsonPropertyName("mainEntry")]
    public SklandEndfieldKeyValuePair MainEntry { get; set; } = new();

    [JsonPropertyName("mainEntryValue")]
    public string? MainEntryValue { get; set; }

    [JsonPropertyName("subEntries")]
    public List<JsonElement> SubEntries { get; set; } = [];
}


public sealed class SklandEndfieldEquip
{
    [JsonPropertyName("equipId")]
    public string? EquipId { get; set; }

    [JsonPropertyName("equipData")]
    public SklandEndfieldEquipData EquipData { get; set; } = new();
}


public sealed class SklandEndfieldTacticalItemData
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("iconUrl")]
    public string? IconUrl { get; set; }

    [JsonPropertyName("rarity")]
    public SklandEndfieldKeyValuePair Rarity { get; set; } = new();

    [JsonPropertyName("activeEffectType")]
    public SklandEndfieldKeyValuePair ActiveEffectType { get; set; } = new();

    [JsonPropertyName("activeEffect")]
    public string? ActiveEffect { get; set; }

    [JsonPropertyName("passiveEffect")]
    public string? PassiveEffect { get; set; }
}


public sealed class SklandEndfieldTacticalItem
{
    [JsonPropertyName("tacticalItemId")]
    public string? TacticalItemId { get; set; }

    [JsonPropertyName("tacticalItemData")]
    public SklandEndfieldTacticalItemData TacticalItemData { get; set; } = new();
}


public sealed class SklandEndfieldWeaponData
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("iconUrl")]
    public string? IconUrl { get; set; }

    [JsonPropertyName("rarity")]
    public SklandEndfieldKeyValuePair Rarity { get; set; } = new();

    [JsonPropertyName("weaponType")]
    public SklandEndfieldKeyValuePair WeaponType { get; set; } = new();

    [JsonPropertyName("attrType")]
    public SklandEndfieldKeyValuePair AttributeType { get; set; } = new();

    [JsonPropertyName("desc")]
    public string? Description { get; set; }
}


public sealed class SklandEndfieldWeapon
{
    [JsonPropertyName("weaponData")]
    public SklandEndfieldWeaponData WeaponData { get; set; } = new();

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("refineLevel")]
    public int RefineLevel { get; set; }

    [JsonPropertyName("breakthroughLevel")]
    public int BreakthroughLevel { get; set; }

    [JsonPropertyName("gem")]
    public JsonElement? Gem { get; set; }
}


public sealed class SklandEndfieldCharacter
{
    [JsonPropertyName("charData")]
    public SklandEndfieldCharData CharData { get; set; } = new();

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("userSkills")]
    public Dictionary<string, SklandEndfieldUserSkill> UserSkills { get; set; } = [];

    [JsonPropertyName("bodyEquip")]
    public SklandEndfieldEquip? BodyEquip { get; set; }

    [JsonPropertyName("armEquip")]
    public SklandEndfieldEquip? ArmEquip { get; set; }

    [JsonPropertyName("firstAccessory")]
    public SklandEndfieldEquip? FirstAccessory { get; set; }

    [JsonPropertyName("secondAccessory")]
    public SklandEndfieldEquip? SecondAccessory { get; set; }

    [JsonPropertyName("tacticalItem")]
    public SklandEndfieldTacticalItem? TacticalItem { get; set; }

    [JsonPropertyName("evolvePhase")]
    public int EvolvePhase { get; set; }

    [JsonPropertyName("potentialLevel")]
    public int PotentialLevel { get; set; }

    [JsonPropertyName("weapon")]
    public SklandEndfieldWeapon Weapon { get; set; } = new();

    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [JsonPropertyName("ownTs")]
    public string? OwnTs { get; set; }
}


public sealed class SklandEndfieldAchieveDisplay
{
    [JsonPropertyName("type")]
    public int Type { get; set; }

    [JsonPropertyName("achieveMedalId")]
    public string? AchieveMedalId { get; set; }
}


public sealed class SklandEndfieldAchieve
{
    [JsonPropertyName("achieveMedals")]
    public List<JsonElement> AchieveMedals { get; set; } = [];

    [JsonPropertyName("display")]
    public SklandEndfieldAchieveDisplay Display { get; set; } = new();

    [JsonPropertyName("count")]
    public int Count { get; set; }
}


public sealed class SklandEndfieldRoomReport
{
    [JsonPropertyName("char")]
    public List<string> Characters { get; set; } = [];

    [JsonPropertyName("output")]
    public Dictionary<string, int> Output { get; set; } = [];

    [JsonPropertyName("createdTimeTs")]
    public string? CreatedTimeTs { get; set; }
}


public sealed class SklandEndfieldRoom
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("type")]
    public int Type { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("chars")]
    public List<JsonElement> Characters { get; set; } = [];

    [JsonPropertyName("reports")]
    public Dictionary<string, SklandEndfieldRoomReport>? Reports { get; set; }
}


public sealed class SklandEndfieldSpaceShip
{
    [JsonPropertyName("rooms")]
    public List<SklandEndfieldRoom> Rooms { get; set; } = [];
}


public sealed class SklandEndfieldSettlement
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("exp")]
    public string? Exp { get; set; }

    [JsonPropertyName("expToLevelUp")]
    public string? ExpToLevelUp { get; set; }

    [JsonPropertyName("remainMoney")]
    public string? RemainMoney { get; set; }

    [JsonPropertyName("moneyMax")]
    public string? MoneyMax { get; set; }

    [JsonPropertyName("officerCharIds")]
    public string? OfficerCharIds { get; set; }

    [JsonPropertyName("officerCharAvatar")]
    public string? OfficerCharAvatar { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}


public sealed class SklandEndfieldCollection
{
    [JsonPropertyName("levelId")]
    public string? LevelId { get; set; }

    [JsonPropertyName("puzzleCount")]
    public int PuzzleCount { get; set; }

    [JsonPropertyName("trchestCount")]
    public int TreasureChestCount { get; set; }

    [JsonPropertyName("pieceCount")]
    public int PieceCount { get; set; }

    [JsonPropertyName("blackboxCount")]
    public int BlackboxCount { get; set; }
}


public sealed class SklandEndfieldMoneyManager
{
    [JsonPropertyName("total")]
    public string? Total { get; set; }

    [JsonPropertyName("count")]
    public string? Count { get; set; }
}


public sealed class SklandEndfieldDomain
{
    [JsonPropertyName("domainId")]
    public string? DomainId { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("settlements")]
    public List<SklandEndfieldSettlement> Settlements { get; set; } = [];

    [JsonPropertyName("moneyMgr")]
    public SklandEndfieldMoneyManager? MoneyManager { get; set; }

    [JsonPropertyName("collections")]
    public List<SklandEndfieldCollection> Collections { get; set; } = [];

    [JsonPropertyName("factory")]
    public JsonElement? Factory { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}


public sealed class SklandEndfieldDungeon
{
    [JsonPropertyName("curStamina")]
    public string? CurrentStamina { get; set; }

    [JsonPropertyName("maxTs")]
    public string? MaxTimestamp { get; set; }

    [JsonPropertyName("maxStamina")]
    public string? MaxStamina { get; set; }
}


public sealed class SklandEndfieldBpSystem
{
    [JsonPropertyName("curLevel")]
    public int CurrentLevel { get; set; }

    [JsonPropertyName("maxLevel")]
    public int MaxLevel { get; set; }
}


public sealed class SklandEndfieldDailyMission
{
    [JsonPropertyName("dailyActivation")]
    public int DailyActivation { get; set; }

    [JsonPropertyName("maxDailyActivation")]
    public int MaxDailyActivation { get; set; }
}


public sealed class SklandEndfieldWeeklyMission
{
    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }
}


public sealed class SklandEndfieldUserConfig
{
    [JsonPropertyName("charSwitch")]
    public bool CharacterSwitch { get; set; }

    [JsonPropertyName("charIds")]
    public List<string> CharacterIds { get; set; } = [];
}


public sealed class SklandEndfieldQuickAccess
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("link")]
    public string? Link { get; set; }
}
