using Starward.Core;
using Starward.Core.Skland;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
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


    public async Task<SklandLoginResult> CompleteLoginAsync(GameBiz gameBiz, string scanUrl, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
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
        if (IsEndfield(gameBiz))
        {
            progress?.Report("正在获取终末地角色资料...");
            return await CompleteEndfieldLoginAsync(gameBiz, credential, binding, cancellationToken);
        }
        return await CompleteArknightsLoginAsync(gameBiz, credential, binding, progress, cancellationToken);
    }


    public async Task<SklandLoginResult> RefreshPlayerInfoAsync(SklandLoginResult current, CancellationToken cancellationToken = default)
    {
        if (current.IsEndfield)
        {
            return await RefreshEndfieldAsync(current, cancellationToken);
        }
        SklandPlayerInfo playerInfo = await _client.GetPlayerInfoAsync(current.Credential, current.Uid, cancellationToken);
        SklandCardsData cards = await _client.GetCardsAsync(current.Credential, cancellationToken);
        return CreateArknightsResult(current.GameBiz, current.Credential, current.Uid, current.Binding, playerInfo, cards);
    }


    private async Task<SklandLoginResult> CompleteArknightsLoginAsync(GameBiz gameBiz, SklandCredential credential, SklandBindingData binding, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        SklandBindingCharacter character = PickArknightsBinding(binding, gameBiz);
        string uid = character.Uid ?? throw new InvalidOperationException("Skland binding uid is empty.");
        progress?.Report("正在获取角色练度...");
        SklandPlayerInfo playerInfo = await _client.GetPlayerInfoAsync(credential, uid, cancellationToken);
        progress?.Report("正在获取收藏进度...");
        SklandCardsData cards = await _client.GetCardsAsync(credential, cancellationToken);
        return CreateArknightsResult(gameBiz, credential, uid, character, playerInfo, cards);
    }


    private async Task<SklandLoginResult> CompleteEndfieldLoginAsync(GameBiz gameBiz, SklandCredential credential, SklandBindingData binding, CancellationToken cancellationToken)
    {
        var selection = PickEndfieldBinding(binding, gameBiz);
        string userId = await GetSklandUserIdAsync(credential, cancellationToken);
        SklandEndfieldCard card = await _client.GetEndfieldCardAsync(credential, selection.RoleId, selection.ServerId, userId, cancellationToken);
        return CreateEndfieldResult(gameBiz, credential, userId, selection.Binding, selection.Role, card);
    }


    private async Task<SklandLoginResult> RefreshEndfieldAsync(SklandLoginResult current, CancellationToken cancellationToken)
    {
        SklandBindingRole role = current.EndfieldRole ?? throw new InvalidOperationException("Endfield binding role is missing.");
        string roleId = RequireText(role.RoleId, "Endfield role id is empty.");
        string serverId = RequireText(role.ServerId, "Endfield server id is empty.");
        SklandEndfieldCard card = await _client.GetEndfieldCardAsync(current.Credential, roleId, serverId, current.Uid, cancellationToken);
        return CreateEndfieldResult(current.GameBiz, current.Credential, current.Uid, current.Binding, role, card);
    }


    private async Task<string> GetSklandUserIdAsync(SklandCredential credential, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(credential.UserId))
        {
            return credential.UserId!;
        }
        return await _client.GetUserIdAsync(credential, cancellationToken);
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


    private static SklandBindingCharacter PickArknightsBinding(SklandBindingData binding, GameBiz gameBiz)
    {
        string channelMasterId = gameBiz.Value switch
        {
            GameBiz.arknights_cn => "1",
            GameBiz.arknights_bilibili => "2",
            _ => throw new NotSupportedException($"Skland does not support {gameBiz}.")
        };
        var app = binding.List.FirstOrDefault(x => string.Equals(x.AppCode, "arknights", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Skland account does not have an Arknights {gameBiz.Server} binding.");
        var channelBindings = app.BindingList.Where(x => string.Equals(x.ChannelMasterId, channelMasterId, StringComparison.OrdinalIgnoreCase)
                                                      && !string.IsNullOrWhiteSpace(x.Uid)).ToList();
        if (!string.IsNullOrWhiteSpace(app.DefaultUid))
        {
            var match = channelBindings.FirstOrDefault(x => string.Equals(x.Uid, app.DefaultUid, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }
        return channelBindings.FirstOrDefault()
            ?? throw new InvalidOperationException($"Skland account does not have an Arknights {gameBiz.Server} binding.");
    }


    private static EndfieldBindingSelection PickEndfieldBinding(SklandBindingData binding, GameBiz gameBiz)
    {
        if (!IsEndfield(gameBiz))
        {
            throw new NotSupportedException($"Skland Endfield does not support {gameBiz}.");
        }
        var app = binding.List.FirstOrDefault(x => string.Equals(x.AppCode, "endfield", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("森空岛账号未绑定终末地角色。");
        var candidates = app.BindingList.Where(x => !x.IsDelete && !string.IsNullOrWhiteSpace(x.Uid)).ToList();
        if (candidates.Count == 0)
        {
            throw new InvalidOperationException("森空岛账号未绑定终末地角色。");
        }
        SklandBindingCharacter character = candidates.FirstOrDefault(x => string.Equals(x.Uid, app.DefaultUid, StringComparison.OrdinalIgnoreCase)) ?? candidates[0];
        SklandBindingRole role = PickEndfieldRole(character)
            ?? throw new InvalidOperationException("终末地角色信息不完整，请在森空岛 App 中确认绑定后重试。");
        string roleId = RequireText(role.RoleId, "终末地角色信息不完整，请在森空岛 App 中确认绑定后重试。");
        string serverId = RequireText(role.ServerId, "终末地角色信息不完整，请在森空岛 App 中确认绑定后重试。");
        return new(character, role, roleId, serverId);
    }


    private static SklandBindingRole? PickEndfieldRole(SklandBindingCharacter character)
    {
        if (TryReadDefaultRole(character.DefaultRole, out var defaultRole))
        {
            return defaultRole;
        }
        return character.Roles.FirstOrDefault(x => x.IsDefault && !string.IsNullOrWhiteSpace(x.RoleId) && !string.IsNullOrWhiteSpace(x.ServerId))
            ?? character.Roles.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.RoleId) && !string.IsNullOrWhiteSpace(x.ServerId));
    }


    private static bool TryReadDefaultRole(JsonElement? element, out SklandBindingRole role)
    {
        role = new();
        if (element is not { ValueKind: JsonValueKind.Object } value)
        {
            return false;
        }
        role.RoleId = ReadString(value, "roleId");
        role.ServerId = ReadString(value, "serverId");
        role.Nickname = ReadString(value, "nickname");
        role.ServerName = ReadString(value, "serverName");
        role.ServerType = ReadString(value, "serverType");
        if (value.TryGetProperty("level", out var level) && level.TryGetInt32(out int levelValue))
        {
            role.Level = levelValue;
        }
        if (value.TryGetProperty("isDefault", out var isDefault) && isDefault.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            role.IsDefault = isDefault.GetBoolean();
        }
        if (value.TryGetProperty("isBanned", out var isBanned) && isBanned.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            role.IsBanned = isBanned.GetBoolean();
        }
        return !string.IsNullOrWhiteSpace(role.RoleId) && !string.IsNullOrWhiteSpace(role.ServerId);
    }


    private static string? ReadString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) && property.ValueKind is JsonValueKind.String ? property.GetString() : null;
    }


    private static SklandLoginResult CreateArknightsResult(GameBiz gameBiz, SklandCredential credential, string uid, SklandBindingCharacter binding, SklandPlayerInfo playerInfo, SklandCardsData cards)
    {
        var characters = CreateArknightsCharacters(playerInfo);
        var overview = SklandOverview.FromArknights(uid, binding, playerInfo, cards, characters);
        return new(gameBiz, credential, uid, binding, null, playerInfo, cards, null, overview, characters);
    }


    private static SklandLoginResult CreateEndfieldResult(GameBiz gameBiz, SklandCredential credential, string userId, SklandBindingCharacter binding, SklandBindingRole role, SklandEndfieldCard card)
    {
        var characters = CreateEndfieldCharacters(card);
        var overview = SklandOverview.FromEndfield(userId, binding, role, card, characters);
        return new(gameBiz, credential, userId, binding, role, null, null, card, overview, characters);
    }


    private static List<SklandCharacterView> CreateArknightsCharacters(SklandPlayerInfo playerInfo)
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


    private static List<SklandCharacterView> CreateEndfieldCharacters(SklandEndfieldCard card)
    {
        return [.. card.Characters
            .Where(x => !string.IsNullOrWhiteSpace(x.Id) || !string.IsNullOrWhiteSpace(x.CharData.Id))
            .Select(x => new SklandCharacterView(x))
            .OrderByDescending(x => x.EvolvePhase)
            .ThenByDescending(x => x.Level)
            .ThenByDescending(x => x.Rarity)
            .ThenByDescending(x => x.PotentialRank)
            .ThenBy(x => x.Name, StringComparer.CurrentCulture)];
    }


    private static bool IsEndfield(GameBiz gameBiz)
    {
        return gameBiz.Value is GameBiz.endfield_cn or GameBiz.endfield_bilibili;
    }


    private static string RequireText(string? value, string message)
    {
        return string.IsNullOrWhiteSpace(value) ? throw new InvalidOperationException(message) : value;
    }


    private sealed record EndfieldBindingSelection(SklandBindingCharacter Binding, SklandBindingRole Role, string RoleId, string ServerId);
}


internal sealed record SklandLoginResult(
    GameBiz GameBiz,
    SklandCredential Credential,
    string Uid,
    SklandBindingCharacter Binding,
    SklandBindingRole? EndfieldRole,
    SklandPlayerInfo? PlayerInfo,
    SklandCardsData? Cards,
    SklandEndfieldCard? EndfieldCard,
    SklandOverview Overview,
    List<SklandCharacterView> Characters)
{
    public bool IsEndfield => EndfieldCard is not null;

    public string CollectionSectionTitle => IsEndfield ? "▪ 账号收藏" : "▪ 我的收藏进度";

    public string RealtimeSectionTitle => IsEndfield ? "▪ 实时进度" : "▪ 实时数据";

    public string BuildingSectionTitle => IsEndfield ? "▪ 据点与飞船" : "▪ 基建数据";

    public string CharacterSectionTitle => IsEndfield ? "▪ 我的协议者" : "▪ 我的干员";

    public string SearchPlaceholder => IsEndfield ? "搜索协议者" : "搜索干员";

    public string RegisterDateLabel => IsEndfield ? "创建时间" : "入职日";

    public string RegisterDateText => IsEndfield ? FormatEndfieldTime(EndfieldCard?.Base.CreateTime) : PlayerInfo?.Status?.RegisterTimestamp > 0 ? DateTimeOffset.FromUnixTimeSeconds(PlayerInfo.Status.RegisterTimestamp).LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture) : "-";

    public List<string> OverviewItems => IsEndfield ? CreateEndfieldOverviewItems() : CreateArknightsOverviewItems();

    public List<SklandStatItem> CollectionStats => IsEndfield ? CreateEndfieldCollectionStats() : CreateArknightsCollectionStats();

    public List<SklandStatItem> RealtimeStats => IsEndfield ? CreateEndfieldRealtimeStats() : CreateArknightsRealtimeStats();

    public List<SklandStatItem> BuildingStats => IsEndfield ? CreateEndfieldBuildingStats() : CreateArknightsBuildingStats();

    public List<SklandGameDataSection> GameDataSections => IsEndfield ? CreateEndfieldGameDataSections() : CreateArknightsGameDataSections();

    private List<string> CreateArknightsOverviewItems()
    {
        return
        [
            $"持有干员 {Overview.CharacterCount}",
            $"精二 {Overview.E2Count}",
            $"专三 {Overview.M3SkillCount}",
            $"模组 {Overview.ModuleCount}",
            $"满信赖 {Overview.MaxFavorCount}",
        ];
    }

    private List<string> CreateEndfieldOverviewItems()
    {
        var card = EndfieldCard!;
        return
        [
            $"协议者 {Overview.CharacterCount}",
            $"武器 {card.Base.WeaponCount}",
            $"档案 {card.Base.DocumentCount}",
            $"成就 {card.Achieve.Count}",
            $"世界等级 {card.Base.WorldLevel}",
        ];
    }

    private List<SklandStatItem> CreateArknightsCollectionStats()
    {
        var playerInfo = PlayerInfo!;
        var status = playerInfo.Status;
        var card = Cards!.Arknights;
        return
        [
            new("作战进度", string.IsNullOrWhiteSpace(status?.MainStageProgress) ? "-" : status!.MainStageProgress!, "#4CC9F0"),
            new("雇佣干员", GetCardCount(card?.CharacterCount, status?.CharacterCount, Characters.Count).ToString(CultureInfo.CurrentCulture), "#BDB2FF"),
            new("时装数量", GetCardCount(card?.SkinCount, status?.SkinCount, 0).ToString(CultureInfo.CurrentCulture), "#F72585"),
            new("家具保有", GetCardCount(card?.FurnitureCount, status?.FurnitureCount, 0).ToString(CultureInfo.CurrentCulture), "#FFD166"),
            new("蚀刻章", (playerInfo.Medal?.Total ?? 0).ToString(CultureInfo.CurrentCulture), "#9BF6FF"),
        ];
    }

    private List<SklandStatItem> CreateEndfieldCollectionStats()
    {
        var card = EndfieldCard!;
        return
        [
            new("协议者", GetPositive(card.Base.CharacterCount, Characters.Count).ToString(CultureInfo.CurrentCulture), "#BDB2FF"),
            new("武器", card.Base.WeaponCount.ToString(CultureInfo.CurrentCulture), "#F72585"),
            new("档案", card.Base.DocumentCount.ToString(CultureInfo.CurrentCulture), "#FFD166"),
            new("成就", card.Achieve.Count.ToString(CultureInfo.CurrentCulture), "#9BF6FF"),
            new("主线任务", string.IsNullOrWhiteSpace(card.Base.MainMission.Description) ? "-" : card.Base.MainMission.Description!, "#4CC9F0"),
        ];
    }

    private List<SklandStatItem> CreateArknightsRealtimeStats()
    {
        var playerInfo = PlayerInfo!;
        var ap = playerInfo.Status?.Ap;
        string apText = ap is null ? "-" : $"{CalculateAp(ap)}/{ap.Max}";
        string recruitText = FormatRecruitProgress(playerInfo.Recruit);
        return
        [
            new("理智", apText, "#FFFFFF", ap?.CompleteRecoveryTime > 0 && CalculateAp(ap) < ap.Max ? $"{DateTimeOffset.FromUnixTimeSeconds(ap.CompleteRecoveryTime).LocalDateTime:HH:mm} 恢复" : "理智已全部恢复"),
            new("日常", FormatCount(playerInfo.Routine?.Daily), "#67E8A5"),
            new("周常", FormatCount(playerInfo.Routine?.Weekly), "#67C8FF"),
            new("剿灭", FormatCount(playerInfo.Campaign?.Reward), "#FFDD66"),
            new("公开招募", recruitText, "#FFFFFF"),
            new("保全派驻", FormatCount(playerInfo.Tower?.Reward?.HigherItem), "#FFFFFF"),
        ];
    }

    private List<SklandStatItem> CreateEndfieldRealtimeStats()
    {
        var card = EndfieldCard!;
        string stamina = string.IsNullOrWhiteSpace(card.Dungeon.CurrentStamina) && string.IsNullOrWhiteSpace(card.Dungeon.MaxStamina)
            ? "-"
            : $"{EmptyAsDash(card.Dungeon.CurrentStamina)}/{EmptyAsDash(card.Dungeon.MaxStamina)}";
        return
        [
            new("体力", stamina, "#FFFFFF", FormatEndfieldRecovery(card.Dungeon.MaxTimestamp)),
            new("每日活跃", FormatRatio(card.DailyMission.DailyActivation, card.DailyMission.MaxDailyActivation), "#67E8A5"),
            new("每周进度", FormatRatio(card.WeeklyMission.Score, card.WeeklyMission.Total), "#67C8FF"),
            new("协议凭证", FormatRatio(card.BpSystem.CurrentLevel, card.BpSystem.MaxLevel), "#FFDD66"),
            new("世界等级", card.Base.WorldLevel.ToString(CultureInfo.CurrentCulture), "#BDB2FF"),
            new("最后存档", FormatEndfieldTime(card.Base.SaveTime), "#FFFFFF"),
        ];
    }

    private List<SklandStatItem> CreateArknightsBuildingStats()
    {
        var playerInfo = PlayerInfo!;
        var building = playerInfo.Building;
        var labor = building?.Labor;
        int laborNow = labor is null ? 0 : CalculateLabor(labor);
        int dormCurrent = building?.Dormitories.Sum(x => x.Characters.Count) ?? 0;
        int dormTotal = building?.Dormitories.Count * 5 ?? 0;
        int tradingCurrent = building?.Tradings.Sum(x => x.Stock.Count) ?? 0;
        int tradingTotal = building?.Tradings.Sum(x => x.StockLimit) ?? 0;
        var manufacture = CalculateManufactureStock(playerInfo);
        string clueText = FormatClueProgress(building?.Meeting?.Clue);
        return
        [
            new("无人机", labor is null ? "-" : $"{laborNow}/{labor.MaxValue}", "#C084FC"),
            new("休息进度", dormTotal == 0 ? "-" : $"{dormCurrent}/{dormTotal}", "#67E8A5"),
            new("订单进度", tradingTotal == 0 ? "-" : $"{tradingCurrent}/{tradingTotal}", "#67C8FF"),
            new("制造进度", manufacture.Total == 0 ? "-" : $"{manufacture.Current}/{manufacture.Total}", "#FFDD66"),
            new("干员疲劳", (building?.TiredCharacters.Count ?? 0).ToString(CultureInfo.CurrentCulture), "#FF6B6B"),
            new("线索收集", clueText, "#FF9F68"),
        ];
    }

    private List<SklandStatItem> CreateEndfieldBuildingStats()
    {
        var card = EndfieldCard!;
        int roomCharacters = card.SpaceShip.Rooms.Sum(x => x.Characters.Count);
        int settlements = card.Domain.Sum(x => x.Settlements.Count);
        int collections = card.Domain.Sum(x => x.Collections.Sum(c => c.PuzzleCount + c.TreasureChestCount + c.PieceCount + c.BlackboxCount));
        return
        [
            new("飞船房间", card.SpaceShip.Rooms.Count.ToString(CultureInfo.CurrentCulture), "#C084FC"),
            new("派驻角色", roomCharacters.ToString(CultureInfo.CurrentCulture), "#67E8A5"),
            new("据点数量", settlements.ToString(CultureInfo.CurrentCulture), "#67C8FF"),
            new("探索收藏", collections.ToString(CultureInfo.CurrentCulture), "#FFDD66"),
            new("据点等级", card.Domain.Count == 0 ? "-" : string.Join(" / ", card.Domain.Select(x => $"Lv.{x.Level}")), "#FF6B6B"),
            new("调度券", FormatMoney(card.Domain.FirstOrDefault(x => x.MoneyManager is not null)?.MoneyManager), "#FF9F68"),
        ];
    }

    private List<SklandGameDataSection> CreateArknightsGameDataSections()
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

    private List<SklandGameDataSection> CreateEndfieldGameDataSections()
    {
        var card = EndfieldCard!;
        return
        [
            new("角色成长", "协议者练度摘要", CreateEndfieldCharacterRecords()),
            new("据点", "区域与据点进度", CreateEndfieldDomainRecords()),
            new("飞船", "房间与派驻概览", CreateEndfieldRoomRecords()),
            new("任务", "主线与活跃度", CreateEndfieldMissionRecords()),
            new("装备", "武器与装备摘要", CreateEndfieldEquipmentRecords()),
        ];
    }

    private List<SklandGameDataRecord> CreateActivityRecords()
    {
        var playerInfo = PlayerInfo!;
        var activities = playerInfo.Activities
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
            string name = playerInfo.ActivityInfoMap.GetValueOrDefault(x.ActId)?.Name ?? x.ActId;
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
        var playerInfo = PlayerInfo!;
        var records = playerInfo.Rogue?.Records ?? [];
        if (records.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回集成战略记录")];
        }
        return [.. records
            .Select(x => new { Record = x, Info = playerInfo.RogueInfoMap.GetValueOrDefault(x.RogueId) })
            .OrderBy(x => x.Info?.Sort ?? int.MaxValue)
            .ThenBy(x => x.Record.RogueId, StringComparer.CurrentCulture)
            .Select(x => new SklandGameDataRecord(
                string.IsNullOrWhiteSpace(x.Info?.Name) ? x.Record.RogueId : x.Info!.Name!,
                $"通关 {x.Record.ClearTime} · 奖励等级 {x.Record.BattlePassLevel} · 藏品 {x.Record.RelicCount} · 蚀刻章 {FormatCount(x.Record.Medal)}"))];
    }

    private List<SklandGameDataRecord> CreateSandboxRecords()
    {
        var playerInfo = PlayerInfo!;
        if (playerInfo.Sandbox.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回生息演算记录")];
        }
        return [.. playerInfo.Sandbox.Select(x =>
        {
            int doneSubQuest = x.SubQuest.Count(q => q.Done);
            string name = string.IsNullOrWhiteSpace(x.Name) ? x.Id : x.Name!;
            return new SklandGameDataRecord(name, $"最高天数 {x.MaxDay} · 挑战 {x.MaxDayChallenge} · 支线 {doneSubQuest}/{x.SubQuest.Count} · 基地 Lv.{x.BaseLevel}");
        })];
    }

    private List<SklandGameDataRecord> CreateTowerRecords()
    {
        var playerInfo = PlayerInfo!;
        var records = playerInfo.Tower?.Records ?? [];
        if (records.Count == 0)
        {
            return [new("奖励进度", $"高级 {FormatCount(playerInfo.Tower?.Reward?.HigherItem)} · 常规 {FormatCount(playerInfo.Tower?.Reward?.LowerItem)}")];
        }
        return [.. records
            .OrderBy(x => x.TowerId, StringComparer.CurrentCulture)
            .Select(x =>
            {
                var info = playerInfo.TowerInfoMap.GetValueOrDefault(x.TowerId);
                string name = info is null ? x.TowerId : string.IsNullOrWhiteSpace(info.SubName) ? info.Name ?? x.TowerId : $"{info.Name} · {info.SubName}";
                return new SklandGameDataRecord(name, $"最高进度 {x.Best}");
            })];
    }

    private List<SklandGameDataRecord> CreateCampaignRecords()
    {
        var playerInfo = PlayerInfo!;
        var records = playerInfo.Campaign?.Records ?? [];
        if (records.Count == 0)
        {
            return [new("奖励进度", FormatCount(playerInfo.Campaign?.Reward))];
        }
        return [.. records
            .OrderBy(x => x.CampaignId, StringComparer.CurrentCulture)
            .Select(x =>
            {
                var info = playerInfo.CampaignInfoMap.GetValueOrDefault(x.CampaignId);
                string name = info?.Name ?? x.CampaignId;
                string zoneName = string.IsNullOrWhiteSpace(info?.CampaignZoneId) ? "" : playerInfo.CampaignZoneInfoMap.GetValueOrDefault(info!.CampaignZoneId!)?.Name ?? "";
                string title = string.IsNullOrWhiteSpace(zoneName) ? name : $"{zoneName} · {name}";
                return new SklandGameDataRecord(title, $"最高击杀 {x.MaxKills}");
            })];
    }

    private List<SklandGameDataRecord> CreateBossRushRecords()
    {
        var playerInfo = PlayerInfo!;
        if (playerInfo.BossRush.Count == 0)
        {
            return [new("暂无记录", "player_info 未返回引航者试炼记录")];
        }
        return [.. playerInfo.BossRush.Select(x =>
        {
            string stageName = "未游玩";
            if (!string.IsNullOrWhiteSpace(x.Record?.StageId))
            {
                var stage = playerInfo.StageInfoMap.GetValueOrDefault(x.Record!.StageId!);
                stageName = stage is null ? x.Record.StageId! : string.IsNullOrWhiteSpace(stage.Code) ? stage.Name ?? x.Record.StageId! : $"{stage.Code} {stage.Name}";
            }
            string played = x.Record?.Played is true ? "已游玩" : "未游玩";
            string difficulty = string.IsNullOrWhiteSpace(x.Record?.Difficulty) ? "-" : x.Record!.Difficulty!;
            return new SklandGameDataRecord(x.Id, $"{played} · {stageName} · 难度 {difficulty}");
        })];
    }

    private List<SklandGameDataRecord> CreateEndfieldCharacterRecords()
    {
        if (Characters.Count == 0)
        {
            return [new("暂无记录", "card detail 未返回协议者列表")];
        }
        return [.. Characters.Take(20).Select(x => new SklandGameDataRecord(x.Name, $"{x.RarityText} · {x.ProfessionText} · {x.LevelText} · {x.PotentialText}"))];
    }

    private List<SklandGameDataRecord> CreateEndfieldDomainRecords()
    {
        var card = EndfieldCard!;
        if (card.Domain.Count == 0)
        {
            return [new("暂无记录", "card detail 未返回据点数据")];
        }
        return [.. card.Domain.SelectMany(domain => domain.Settlements.DefaultIfEmpty()).Select(settlement =>
        {
            if (settlement is null)
            {
                return new SklandGameDataRecord("未知据点", "无据点进度");
            }
            string name = string.IsNullOrWhiteSpace(settlement.Name) ? settlement.Id ?? "未知据点" : settlement.Name!;
            string exp = string.IsNullOrWhiteSpace(settlement.ExpToLevelUp) ? EmptyAsDash(settlement.Exp) : $"{EmptyAsDash(settlement.Exp)}/{settlement.ExpToLevelUp}";
            return new SklandGameDataRecord(name, $"Lv.{settlement.Level} · 经验 {exp} · 资金 {EmptyAsDash(settlement.RemainMoney)}/{EmptyAsDash(settlement.MoneyMax)}");
        })];
    }

    private List<SklandGameDataRecord> CreateEndfieldRoomRecords()
    {
        var rooms = EndfieldCard!.SpaceShip.Rooms;
        if (rooms.Count == 0)
        {
            return [new("暂无记录", "card detail 未返回飞船房间")];
        }
        return [.. rooms.Select(x => new SklandGameDataRecord(string.IsNullOrWhiteSpace(x.Id) ? $"房间 {x.Type}" : x.Id!, $"Lv.{x.Level} · 派驻 {x.Characters.Count}"))];
    }

    private List<SklandGameDataRecord> CreateEndfieldMissionRecords()
    {
        var card = EndfieldCard!;
        return
        [
            new("主线任务", string.IsNullOrWhiteSpace(card.Base.MainMission.Description) ? "-" : card.Base.MainMission.Description!),
            new("每日活跃", FormatRatio(card.DailyMission.DailyActivation, card.DailyMission.MaxDailyActivation)),
            new("每周进度", FormatRatio(card.WeeklyMission.Score, card.WeeklyMission.Total)),
            new("协议凭证", FormatRatio(card.BpSystem.CurrentLevel, card.BpSystem.MaxLevel)),
        ];
    }

    private List<SklandGameDataRecord> CreateEndfieldEquipmentRecords()
    {
        if (Characters.Count == 0)
        {
            return [new("暂无记录", "card detail 未返回装备数据")];
        }
        return [.. Characters.Where(x => !string.IsNullOrWhiteSpace(x.ModuleName) || !string.IsNullOrWhiteSpace(x.EquipmentText)).Take(20).Select(x => new SklandGameDataRecord(x.Name, $"{x.ModuleText} · {x.EquipmentText}"))];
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

    private static int GetPositive(int value, int fallback)
    {
        return value > 0 ? value : fallback;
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

    private static string FormatRatio(int current, int total)
    {
        return total <= 0 ? current.ToString(CultureInfo.CurrentCulture) : $"{current}/{total}";
    }

    private static string EmptyAsDash(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value!;
    }

    private static string FormatMoney(SklandEndfieldMoneyManager? money)
    {
        return money is null ? "-" : $"{EmptyAsDash(money.Count)}/{EmptyAsDash(money.Total)}";
    }

    private static string FormatEndfieldTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "-";
        }
        if (long.TryParse(value, out long timestamp))
        {
            long seconds = ToUnixSeconds(timestamp);
            return seconds > 0 ? DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture) : "-";
        }
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dateTime))
        {
            return dateTime.LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture);
        }
        return value;
    }

    private static string FormatEndfieldRecovery(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "-";
        }
        if (!long.TryParse(value, out long timestamp))
        {
            return value;
        }
        long seconds = ToUnixSeconds(timestamp);
        if (seconds <= 0)
        {
            return "-";
        }
        DateTime dateTime = DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
        return dateTime > DateTime.Now ? $"{dateTime:HH:mm} 恢复" : "已全部恢复";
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
    public static SklandOverview FromArknights(string uid, SklandBindingCharacter binding, SklandPlayerInfo playerInfo, SklandCardsData cards, List<SklandCharacterView> characters)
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


    public static SklandOverview FromEndfield(string userId, SklandBindingCharacter binding, SklandBindingRole role, SklandEndfieldCard card, List<SklandCharacterView> characters)
    {
        string roleId = card.Base.RoleId ?? role.RoleId ?? binding.Uid ?? userId;
        string name = card.Base.Name ?? role.Nickname ?? binding.NickName ?? "-";
        return new(
            roleId,
            name,
            card.Base.Level,
            DateTimeOffset.Now,
            GetPositive(card.Base.CharacterCount, characters.Count),
            characters.Count(x => x.EvolvePhase >= 2),
            characters.Sum(x => x.SpecializeTotal),
            characters.Count(x => !string.IsNullOrWhiteSpace(x.ModuleName)),
            0);
    }


    private static int GetPositive(int value, int fallback)
    {
        return value > 0 ? value : fallback;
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
        CharId = character.CharId;
        Name = string.IsNullOrWhiteSpace(info?.Name) ? character.CharId : info!.Name;
        AvatarUrl = string.IsNullOrWhiteSpace(character.SkinId) ? "" : $"https://web.hycdn.cn/arknights/game/assets/char_skin/avatar/{Uri.EscapeDataString(character.SkinId)}.png";
        Rarity = info?.Rarity is > 0 ? info.Rarity : character.Rarity;
        Profession = info?.Profession ?? "UNKNOWN";
        ProfessionText = Profession switch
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
        Level = character.Level;
        EvolvePhase = character.EvolvePhase;
        LevelText = $"精{EvolvePhase} Lv.{Level}";
        PotentialRank = character.PotentialRank;
        PotentialText = $"潜能 {PotentialRank + 1}";
        MainSkillLevel = character.MainSkillLevel;
        Skills = character.Skills;
        SpecializeTotal = character.Skills.Sum(x => x.SpecializeLevel);
        SkillText = character.Skills.Count == 0
            ? $"技能 Lv.{MainSkillLevel}"
            : string.Join(" / ", character.Skills.Select(x => x.SpecializeLevel > 0 ? $"M{x.SpecializeLevel}" : $"Lv.{MainSkillLevel}"));
        FavorPercent = character.FavorPercent;
        FavorText = $"信赖 {FavorPercent}%";
        ModuleName = defaultEquipInfo?.Name ?? "";
        ModuleText = CreateArknightsModuleText(defaultEquip, defaultEquipInfo);
        DetailText = $"{RarityText}  {ProfessionText}\n{LevelText} · {PotentialText} · {FavorText}\n\n技能\n{CreateArknightsSkillDetail(character)}\n\n模组\n{(string.IsNullOrWhiteSpace(ModuleName) ? ModuleText : $"{ModuleText}\n{ModuleName}")}";
    }


    public SklandCharacterView(SklandEndfieldCharacter character)
    {
        EndfieldCharacter = character;
        CharId = character.CharData.Id ?? character.Id ?? "";
        Name = string.IsNullOrWhiteSpace(character.CharData.Name) ? CharId : character.CharData.Name!;
        AvatarUrl = character.CharData.AvatarSquareUrl ?? character.CharData.AvatarRectangleUrl ?? character.CharData.IllustrationUrl ?? "";
        Rarity = ParseRarity(character.CharData.Rarity.Value ?? character.CharData.Rarity.Key);
        Profession = character.CharData.Profession.Key ?? character.CharData.Profession.Value ?? "UNKNOWN";
        ProfessionText = character.CharData.Profession.Value ?? Profession;
        PropertyText = character.CharData.Property.Value ?? character.CharData.Property.Key ?? "-";
        Level = character.Level;
        EvolvePhase = character.EvolvePhase;
        LevelText = $"晋升 {EvolvePhase} Lv.{Level}";
        PotentialRank = character.PotentialLevel;
        PotentialText = $"潜能 {PotentialRank}";
        MainSkillLevel = character.UserSkills.Count == 0 ? 0 : character.UserSkills.Values.Max(x => x.Level);
        Skills = [];
        SpecializeTotal = character.UserSkills.Values.Sum(x => x.Level);
        SkillText = MainSkillLevel > 0 ? $"技能最高 Lv.{MainSkillLevel}" : "技能 -";
        FavorPercent = 0;
        FavorText = PropertyText;
        string weaponName = character.Weapon.WeaponData.Name ?? "武器 -";
        ModuleName = weaponName;
        ModuleText = $"{weaponName} Lv.{character.Weapon.Level}";
        EquipmentText = CreateEndfieldEquipmentText(character);
        DetailText = $"{RarityText}  {ProfessionText} · {PropertyText}\n{LevelText} · {PotentialText}\n\n武器\n{ModuleText} · 精炼 {character.Weapon.RefineLevel} · 突破 {character.Weapon.BreakthroughLevel}\n\n装备\n{EquipmentText}\n\n技能\n{CreateEndfieldSkillDetail(character)}";
    }


    public SklandCharacter? Character { get; }

    public SklandEndfieldCharacter? EndfieldCharacter { get; }

    public SklandCharacterInfo? Info { get; }

    public SklandEquip? DefaultEquip { get; }

    public SklandEquipmentInfo? DefaultEquipInfo { get; }

    public string CharId { get; }

    public string Name { get; }

    public string AvatarUrl { get; }

    public int Rarity { get; }

    public string RarityText => new('★', Math.Clamp(Rarity + 1, 1, 6));

    public string Profession { get; }

    public string ProfessionText { get; }

    public string PropertyText { get; } = "";

    public int Level { get; }

    public int EvolvePhase { get; }

    public string LevelText { get; }

    public int PotentialRank { get; }

    public string PotentialText { get; }

    public int MainSkillLevel { get; }

    public IReadOnlyList<SklandSkill> Skills { get; }

    public int SpecializeTotal { get; }

    public string SkillText { get; }

    public int FavorPercent { get; }

    public string FavorText { get; }

    public string ModuleName { get; }

    public string ModuleText { get; }

    public string EquipmentText { get; } = "";

    public string DetailText { get; }

    private static string CreateArknightsModuleText(SklandEquip? defaultEquip, SklandEquipmentInfo? defaultEquipInfo)
    {
        string moduleName = defaultEquipInfo?.Name ?? "";
        if (defaultEquip is null || defaultEquip.Locked || string.IsNullOrWhiteSpace(moduleName))
        {
            return "模组 -";
        }
        string type = defaultEquipInfo?.TypeIcon?.ToUpperInvariant() ?? "";
        string prefix = string.IsNullOrWhiteSpace(type) || type == "ORIGINAL" ? "模组" : $"模组 {type}";
        return $"{prefix} Lv.{defaultEquip.Level}";
    }


    private static string CreateArknightsSkillDetail(SklandCharacter character)
    {
        return character.Skills.Count == 0
            ? "无技能数据"
            : string.Join("\n", character.Skills.Select((skill, i) => $"技能 {i + 1}: {(skill.SpecializeLevel > 0 ? $"专精 {skill.SpecializeLevel}" : $"Lv.{character.MainSkillLevel}")}"));
    }


    private static string CreateEndfieldEquipmentText(SklandEndfieldCharacter character)
    {
        var names = new[]
        {
            character.BodyEquip?.EquipData.Name,
            character.ArmEquip?.EquipData.Name,
            character.FirstAccessory?.EquipData.Name,
            character.SecondAccessory?.EquipData.Name,
            character.TacticalItem?.TacticalItemData.Name,
        }.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        return names.Count == 0 ? "装备 -" : string.Join(" / ", names);
    }


    private static string CreateEndfieldSkillDetail(SklandEndfieldCharacter character)
    {
        if (character.CharData.Skills.Count == 0)
        {
            return character.UserSkills.Count == 0 ? "无技能数据" : string.Join("\n", character.UserSkills.Select(x => $"{x.Key}: Lv.{x.Value.Level}"));
        }
        return string.Join("\n", character.CharData.Skills.Select(skill =>
        {
            int level = 0;
            if (!string.IsNullOrWhiteSpace(skill.Id) && character.UserSkills.TryGetValue(skill.Id!, out var userSkill))
            {
                level = userSkill.Level;
            }
            string name = string.IsNullOrWhiteSpace(skill.Name) ? skill.Id ?? "技能" : skill.Name!;
            return level > 0 ? $"{name}: Lv.{level}" : name;
        }));
    }


    private static int ParseRarity(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }
        string digits = new(value.Where(char.IsDigit).ToArray());
        if (int.TryParse(digits, out int rarity))
        {
            return Math.Clamp(rarity - 1, 0, 5);
        }
        return value.Count(x => x == '★') is int stars and > 0 ? Math.Clamp(stars - 1, 0, 5) : 0;
    }
}
