// 文件说明：ArknightsGachaService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Dapper;
using Microsoft.Extensions.Logging;
using MiniExcelLibs;
using Starward.Core;
using Starward.Core.Gacha;
using Starward.Core.Gacha.Arknights;
using Starward.Features.Database;
using Starward.Features.Gacha.UIGF;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.Gacha;

internal class ArknightsGachaService : GachaLogService
{

    private const string GachaInfoUpdatedAtKey = "arknights_gacha_info_updated_at";

    private const string AvatarUrlPrefix = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/avatar/";

    private static readonly TimeSpan GachaInfoRefreshInterval = TimeSpan.FromDays(7);


    protected override GameBiz CurrentGameBiz { get; } = GameBiz.arknights_cn;

    protected override string GachaTableName { get; } = "ArknightsGachaItem";


    private new ArknightsGachaClient _client => (ArknightsGachaClient)base._client;


    public override IReadOnlyCollection<IGachaType> QueryGachaTypes
    {
        get
        {
            return base.QueryGachaTypes;
        }
    }


    public ArknightsGachaService(ILogger<ArknightsGachaService> logger, ArknightsGachaClient client) : base(logger, client)
    {
    }


    protected override List<GachaLogItemEx> GetGachaLogItemsByQueryType(IEnumerable<GachaLogItemEx> items, IGachaType type)
    {
        var categoryNames = GetCategoryNames();
        return items.Where(x => GetDisplayGachaType(x, categoryNames) == type.Value).ToList();
    }


    public override List<GachaLogItemEx> GetGachaLogItemEx(long uid)
    {
        using var dapper = DatabaseService.CreateConnection();
        var list = dapper.Query<GachaLogItemEx>($"""
            SELECT item.*, COALESCE((
                SELECT info.Icon
                FROM ArknightsGachaInfo info
                WHERE info.Name = item.Name AND info.Rarity = item.RankType
                ORDER BY info.Priority, info.CharId
                LIMIT 1
            ), '') AS Icon
            FROM {GachaTableName} item
            WHERE item.Uid = @uid
            ORDER BY item.GachaTs, item.Position, item.Id;
            """, new { uid }).ToList();
        var categoryNames = GetCategoryNames();
        foreach (IGachaType type in QueryGachaTypes)
        {
            var typedItems = list.Where(x => GetDisplayGachaType(x, categoryNames) == type.Value).ToList();
            int index = 0;
            int pity = 0;
            foreach (var item in typedItems)
            {
                item.GachaType = type.Value;
                item.Index = ++index;
                item.Pity = ++pity;
                if (item.RankType == 6)
                {
                    pity = 0;
                }
            }
        }
        return list;
    }


    public async Task<long> GetGachaLogByAccountCenterAsync(ArknightsGachaCredentials credentials, bool all, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        if (credentials.Uid <= 0)
        {
            throw new ArgumentException("Uid cannot be 0.", nameof(credentials));
        }

        progress?.Report(Lang.GachaLogService_GettingUid);
        await ValidateRoleInfoIfAvailableAsync(credentials, cancellationToken);

        var categories = await _client.GetGachaCategoriesAsync(credentials, cancellationToken);
        SaveCategories(categories);
        if (categories.Count == 0)
        {
            progress?.Report(Lang.GachaLogService_ThisAccountHasNoGachaRecordsInTheLast6Months);
            return credentials.Uid;
        }

        var list = new List<GachaLogItem>();
        foreach (var category in categories)
        {
            long? position = null;
            long? gachaTs = null;
            int page = 1;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(string.Format(Lang.GachaLogService_GetGachaProgressText, category.Name, page));
                const int pageSize = 10;
                var data = await _client.GetGachaHistoryAsync(credentials, category.Id, pageSize, position, gachaTs, cancellationToken);
                if (data.List.Count == 0)
                {
                    break;
                }
                foreach (var item in data.List)
                {
                    var gachaItem = ToGachaLogItem(credentials.Uid, category, item);
                    list.Add(gachaItem);
                }
                if (!data.ShouldFetchNextPage(pageSize))
                {
                    break;
                }
                var last = data.List.Last();
                if (last.Position < 0 || last.GachaTs <= 0 || (last.Position == position && last.GachaTs == gachaTs))
                {
                    _logger.LogWarning("Arknights gacha paging is not advancing (Uid: {Uid}, Category: {Category}, Position: {Position}, GachaTs: {GachaTs}).", credentials.Uid, category.Id, last.Position, last.GachaTs);
                    break;
                }
                position = last.Position;
                gachaTs = last.GachaTs;
                page++;
            }
        }

        using var dapper = DatabaseService.CreateConnection();
        int oldCount = dapper.QueryFirstOrDefault<int>($"SELECT COUNT(*) FROM {GachaTableName} WHERE Uid = @Uid;", new { Uid = credentials.Uid });
        InsertGachaLogItems(list);
        int newCount = dapper.QueryFirstOrDefault<int>($"SELECT COUNT(*) FROM {GachaTableName} WHERE Uid = @Uid;", new { Uid = credentials.Uid });
        progress?.Report(string.Format(Lang.GachaLogService_GetGachaResult, list.Count, newCount - oldCount));
        return credentials.Uid;
    }


    private async Task ValidateRoleInfoIfAvailableAsync(ArknightsGachaCredentials credentials, CancellationToken cancellationToken)
    {
        try
        {
            var role = await _client.GetRoleInfoAsync(credentials, cancellationToken);
            if (role.Uid > 0 && role.Uid != credentials.Uid)
            {
                throw new InvalidOperationException($"Role token belongs to uid {role.Uid}, not {credentials.Uid}.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("uid", StringComparison.OrdinalIgnoreCase))
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Arknights role info validation failed for uid {Uid}; continue with gacha history API validation.", credentials.Uid);
        }
    }


    private void SaveCategories(List<ArknightsGachaCategory> categories)
    {
        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        dapper.Execute("""
            INSERT OR REPLACE INTO ArknightsGachaCategory (Id, Name)
            VALUES (@Value, @Name);
            """, categories, t);
        t.Commit();
    }


    private static ArknightsGachaItem ToGachaLogItem(long uid, ArknightsGachaCategory category, ArknightsGachaHistoryItem item)
    {
        long id = checked(item.GachaTs * 100000 + category.Value * 1000L + item.Position);
        return new ArknightsGachaItem
        {
            Uid = uid,
            Id = id,
            Name = item.CharName,
            Time = DateTimeOffset.FromUnixTimeMilliseconds(item.GachaTs).LocalDateTime,
            ItemId = GetStableItemId(item.CharName),
            ItemType = "干员",
            RankType = item.Rarity + 1,
            GachaType = category.Value,
            Count = 1,
            Lang = "zh-cn",
            PoolName = item.PoolName,
            Position = item.Position,
            GachaTs = item.GachaTs,
            IsNew = item.IsNew,
        };
    }


    private static int GetStableItemId(string value)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char ch in value)
            {
                hash ^= ch;
                hash *= 16777619;
            }
            int result = (int)(hash & 0x7FFFFFFF);
            return result == 0 ? 1 : result;
        }
    }


    protected override int InsertGachaLogItems(List<GachaLogItem> items)
    {
        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        var affect = dapper.Execute("""
            INSERT OR REPLACE INTO ArknightsGachaItem (Uid, Id, Name, Time, ItemId, ItemType, RankType, GachaType, Count, Lang, PoolName, Position, GachaTs, IsNew)
            VALUES (@Uid, @Id, @Name, @Time, @ItemId, @ItemType, @RankType, @GachaType, @Count, @Lang, @PoolName, @Position, @GachaTs, @IsNew);
            """, items.Cast<ArknightsGachaItem>(), t);
        t.Commit();
        return affect;
    }


    public override (List<GachaTypeStats> GachaStats, List<GachaLogItemEx> ItemStats) GetGachaTypeStats(long uid)
    {
        var statsList = new List<GachaTypeStats>();
        var groupStats = new List<GachaLogItemEx>();
        var allItems = GetGachaLogItemEx(uid);
        if (allItems.Count > 0)
        {
            foreach (IGachaType type in QueryGachaTypes)
            {
                var list = GetGachaLogItemsByQueryType(allItems, type);
                if (list.Count == 0)
                {
                    continue;
                }
                var stats = new GachaTypeStats
                {
                    GachaType = type.Value,
                    GachaTypeText = type.ToLocalization(),
                    Count = list.Count,
                    Count_5 = list.Count(x => x.RankType == 6),
                    Count_4 = list.Count(x => x.RankType == 5),
                    Count_3 = list.Count(x => x.RankType == 4),
                    StartTime = list.First().Time,
                    EndTime = list.Last().Time,
                    Rarity5Text = "6★",
                    Rarity4Text = "5★",
                    Rarity3Text = "4★",
                };
                stats.Ratio_5 = (double)stats.Count_5 / stats.Count;
                stats.Ratio_4 = (double)stats.Count_4 / stats.Count;
                stats.Ratio_3 = (double)stats.Count_3 / stats.Count;
                stats.List_5 = CreateRarityListWithPoolSeparators(list, 6, type.Value);
                stats.List_4 = CreateRarityListWithPoolSeparators(list, 5, type.Value);
                stats.Pity_5 = list.Last().Pity;
                if (list.Last().RankType == 6)
                {
                    stats.Pity_5 = 0;
                }
                stats.Average_5 = stats.Count_5 == 0 ? 0 : (double)(stats.Count - stats.Pity_5) / stats.Count_5;
                stats.Pity_4 = list.Count - 1 - list.FindLastIndex(x => x.RankType == 5);

                int pity5 = 0;
                foreach (var item in list)
                {
                    pity5++;
                    if (item.RankType == 5)
                    {
                        item.Pity = pity5;
                        pity5 = 0;
                    }
                }

                stats.List_5.Insert(0, new GachaLogItemEx
                {
                    GachaType = type.Value,
                    Name = Lang.GachaStatsCard_Pity,
                    Pity = stats.Pity_5,
                    Time = list.Last().Time,
                });
                stats.List_4.Insert(0, new GachaLogItemEx
                {
                    GachaType = type.Value,
                    Name = Lang.GachaStatsCard_Pity,
                    Pity = stats.Pity_4,
                    Time = list.Last().Time,
                });
                statsList.Add(stats);
            }
            groupStats = allItems.GroupBy(x => x.Name)
                                 .Select(x => { var item = x.First(); item.ItemCount = x.Count(); return item; })
                                 .OrderByDescending(x => x.RankType)
                                 .ThenByDescending(x => x.ItemCount)
                                 .ThenByDescending(x => x.Time)
                                 .ToList();
        }
        return (statsList, groupStats);
    }


    private static List<GachaLogItemEx> CreateRarityListWithPoolSeparators(List<GachaLogItemEx> items, int rankType, int displayGachaType)
    {
        var result = new List<GachaLogItemEx>();
        string? previousPoolName = null;
        foreach (var item in items.Where(x => x.RankType == rankType).Reverse())
        {
            var poolName = string.IsNullOrWhiteSpace(item.PoolName) ? "未知卡池" : item.PoolName;
            if (!string.Equals(poolName, previousPoolName, StringComparison.Ordinal))
            {
                result.Add(new GachaLogItemEx
                {
                    GachaType = displayGachaType,
                    Name = poolName,
                    GroupHeaderText = poolName,
                    IsGroupHeader = true,
                    Time = item.Time,
                    PoolName = poolName,
                });
                previousPoolName = poolName;
            }
            result.Add(item);
        }
        return result;
    }


    private static int GetDisplayGachaType(GachaLogItem item, IReadOnlyDictionary<int, string> categoryNames)
    {
        if (IsDisplayGachaType(item.GachaType))
        {
            return item.GachaType;
        }
        if (categoryNames.TryGetValue(item.GachaType, out string? categoryName) && IsKernelHeadhunting(categoryName))
        {
            return ArknightsGachaType.KernelHeadhunting;
        }
        string? poolName = item is GachaLogItemEx itemEx ? itemEx.PoolName : null;
        if (IsStandardHeadhunting(poolName, categoryName))
        {
            return ArknightsGachaType.StandardHeadhunting;
        }
        return ArknightsGachaType.LimitedHeadhunting;
    }


    private static bool IsDisplayGachaType(int gachaType)
    {
        return gachaType is ArknightsGachaType.LimitedHeadhunting
            or ArknightsGachaType.StandardHeadhunting
            or ArknightsGachaType.KernelHeadhunting;
    }


    private static bool IsKernelHeadhunting(string? categoryName)
    {
        return categoryName?.Contains("中坚", StringComparison.OrdinalIgnoreCase) is true;
    }


    private static bool IsStandardHeadhunting(string? poolName, string? categoryName)
    {
        return ContainsAny(poolName, "标准寻访", "常驻标准寻访", "标准")
            || ContainsAny(categoryName, "标准寻访", "常驻标准寻访", "标准");
    }


    private static bool ContainsAny(string? value, params string[] keywords)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }
        foreach (string keyword in keywords)
        {
            if (value.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }


    public override async Task ExportGachaLogAsync(long uid, string file, string format)
    {
        if (format is "excel")
        {
            await ExportAsExcelAsync(uid, file);
        }
        else
        {
            await ExportAsJsonAsync(uid, file);
        }
    }


    private async Task ExportAsJsonAsync(long uid, string output)
    {
        using var dapper = DatabaseService.CreateConnection();
        var list = dapper.Query<ArknightsGachaItem>($"SELECT * FROM {GachaTableName} WHERE Uid = @uid ORDER BY GachaTs, Position, Id;", new { uid }).ToList();
        DateTimeOffset time = DateTimeOffset.Now;
        var export = new UIGF3File<ArknightsGachaItem>
        {
            Info = new UIAF3FileInfo
            {
                Uid = uid,
                Lang = list.LastOrDefault()?.Lang ?? "zh-cn",
                ExportTimestamp = time.ToUnixTimeSeconds(),
                ExportTime = time.ToString("yyyy-MM-dd HH:mm:ss"),
                ExportAppVersion = AppConfig.AppVersion,
                RegionTimeZone = 8,
            },
            List = list,
        };
        using FileStream fs = File.Create(output);
        await JsonSerializer.SerializeAsync(fs, export, AppConfig.JsonSerializerOptions);
    }


    private async Task ExportAsExcelAsync(long uid, string output)
    {
        using var dapper = DatabaseService.CreateConnection();
        var list = dapper.Query<GachaLogItemEx>($"SELECT * FROM {GachaTableName} WHERE Uid = @uid ORDER BY GachaTs, Position, Id;", new { uid }).ToList();
        var categoryNames = GetCategoryNames();
        var exportList = list.Select(item => new
        {
            item.Uid,
            Id = item.IdText,
            item.Time,
            item.Name,
            item.ItemType,
            item.RankType,
            GachaType = categoryNames.GetValueOrDefault(item.GachaType) ?? item.GachaType.ToString(),
            PoolName = item.PoolName ?? "",
            item.Index,
            item.Pity,
        });
        await MiniExcel.SaveAsAsync(output, exportList, overwriteFile: true);
    }


    private static Dictionary<int, string> GetCategoryNames()
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<ArknightsGachaCategory>("SELECT CAST(Id AS TEXT) AS Id, Name FROM ArknightsGachaCategory ORDER BY Id;")
                     .GroupBy(x => x.Value)
                     .ToDictionary(x => x.Key, x => x.First().Name);
    }


    public override long ImportGachaLog(string file)
    {
        var str = File.ReadAllText(file);
        var obj = JsonSerializer.Deserialize<UIGF3File<ArknightsGachaItem>>(str);
        if (obj != null)
        {
            string lang = obj.Info.Lang ?? "zh-cn";
            long uid = obj.Info.Uid;
            foreach (var item in obj.List)
            {
                item.Lang ??= lang;
                if (item.Uid == 0)
                {
                    item.Uid = uid;
                }
            }
            var count = InsertGachaLogItems(obj.List.ToList<GachaLogItem>());
            InAppToast.MainWindow?.Success($"Uid {obj.Info.Uid}", string.Format(Lang.ArknightsGachaService_ImportHeadhuntingRecordsSuccessfully, count), 5000);
            return obj.Info.Uid;
        }
        return 0;
    }


    public override async Task<string> UpdateGachaInfoAsync(GameBiz gameBiz, string lang, CancellationToken cancellationToken = default)
    {
        if (!ShouldUpdateGachaInfo())
        {
            return "zh-cn";
        }

        var characterTable = await _client.GetCharacterTableAsync(cancellationToken);
        var infos = characterTable.Select(x => CreateGachaInfo(x.Key, x.Value))
                                  .Where(x => x is not null)
                                  .Select(x => x!)
                                  .ToList();
        if (infos.Count == 0)
        {
            throw new InvalidOperationException("Arknights character table contains no valid gacha metadata.");
        }

        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        dapper.Execute("DELETE FROM ArknightsGachaInfo;", transaction: t);
        dapper.Execute("""
            INSERT OR REPLACE INTO ArknightsGachaInfo (CharId, Name, Icon, Rarity, Priority)
            VALUES (@CharId, @Name, @Icon, @Rarity, @Priority);
            """, infos, t);
        dapper.Execute("""
            INSERT OR REPLACE INTO KVT (Key, Value, Time)
            VALUES (@Key, @Value, @Time);
            """, new { Key = GachaInfoUpdatedAtKey, Value = "1", Time = DateTime.Now }, t);
        t.Commit();
        return "zh-cn";
    }


    private static bool ShouldUpdateGachaInfo()
    {
        using var dapper = DatabaseService.CreateConnection();
        int count = dapper.QueryFirstOrDefault<int>("SELECT COUNT(*) FROM ArknightsGachaInfo;");
        if (count == 0)
        {
            return true;
        }
        DatabaseService.GetValue<string>(GachaInfoUpdatedAtKey, out DateTime time);
        return time == DateTime.MinValue || DateTime.Now - time >= GachaInfoRefreshInterval;
    }


    private static ArknightsGachaInfo? CreateGachaInfo(string charId, ArknightsCharacterInfo character)
    {
        if (string.IsNullOrWhiteSpace(charId) || string.IsNullOrWhiteSpace(character.Name) || character.Rarity is not >= 0)
        {
            return null;
        }

        return new ArknightsGachaInfo
        {
            CharId = charId,
            Name = character.Name,
            Icon = $"{AvatarUrlPrefix}{Uri.EscapeDataString(charId)}.png",
            Rarity = character.Rarity.Value + 1,
            Priority = GetGachaInfoPriority(charId, character),
        };
    }


    private static int GetGachaInfoPriority(string charId, ArknightsCharacterInfo character)
    {
        if (charId.StartsWith("char_", StringComparison.Ordinal) && !IsTrapOrToken(character.Profession))
        {
            return character.IsNotObtainable ? 1 : 0;
        }
        if (charId.StartsWith("token_", StringComparison.Ordinal) || string.Equals(character.Profession, "TOKEN", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }
        if (charId.StartsWith("trap_", StringComparison.Ordinal) || string.Equals(character.Profession, "TRAP", StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }
        return 9;
    }


    private static bool IsTrapOrToken(string? profession)
    {
        return string.Equals(profession, "TRAP", StringComparison.OrdinalIgnoreCase)
            || string.Equals(profession, "TOKEN", StringComparison.OrdinalIgnoreCase);
    }


    public override Task<(string Language, int Count)> ChangeGachaItemNameAsync(GameBiz gameBiz, string lang, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(("zh-cn", 0));
    }

}
