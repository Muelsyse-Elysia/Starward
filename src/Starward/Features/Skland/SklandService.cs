using Starward.Core.Skland;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.Skland;

internal sealed class SklandService
{
    private readonly SklandClient _client = AppConfig.GetService<SklandClient>();


    public async Task<string> CreateLoginScanUrlAsync(CancellationToken cancellationToken = default)
    {
        string scanId = await _client.CreateScanAsync(cancellationToken);
        return $"hypergryph://scan_login?scanId={Uri.EscapeDataString(scanId)}";
    }


    public async Task<SklandLoginResult> CompleteLoginAsync(string scanUrl, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        string scanId = GetScanId(scanUrl);
        progress?.Report("等待扫码确认...");
        string scanCode = await WaitScanCodeAsync(scanId, cancellationToken);
        progress?.Report("正在获取登录令牌...");
        string oauthToken = await _client.GetTokenByScanCodeAsync(scanCode, cancellationToken);
        progress?.Report("正在获取森空岛凭据...");
        string grantCode = await _client.GetGrantCodeAsync(oauthToken, cancellationToken);
        SklandCredential credential = await _client.GenerateCredentialByCodeAsync(grantCode, cancellationToken);
        progress?.Report("正在获取绑定角色...");
        SklandBindingData binding = await _client.GetBindingAsync(credential, cancellationToken);
        SklandBindingCharacter character = PickArknightsBinding(binding);
        string uid = character.Uid ?? throw new InvalidOperationException("Skland binding uid is empty.");
        progress?.Report("正在获取角色练度...");
        SklandPlayerInfo playerInfo = await _client.GetPlayerInfoAsync(credential, uid, cancellationToken);
        progress?.Report("正在获取收藏进度...");
        SklandCardsData cards = await _client.GetCardsAsync(credential, cancellationToken);
        return CreateResult(credential, uid, character, playerInfo, cards);
    }


    public async Task<SklandLoginResult> RefreshPlayerInfoAsync(SklandCredential credential, string uid, SklandBindingCharacter binding, CancellationToken cancellationToken = default)
    {
        SklandPlayerInfo playerInfo = await _client.GetPlayerInfoAsync(credential, uid, cancellationToken);
        SklandCardsData cards = await _client.GetCardsAsync(credential, cancellationToken);
        return CreateResult(credential, uid, binding, playerInfo, cards);
    }


    private async Task<string> WaitScanCodeAsync(string scanId, CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        while (true)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2), linked.Token);
                string? scanCode = await _client.GetScanCodeAsync(scanId, linked.Token);
                if (!string.IsNullOrWhiteSpace(scanCode))
                {
                    return scanCode;
                }
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("Skland scan login timed out.");
            }
        }
    }


    private static string GetScanId(string scanUrl)
    {
        if (!Uri.TryCreate(scanUrl, UriKind.Absolute, out Uri? uri))
        {
            throw new ArgumentException("Skland scan url is invalid.", nameof(scanUrl));
        }
        string query = uri.Query.TrimStart('?');
        foreach (string part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = part.Split('=', 2);
            if (pair.Length == 2 && string.Equals(pair[0], "scanId", StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(pair[1]);
            }
        }
        throw new ArgumentException("Skland scan url does not contain scanId.", nameof(scanUrl));
    }


    private static SklandBindingCharacter PickArknightsBinding(SklandBindingData binding)
    {
        var app = binding.List.FirstOrDefault(x => string.Equals(x.AppCode, "arknights", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Skland account does not have an Arknights CN binding.");
        var officialBindings = app.BindingList.Where(x => x.IsOfficial && !string.IsNullOrWhiteSpace(x.Uid)).ToList();
        if (!string.IsNullOrWhiteSpace(app.DefaultUid))
        {
            var match = officialBindings.FirstOrDefault(x => string.Equals(x.Uid, app.DefaultUid, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }
        return officialBindings.FirstOrDefault()
            ?? throw new InvalidOperationException("Skland account does not have an Arknights CN binding.");
    }


    private static SklandLoginResult CreateResult(SklandCredential credential, string uid, SklandBindingCharacter binding, SklandPlayerInfo playerInfo, SklandCardsData cards)
    {
        var characters = CreateCharacters(playerInfo);
        var overview = SklandOverview.From(uid, binding, playerInfo, cards, characters);
        return new SklandLoginResult(credential, uid, binding, playerInfo, cards, overview, characters);
    }


    private static List<SklandCharacterView> CreateCharacters(SklandPlayerInfo playerInfo)
    {
        var list = new List<SklandCharacterView>();
        foreach (var character in playerInfo.Characters)
        {
            if (string.IsNullOrWhiteSpace(character.CharId))
            {
                continue;
            }
            playerInfo.CharacterInfoMap.TryGetValue(character.CharId, out var info);
            SklandEquip? defaultEquip = null;
            SklandEquipmentInfo? defaultEquipInfo = null;
            if (!string.IsNullOrWhiteSpace(character.DefaultEquipId))
            {
                defaultEquip = character.Equipments.FirstOrDefault(x => string.Equals(x.Id, character.DefaultEquipId, StringComparison.OrdinalIgnoreCase));
                playerInfo.EquipmentInfoMap.TryGetValue(character.DefaultEquipId!, out defaultEquipInfo);
            }
            list.Add(new SklandCharacterView(character, info, defaultEquip, defaultEquipInfo));
        }
        return list.OrderByDescending(x => x.EvolvePhase)
                   .ThenByDescending(x => x.Level)
                   .ThenByDescending(x => x.Rarity)
                   .ThenByDescending(x => x.SpecializeTotal)
                   .ThenByDescending(x => x.MainSkillLevel)
                   .ThenByDescending(x => x.PotentialRank)
                   .ThenByDescending(x => x.FavorPercent)
                   .ThenBy(x => x.Name, StringComparer.CurrentCulture)
                   .ToList();
    }
}


internal sealed record SklandLoginResult(SklandCredential Credential, string Uid, SklandBindingCharacter Binding, SklandPlayerInfo PlayerInfo, SklandCardsData Cards, SklandOverview Overview, List<SklandCharacterView> Characters)
{
    public List<SklandStatItem> CollectionStats => CreateCollectionStats();

    public List<SklandStatItem> RealtimeStats => CreateRealtimeStats();

    public List<SklandStatItem> BuildingStats => CreateBuildingStats();

    public List<SklandGameDataSection> GameDataSections => CreateGameDataSections();

    private List<SklandStatItem> CreateCollectionStats()
    {
        var status = PlayerInfo.Status;
        var card = Cards.Arknights;
        return
        [
            new("作战进度", string.IsNullOrWhiteSpace(status?.MainStageProgress) ? "-" : status!.MainStageProgress!, "#4CC9F0"),
            new("雇佣干员", GetCardCount(card?.CharacterCount, status?.CharacterCount, Characters.Count).ToString(), "#BDB2FF"),
            new("时装数量", GetCardCount(card?.SkinCount, status?.SkinCount, 0).ToString(), "#F72585"),
            new("家具保有", GetCardCount(card?.FurnitureCount, status?.FurnitureCount, 0).ToString(), "#FFD166"),
            new("蚀刻章", (PlayerInfo.Medal?.Total ?? 0).ToString(), "#9BF6FF"),
        ];
    }

    private List<SklandStatItem> CreateRealtimeStats()
    {
        var ap = PlayerInfo.Status?.Ap;
        string apText = ap is null ? "-" : $"{CalculateAp(ap)}/{ap.Max}";
        string recruitText = FormatRecruitProgress(PlayerInfo.Recruit);
        return
        [
            new("理智", apText, "#FFFFFF", ap?.CompleteRecoveryTime > 0 && CalculateAp(ap) < ap.Max ? $"{DateTimeOffset.FromUnixTimeSeconds(ap.CompleteRecoveryTime).LocalDateTime:HH:mm} 恢复" : "理智已全部恢复"),
            new("日常", FormatCount(PlayerInfo.Routine?.Daily), "#67E8A5"),
            new("周常", FormatCount(PlayerInfo.Routine?.Weekly), "#67C8FF"),
            new("剿灭", FormatCount(PlayerInfo.Campaign?.Reward), "#FFDD66"),
            new("公开招募", recruitText, "#FFFFFF"),
            new("保全派驻", FormatCount(PlayerInfo.Tower?.Reward?.HigherItem), "#FFFFFF"),
        ];
    }

    private List<SklandStatItem> CreateBuildingStats()
    {
        var building = PlayerInfo.Building;
        var labor = building?.Labor;
        int laborNow = labor is null ? 0 : CalculateLabor(labor);
        int dormCurrent = building?.Dormitories.Sum(x => x.Characters.Count) ?? 0;
        int dormTotal = building?.Dormitories.Count * 5 ?? 0;
        int tradingCurrent = building?.Tradings.Sum(x => x.Stock.Count) ?? 0;
        int tradingTotal = building?.Tradings.Sum(x => x.StockLimit) ?? 0;
        var manufacture = CalculateManufactureStock(PlayerInfo);
        string clueText = FormatClueProgress(building?.Meeting?.Clue);
        return
        [
            new("无人机", labor is null ? "-" : $"{laborNow}/{labor.MaxValue}", "#C084FC"),
            new("休息进度", dormTotal == 0 ? "-" : $"{dormCurrent}/{dormTotal}", "#67E8A5"),
            new("订单进度", tradingTotal == 0 ? "-" : $"{tradingCurrent}/{tradingTotal}", "#67C8FF"),
            new("制造进度", manufacture.Total == 0 ? "-" : $"{manufacture.Current}/{manufacture.Total}", "#FFDD66"),
            new("干员疲劳", (building?.TiredCharacters.Count ?? 0).ToString(), "#FF6B6B"),
            new("线索收集", clueText, "#FF9F68"),
        ];
    }

    private List<SklandGameDataSection> CreateGameDataSections()
    {
        return
        [
            new("SideStory", "活动关卡记录", CreateActivityRecords()),
            new("集成战略", "肉鸽主题记录", CreateRogueRecords()),
            new("生息演算", "驻留玩法记录", CreateSandboxRecords()),
            new("保全派驻", "保全作战记录", CreateTowerRecords()),
            new("剿灭作战", "剿灭作战记录", CreateCampaignRecords()),
            new("引航者试炼", "限时试炼记录", CreateBossRushRecords()),
        ];
    }

    private List<SklandGameDataRecord> CreateActivityRecords()
    {
        var activities = PlayerInfo.Activities
            .Where(x => IsSideStoryActivity(x.ActId))
            .OrderByDescending(x => GetActivitySortNumber(x.ActId))
            .ThenBy(x => x.ActId, StringComparer.CurrentCulture)
            .ToList();
        if (activities.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回 SideStory 记录")];
        }
        return [.. activities.Select(x =>
        {
            int cleared = x.Zones.Sum(z => z.ClearedStage);
            int total = x.Zones.Sum(z => z.TotalStage);
            string name = PlayerInfo.ActivityInfoMap.GetValueOrDefault(x.ActId)?.Name ?? x.ActId;
            return new SklandGameDataRecord(name, total > 0 ? $"已完成 {cleared}/{total}" : "无关卡进度");
        })];
    }

    private static bool IsSideStoryActivity(string activityId)
    {
        return activityId.Contains("side", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetActivitySortNumber(string activityId)
    {
        string digits = new(activityId.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out int value) ? value : 0;
    }

    private List<SklandGameDataRecord> CreateRogueRecords()
    {
        var records = PlayerInfo.Rogue?.Records ?? [];
        if (records.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回集成战略记录")];
        }
        return [.. records
            .Select(x => new { Record = x, Info = PlayerInfo.RogueInfoMap.GetValueOrDefault(x.RogueId) })
            .OrderBy(x => x.Info?.Sort ?? int.MaxValue)
            .ThenBy(x => x.Record.RogueId, StringComparer.CurrentCulture)
            .Select(x => new SklandGameDataRecord(
                string.IsNullOrWhiteSpace(x.Info?.Name) ? x.Record.RogueId : x.Info!.Name!,
                $"通关 {x.Record.ClearTime} · 奖励等级 {x.Record.BattlePassLevel} · 藏品 {x.Record.RelicCount} · 蚀刻章 {FormatCount(x.Record.Medal)}"))];
    }

    private List<SklandGameDataRecord> CreateSandboxRecords()
    {
        if (PlayerInfo.Sandbox.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回生息演算记录")];
        }
        return [.. PlayerInfo.Sandbox.Select(x =>
        {
            int doneSubQuest = x.SubQuest.Count(q => q.Done);
            string name = string.IsNullOrWhiteSpace(x.Name) ? x.Id : x.Name!;
            return new SklandGameDataRecord(name, $"最高天数 {x.MaxDay} · 挑战 {x.MaxDayChallenge} · 支线 {doneSubQuest}/{x.SubQuest.Count} · 基地 Lv.{x.BaseLevel}");
        })];
    }

    private List<SklandGameDataRecord> CreateTowerRecords()
    {
        var records = PlayerInfo.Tower?.Records ?? [];
        if (records.Count == 0)
        {
            return [new("奖励进度", $"高级 {FormatCount(PlayerInfo.Tower?.Reward?.HigherItem)} · 常规 {FormatCount(PlayerInfo.Tower?.Reward?.LowerItem)}")];
        }
        return [.. records
            .OrderBy(x => x.TowerId, StringComparer.CurrentCulture)
            .Select(x =>
            {
                var info = PlayerInfo.TowerInfoMap.GetValueOrDefault(x.TowerId);
                string name = info is null ? x.TowerId : string.IsNullOrWhiteSpace(info.SubName) ? info.Name ?? x.TowerId : $"{info.Name} · {info.SubName}";
                return new SklandGameDataRecord(name, $"最高进度 {x.Best}");
            })];
    }

    private List<SklandGameDataRecord> CreateCampaignRecords()
    {
        var records = PlayerInfo.Campaign?.Records ?? [];
        if (records.Count == 0)
        {
            return [new("奖励进度", FormatCount(PlayerInfo.Campaign?.Reward))];
        }
        return [.. records
            .OrderBy(x => x.CampaignId, StringComparer.CurrentCulture)
            .Select(x =>
            {
                var info = PlayerInfo.CampaignInfoMap.GetValueOrDefault(x.CampaignId);
                string name = info?.Name ?? x.CampaignId;
                string zoneName = string.IsNullOrWhiteSpace(info?.CampaignZoneId) ? "" : PlayerInfo.CampaignZoneInfoMap.GetValueOrDefault(info!.CampaignZoneId!)?.Name ?? "";
                string title = string.IsNullOrWhiteSpace(zoneName) ? name : $"{zoneName} · {name}";
                return new SklandGameDataRecord(title, $"最高击杀 {x.MaxKills}");
            })];
    }

    private List<SklandGameDataRecord> CreateBossRushRecords()
    {
        if (PlayerInfo.BossRush.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回引航者试炼记录")];
        }
        return [.. PlayerInfo.BossRush.Select(x =>
        {
            string stageName = "未游玩";
            if (!string.IsNullOrWhiteSpace(x.Record?.StageId))
            {
                var stage = PlayerInfo.StageInfoMap.GetValueOrDefault(x.Record!.StageId!);
                stageName = stage is null ? x.Record.StageId! : string.IsNullOrWhiteSpace(stage.Code) ? stage.Name ?? x.Record.StageId! : $"{stage.Code} {stage.Name}";
            }
            string played = x.Record?.Played is true ? "已游玩" : "未游玩";
            string difficulty = string.IsNullOrWhiteSpace(x.Record?.Difficulty) ? "-" : x.Record!.Difficulty!;
            return new SklandGameDataRecord(x.Id, $"{played} · {stageName} · 难度 {difficulty}");
        })];
    }

    private static string FormatCount(SklandBaseCount? count)
    {
        return count is null ? "-" : $"{count.Current}/{count.Total}";
    }

    private static int GetCardCount(int? cardValue, int? statusValue, int fallback)
    {
        if (cardValue is > 0)
        {
            return cardValue.Value;
        }
        if (statusValue is > 0)
        {
            return statusValue.Value;
        }
        return fallback;
    }

    private static string FormatRecruitProgress(List<SklandRecruit> recruit)
    {
        if (recruit.Count == 0)
        {
            return "-";
        }
        long now = DateTimeOffset.Now.ToUnixTimeSeconds();
        int total = recruit.Count(x => x.State != 0);
        int finished = recruit.Count(x => x.State == 2 && ToUnixSeconds(x.FinishTimestamp) <= now && x.FinishTimestamp > 0);
        return total == 0 ? "0/0" : $"{finished}/{total}";
    }

    private static string FormatClueProgress(SklandClue? clue)
    {
        if (clue is null)
        {
            return "未建造";
        }
        return clue.Sharing ? "交流中" : $"{clue.Board.Count}/7";
    }

    private static SklandBaseCount CalculateManufactureStock(SklandPlayerInfo playerInfo)
    {
        int total = 0;
        int current = 0;
        long now = DateTimeOffset.Now.ToUnixTimeSeconds();
        foreach (var manufacture in playerInfo.Building?.Manufactures ?? [])
        {
            if (string.IsNullOrWhiteSpace(manufacture.FormulaId) || !playerInfo.ManufactureFormulaInfoMap.TryGetValue(manufacture.FormulaId, out var formula) || formula.Weight <= 0)
            {
                continue;
            }
            int max = manufacture.Capacity / formula.Weight;
            total += max;
            if (max <= 0)
            {
                continue;
            }
            if (now >= manufacture.CompleteWorkTime || formula.CostPoint <= 0 || manufacture.Speed <= 0)
            {
                current += max;
                continue;
            }
            double elapsed = Math.Max(0, now - manufacture.LastUpdateTime);
            double costTime = formula.CostPoint / manufacture.Speed;
            double processed = (manufacture.CompleteWorkTime - manufacture.LastUpdateTime) / (costTime / manufacture.Speed);
            double fractionalProcessed = processed - Math.Truncate(processed);
            int additional = (int)Math.Max(0, (elapsed - fractionalProcessed * costTime) / costTime);
            current += Math.Clamp(manufacture.Complete + additional + 1, 0, max);
        }
        return new() { Current = current, Total = total };
    }

    private static long ToUnixSeconds(long timestamp)
    {
        return timestamp > 10_000_000_000 ? timestamp / 1000 : timestamp;
    }

    private static int CalculateAp(SklandAp ap)
    {
        if (ap.Max <= 0)
        {
            return ap.Current;
        }
        if (ap.CompleteRecoveryTime <= 0)
        {
            return Math.Min(ap.Current, ap.Max);
        }
        double secondsToFull = ap.CompleteRecoveryTime - DateTimeOffset.Now.ToUnixTimeSeconds();
        int value = ap.Max - (int)Math.Ceiling(secondsToFull / 360D);
        return Math.Clamp(value, ap.Current, ap.Max);
    }

    private static int CalculateLabor(SklandLabor labor)
    {
        if (labor.Value >= labor.MaxValue || labor.RemainSeconds <= 0 || labor.MaxValue <= labor.Value)
        {
            return Math.Min(labor.Value, labor.MaxValue);
        }
        double elapsed = DateTimeOffset.Now.ToUnixTimeSeconds() - labor.LastUpdateTime;
        double increment = elapsed / (labor.RemainSeconds / (double)(labor.MaxValue - labor.Value));
        return Math.Clamp((int)(labor.Value + increment), labor.Value, labor.MaxValue);
    }
};


public sealed class SklandStatItem(string title, string value, string accent, string? subtitle = null)
{
    public string Title { get; set; } = title;

    public string Value { get; set; } = value;

    public string Accent { get; set; } = accent;

    public string? Subtitle { get; set; } = subtitle;
}


public sealed class SklandGameDataSection(string title, string subtitle, List<SklandGameDataRecord> records)
{
    public string Title { get; set; } = title;

    public string Subtitle { get; set; } = subtitle;

    public List<SklandGameDataRecord> Records { get; set; } = records;
}


public sealed class SklandGameDataRecord(string title, string detail)
{
    public string Title { get; set; } = title;

    public string Detail { get; set; } = detail;
}


internal sealed record SklandOverview(
    string Uid,
    string Name,
    int Level,
    DateTimeOffset UpdatedAt,
    int CharacterCount,
    int E2Count,
    int M3SkillCount,
    int ModuleCount,
    int MaxFavorCount)
{
    public static SklandOverview From(string uid, SklandBindingCharacter binding, SklandPlayerInfo playerInfo, SklandCardsData cards, List<SklandCharacterView> characters)
    {
        string name = playerInfo.Status?.Name ?? binding.NickName ?? "-";
        int level = playerInfo.Status?.Level ?? 0;
        int moduleCount = characters.Count(x => x.DefaultEquip is { Locked: false, Level: > 0 } && !string.IsNullOrWhiteSpace(x.ModuleName));
        int m3Count = characters.Sum(x => x.Skills.Count(skill => skill.SpecializeLevel >= 3));
        int characterCount = cards.Arknights?.CharacterCount > 0 ? cards.Arknights.CharacterCount : characters.Count;
        return new(
            uid,
            name,
            level,
            DateTimeOffset.Now,
            characterCount,
            characters.Count(x => x.EvolvePhase >= 2),
            m3Count,
            moduleCount,
            characters.Count(x => x.FavorPercent >= 200));
    }
}


public sealed class SklandCharacterView
{
    public SklandCharacterView(SklandCharacter character, SklandCharacterInfo? info, SklandEquip? defaultEquip, SklandEquipmentInfo? defaultEquipInfo)
    {
        Character = character;
        Info = info;
        DefaultEquip = defaultEquip;
        DefaultEquipInfo = defaultEquipInfo;
    }

    public SklandCharacter Character { get; }

    public SklandCharacterInfo? Info { get; }

    public SklandEquip? DefaultEquip { get; }

    public SklandEquipmentInfo? DefaultEquipInfo { get; }

    public string CharId => Character.CharId;

    public string Name => string.IsNullOrWhiteSpace(Info?.Name) ? Character.CharId : Info!.Name;

    public string AvatarUrl => string.IsNullOrWhiteSpace(Character.SkinId) ? "" : $"https://web.hycdn.cn/arknights/game/assets/char_skin/avatar/{Uri.EscapeDataString(Character.SkinId)}.png";

    public int Rarity => Info?.Rarity is > 0 ? Info.Rarity : Character.Rarity;

    public string RarityText => new('★', Math.Clamp(Rarity + 1, 1, 6));

    public string Profession => Info?.Profession ?? "UNKNOWN";

    public string ProfessionText => Profession switch
    {
        "PIONEER" => "先锋",
        "WARRIOR" => "近卫",
        "SNIPER" => "狙击",
        "TANK" => "重装",
        "MEDIC" => "医疗",
        "SUPPORT" => "辅助",
        "CASTER" => "术师",
        "SPECIAL" => "特种",
        _ => Profession,
    };

    public int Level => Character.Level;

    public int EvolvePhase => Character.EvolvePhase;

    public string LevelText => $"精{EvolvePhase} Lv.{Level}";

    public int PotentialRank => Character.PotentialRank;

    public string PotentialText => $"潜能 {PotentialRank + 1}";

    public int MainSkillLevel => Character.MainSkillLevel;

    public IReadOnlyList<SklandSkill> Skills => Character.Skills;

    public int SpecializeTotal => Character.Skills.Sum(x => x.SpecializeLevel);

    public string SkillText => Character.Skills.Count == 0
        ? $"技能 Lv.{MainSkillLevel}"
        : string.Join(" / ", Character.Skills.Select(x => x.SpecializeLevel > 0 ? $"M{x.SpecializeLevel}" : $"Lv.{MainSkillLevel}"));

    public int FavorPercent => Character.FavorPercent;

    public string FavorText => $"信赖 {FavorPercent}%";

    public string ModuleName => DefaultEquipInfo?.Name ?? "";

    public string ModuleText
    {
        get
        {
            if (DefaultEquip is null || DefaultEquip.Locked || string.IsNullOrWhiteSpace(ModuleName))
            {
                return "模组 -";
            }
            string type = DefaultEquipInfo?.TypeIcon?.ToUpperInvariant() ?? "";
            string prefix = string.IsNullOrWhiteSpace(type) || type == "ORIGINAL" ? "模组" : $"模组 {type}";
            return $"{prefix} Lv.{DefaultEquip.Level}";
        }
    }
}
