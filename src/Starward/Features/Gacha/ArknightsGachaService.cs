// 文件说明：ArknightsGachaService 业务服务，封装该功能域的数据访问、外部调用或流程编排。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Dapper;
using Microsoft.Extensions.Logging;
using MiniExcelLibs;
using Starward.Core;
using Starward.Core.Gacha;
using Starward.Core.Gacha.Arknights;
using Starward.Features.Database;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.Gacha;

internal class ArknightsGachaService : GachaLogService
{

    private const string GachaInfoUpdatedAtKey = "arknights_gacha_info_updated_at";

    private const string GachaPoolUpdatedAtKey = "arknights_gacha_pool_updated_at";

    private const string AvatarUrlPrefix = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/avatar/";

    private static readonly TimeSpan GachaInfoRefreshInterval = TimeSpan.FromDays(7);

    private static readonly TimeSpan GachaPoolRefreshInterval = TimeSpan.FromDays(7);

    private static readonly TimeZoneInfo ChinaTimeZone = TimeZoneInfo.CreateCustomTimeZone("UTC+8", TimeSpan.FromHours(8), "UTC+8", "UTC+8");


    protected override GameBiz CurrentGameBiz { get; } = GameBiz.arknights_cn;

    protected override string GachaTableName { get; } = "ArknightsGachaRecord";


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
        return items.Where(x => x.GachaType == type.Value).ToList();
    }


    public override List<GachaLogItemEx> GetGachaLogItemEx(long uid)
    {
        TryRefreshGachaPoolsIfNeeded();
        var pools = GetCachedGachaPools();
        using var dapper = DatabaseService.CreateConnection();
        var records = dapper.Query<ArknightsGachaRecord>($"""
            SELECT *
            FROM {GachaTableName}
            WHERE Uid = @uid
            ORDER BY GachaTs, Position, CharName;
            """, new { uid }).ToList();

        var icons = GetIcons(records);
        var list = records.Select(record => ToGachaLogItemEx(record, pools, icons)).ToList();
        foreach (IGachaType type in QueryGachaTypes)
        {
            var typedItems = GetGachaLogItemsByQueryType(list, type);
            int index = 0;
            int pity = 0;
            foreach (var item in typedItems)
            {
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


    public async Task<long> GetGachaLogByAccountCenterAsync(ArknightsGachaCredentials credentials, bool _, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        if (credentials.Uid <= 0)
        {
            throw new ArgumentException("Uid cannot be 0.", nameof(credentials));
        }

        progress?.Report(Lang.GachaLogService_GettingUid);
        await ValidateRoleInfoIfAvailableAsync(credentials, cancellationToken);

        var categories = await _client.GetGachaCategoriesAsync(credentials, cancellationToken);
        if (categories.Count == 0)
        {
            progress?.Report(Lang.GachaLogService_ThisAccountHasNoGachaRecordsInTheLast6Months);
            return credentials.Uid;
        }

        var list = new List<ArknightsGachaRecord>();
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
                    if (item.Position is not >= 0 || item.GachaTs is not > 0 || item.Rarity is not >= 0 or > 5 || string.IsNullOrWhiteSpace(item.CharName))
                    {
                        _logger.LogWarning("Skip invalid Arknights gacha record (Uid: {Uid}, Category: {Category}, Position: {Position}, GachaTs: {GachaTs}).", credentials.Uid, category.Id, item.Position, item.GachaTs);
                        continue;
                    }
                    list.Add(ToGachaRecord(credentials.Uid, category, item));
                }
                if (!data.ShouldFetchNextPage(pageSize))
                {
                    break;
                }
                var last = data.List.Last();
                if (last.Position is not >= 0 || last.GachaTs is not > 0 || (last.Position == position && last.GachaTs == gachaTs))
                {
                    _logger.LogWarning("Arknights gacha paging is not advancing (Uid: {Uid}, Category: {Category}, Position: {Position}, GachaTs: {GachaTs}).", credentials.Uid, category.Id, last.Position, last.GachaTs);
                    break;
                }
                position = last.Position.Value;
                gachaTs = last.GachaTs.Value;
                page++;
            }
        }

        using var dapper = DatabaseService.CreateConnection();
        int oldCount = dapper.QueryFirstOrDefault<int>($"SELECT COUNT(*) FROM {GachaTableName} WHERE Uid = @Uid;", new { Uid = credentials.Uid });
        InsertGachaRecords(list, out int conflictCount);
        if (conflictCount > 0)
        {
            _logger.LogWarning("Arknights gacha sync kept existing values for {ConflictCount} conflicting records (Uid: {Uid}).", conflictCount, credentials.Uid);
        }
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


    private static ArknightsGachaRecord ToGachaRecord(long uid, ArknightsGachaCategory category, ArknightsGachaHistoryItem item)
    {
        return new ArknightsGachaRecord
        {
            Uid = uid,
            CategoryId = EmptyToNull(category.Id),
            CategoryName = EmptyToNull(category.Name),
            PoolName = EmptyToNull(item.PoolName),
            CharName = item.CharName,
            Rarity = item.Rarity!.Value,
            IsNew = item.IsNew,
            Position = item.Position!.Value,
            GachaTs = item.GachaTs!.Value,
            Lang = "zh-cn",
        };
    }


    protected override int InsertGachaLogItems(List<GachaLogItem> items)
    {
        throw new NotSupportedException("Arknights gacha logs use ArknightsGachaRecord sync/import paths.");
    }


    private static int InsertGachaRecords(List<ArknightsGachaRecord> records, out int conflictCount)
    {
        conflictCount = 0;
        if (records.Count == 0)
        {
            return 0;
        }

        NormalizeRecords(records);
        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        conflictCount = CountMergeConflicts(dapper, t, records);
        var affect = dapper.Execute("""
            INSERT INTO ArknightsGachaRecord (Uid, CategoryId, CategoryName, PoolName, CharName, Rarity, IsNew, Position, GachaTs, Lang)
            VALUES (@Uid, @CategoryId, @CategoryName, @PoolName, @CharName, @Rarity, @IsNew, @Position, @GachaTs, @Lang)
            ON CONFLICT (Uid, Position, GachaTs, CharName) DO UPDATE SET
                CategoryId = CASE WHEN (ArknightsGachaRecord.CategoryId IS NULL OR ArknightsGachaRecord.CategoryId = '') AND excluded.CategoryId IS NOT NULL AND excluded.CategoryId <> '' THEN excluded.CategoryId ELSE ArknightsGachaRecord.CategoryId END,
                CategoryName = CASE WHEN (ArknightsGachaRecord.CategoryName IS NULL OR ArknightsGachaRecord.CategoryName = '') AND excluded.CategoryName IS NOT NULL AND excluded.CategoryName <> '' THEN excluded.CategoryName ELSE ArknightsGachaRecord.CategoryName END,
                PoolName = CASE WHEN (ArknightsGachaRecord.PoolName IS NULL OR ArknightsGachaRecord.PoolName = '') AND excluded.PoolName IS NOT NULL AND excluded.PoolName <> '' THEN excluded.PoolName ELSE ArknightsGachaRecord.PoolName END,
                IsNew = CASE WHEN ArknightsGachaRecord.IsNew IS NULL AND excluded.IsNew IS NOT NULL THEN excluded.IsNew ELSE ArknightsGachaRecord.IsNew END,
                Lang = CASE WHEN (ArknightsGachaRecord.Lang IS NULL OR ArknightsGachaRecord.Lang = '') AND excluded.Lang IS NOT NULL AND excluded.Lang <> '' THEN excluded.Lang ELSE ArknightsGachaRecord.Lang END;
            """, records, t);
        t.Commit();
        return affect;
    }


    private static void NormalizeRecords(List<ArknightsGachaRecord> records)
    {
        foreach (var record in records)
        {
            record.CategoryId = EmptyToNull(record.CategoryId);
            record.CategoryName = EmptyToNull(record.CategoryName);
            record.PoolName = EmptyToNull(record.PoolName);
            record.CharName = record.CharName.Trim();
            record.Lang = EmptyToNull(record.Lang);
        }
    }


    private static int CountMergeConflicts(System.Data.IDbConnection dapper, System.Data.IDbTransaction transaction, List<ArknightsGachaRecord> records)
    {
        int count = 0;
        foreach (var record in records)
        {
            var old = dapper.QueryFirstOrDefault<ArknightsGachaRecord>("""
                SELECT *
                FROM ArknightsGachaRecord
                WHERE Uid = @Uid AND Position = @Position AND GachaTs = @GachaTs AND CharName = @CharName
                LIMIT 1;
                """, record, transaction);
            if (old is null)
            {
                continue;
            }
            if (HasConflict(old.CategoryId, record.CategoryId)
                || HasConflict(old.CategoryName, record.CategoryName)
                || HasConflict(old.PoolName, record.PoolName)
                || old.Rarity != record.Rarity
                || HasConflict(old.IsNew, record.IsNew)
                || HasConflict(old.Lang, record.Lang))
            {
                count++;
            }
        }
        return count;
    }


    private static bool HasConflict(string? oldValue, string? newValue)
    {
        return !string.IsNullOrWhiteSpace(oldValue)
            && !string.IsNullOrWhiteSpace(newValue)
            && !string.Equals(oldValue, newValue, StringComparison.Ordinal);
    }


    private static bool HasConflict(bool? oldValue, bool? newValue)
    {
        return oldValue.HasValue && newValue.HasValue && oldValue.Value != newValue.Value;
    }


    private static Dictionary<(string Name, int RankType), string> GetIcons(List<ArknightsGachaRecord> records)
    {
        if (records.Count == 0)
        {
            return [];
        }
        using var dapper = DatabaseService.CreateConnection();
        var keys = records.Select(x => new { Name = x.CharName, RankType = x.Rarity + 1 })
                          .Distinct()
                          .ToList();
        var result = new Dictionary<(string Name, int RankType), string>();
        foreach (var key in keys)
        {
            string icon = dapper.QueryFirstOrDefault<string>("""
                SELECT info.Icon
                FROM ArknightsGachaInfo info
                WHERE info.Name = @Name AND info.Rarity = @RankType
                ORDER BY info.Priority, info.CharId
                LIMIT 1;
                """, key) ?? "";
            result[(key.Name, key.RankType)] = icon;
        }
        return result;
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


    public override int DeleteUid(long uid)
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Execute($"DELETE FROM {GachaTableName} WHERE Uid = @uid;", new { uid });
    }


    public override int DeleteGachaLogByTime(long uid, DateTime begin, DateTime end)
    {
        long beginGachaTs = ToChinaTimeOffset(begin).ToUnixTimeMilliseconds();
        long endGachaTs = ToChinaTimeOffset(end).ToUnixTimeMilliseconds();
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Execute($"DELETE FROM {GachaTableName} WHERE Uid = @uid AND GachaTs >= @beginGachaTs AND GachaTs <= @endGachaTs;", new { uid, beginGachaTs, endGachaTs });
    }


    public override async Task ExportGachaLogAsync(long uid, string file, string format)
    {
        var (realFormat, mode) = ParseExportFormat(format);
        if (realFormat is "excel")
        {
            await ExportAsExcelAsync(uid, file, mode);
        }
        else
        {
            await ExportAsJsonAsync(uid, file, mode);
        }
    }


    private async Task ExportAsJsonAsync(long uid, string output, ArknightsGachaExportMode mode)
    {
        var records = GetRecords(uid, mode is ArknightsGachaExportMode.Derived);
        DateTimeOffset time = DateTimeOffset.Now;
        var info = new ArknightsGachaExportInfo
        {
            Uid = uid,
            Lang = records.LastOrDefault()?.Lang ?? "zh-cn",
            ExportTimestamp = time.ToUnixTimeSeconds(),
            ExportTime = time.ToString("yyyy-MM-dd HH:mm:ss"),
            ExportAppVersion = AppConfig.AppVersion,
            ExportMode = mode is ArknightsGachaExportMode.Derived ? "derived" : "official",
            ContainsDerivedFields = mode is ArknightsGachaExportMode.Derived,
        };

        using FileStream fs = File.Create(output);
        var jsonContext = new ArknightsGachaExportJsonContext(AppConfig.JsonSerializerOptions);
        if (mode is ArknightsGachaExportMode.Derived)
        {
            var pools = GetCachedGachaPools();
            var export = new ArknightsGachaExportFile<ArknightsGachaDerivedExportRecord>
            {
                Info = info,
                List = records.Select(record => ToDerivedExportRecord(record, pools)).ToList(),
            };
            await JsonSerializer.SerializeAsync(fs, export, jsonContext.ArknightsGachaExportFileArknightsGachaDerivedExportRecord);
        }
        else
        {
            var export = new ArknightsGachaExportFile<ArknightsGachaRecord>
            {
                Info = info,
                List = records,
            };
            await JsonSerializer.SerializeAsync(fs, export, jsonContext.ArknightsGachaExportFileArknightsGachaRecord);
        }
    }


    private async Task ExportAsExcelAsync(long uid, string output, ArknightsGachaExportMode mode)
    {
        var records = GetRecords(uid, mode is ArknightsGachaExportMode.Derived);
        if (mode is ArknightsGachaExportMode.Derived)
        {
            var pools = GetCachedGachaPools();
            var exportList = records.Select(record => ToDerivedExportRecord(record, pools))
                                    .Select(item => new
                                    {
                                        uid = item.Uid,
                                        category_id = item.CategoryId,
                                        category_name = item.CategoryName,
                                        poolName = item.PoolName,
                                        charName = item.CharName,
                                        rarity = item.Rarity,
                                        isNew = item.IsNew,
                                        pos = item.Position,
                                        gachaTs = item.GachaTs,
                                        lang = item.Lang,
                                        gacha_type = item.GachaType,
                                        gacha_type_name = item.GachaTypeName,
                                        gacha_pool_id = item.GachaPoolId ?? "",
                                        rank_type = item.RankType,
                                        time = item.Time,
                                    });
            await MiniExcel.SaveAsAsync(output, exportList, overwriteFile: true);
        }
        else
        {
            var exportList = records.Select(item => new
            {
                uid = item.Uid,
                category_id = item.CategoryId,
                category_name = item.CategoryName,
                poolName = item.PoolName,
                charName = item.CharName,
                rarity = item.Rarity,
                isNew = item.IsNew,
                pos = item.Position,
                gachaTs = item.GachaTs,
                lang = item.Lang,
            });
            await MiniExcel.SaveAsAsync(output, exportList, overwriteFile: true);
        }
    }


    private static (string Format, ArknightsGachaExportMode Mode) ParseExportFormat(string format)
    {
        var parts = (format ?? "json").Split(':', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        string realFormat = parts.Length > 0 ? parts[0] : "json";
        if (!string.Equals(realFormat, "excel", StringComparison.OrdinalIgnoreCase))
        {
            realFormat = "json";
        }
        var mode = parts.Length > 1 && string.Equals(parts[1], "official", StringComparison.OrdinalIgnoreCase)
            ? ArknightsGachaExportMode.Official
            : ArknightsGachaExportMode.Derived;
        return (realFormat, mode);
    }


    private List<ArknightsGachaRecord> GetRecords(long uid, bool ensurePoolCache = false)
    {
        if (ensurePoolCache)
        {
            TryRefreshGachaPoolsIfNeeded();
        }
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<ArknightsGachaRecord>($"SELECT * FROM {GachaTableName} WHERE Uid = @uid ORDER BY GachaTs, Position, CharName;", new { uid }).ToList();
    }


    private static ArknightsGachaDerivedExportRecord ToDerivedExportRecord(ArknightsGachaRecord record, IReadOnlyCollection<ArknightsGachaPool> pools)
    {
        var match = MatchGachaPool(record, pools);
        int gachaType = GetDisplayGachaType(record, match);
        return new ArknightsGachaDerivedExportRecord
        {
            Uid = record.Uid,
            CategoryId = record.CategoryId,
            CategoryName = record.CategoryName,
            PoolName = record.PoolName,
            CharName = record.CharName,
            Rarity = record.Rarity,
            IsNew = record.IsNew,
            Position = record.Position,
            GachaTs = record.GachaTs,
            Lang = record.Lang,
            GachaType = gachaType,
            GachaTypeName = new ArknightsGachaType(gachaType).ToLocalization(),
            GachaPoolId = match?.GachaPoolId,
            RankType = record.Rarity + 1,
            Time = GetRecordTime(record.GachaTs).ToString("yyyy-MM-dd HH:mm:ss"),
        };
    }


    public override long ImportGachaLog(string file)
    {
        return ImportGachaLog(file, null);
    }


    public bool ImportNeedsCurrentUid(string file)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var root = document.RootElement;
        long infoUid = TryGetProperty(root, "info", out var infoElement) ? GetLong(infoElement, "uid") ?? 0 : 0;
        if (infoUid > 0)
        {
            return false;
        }
        var listElement = GetListElement(root);
        return listElement.ValueKind is JsonValueKind.Array
            && listElement.EnumerateArray().Any(x => (GetLong(x, "uid") ?? 0) <= 0);
    }


    public long ImportGachaLog(string file, long? currentUid)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var root = document.RootElement;
        long infoUid = TryGetProperty(root, "info", out var infoElement) ? GetLong(infoElement, "uid") ?? 0 : 0;
        string? infoLang = TryGetProperty(root, "info", out infoElement) ? GetString(infoElement, "lang") : null;
        var listElement = GetListElement(root);
        if (listElement.ValueKind is not JsonValueKind.Array)
        {
            return 0;
        }

        var records = new List<ArknightsGachaRecord>();
        var skipReasons = new Dictionary<string, int>();
        foreach (var element in listElement.EnumerateArray())
        {
            if (TryParseImportRecord(element, infoUid, currentUid, infoLang, out var record, out string reason))
            {
                records.Add(record);
            }
            else
            {
                skipReasons[reason] = skipReasons.GetValueOrDefault(reason) + 1;
            }
        }

        long uid = records.FirstOrDefault()?.Uid ?? infoUid;
        int count = InsertGachaRecords(records, out int conflictCount);
        string message = string.Format(Lang.ArknightsGachaService_ImportHeadhuntingRecordsSuccessfully, count);
        if (skipReasons.Count > 0)
        {
            string details = string.Join("；", skipReasons.Select(x => $"{x.Key} {x.Value} 条"));
            message += $"，跳过 {skipReasons.Values.Sum()} 条（{details}）";
        }
        if (conflictCount > 0)
        {
            message += $"，保留 {conflictCount} 条冲突记录的旧值";
        }
        InAppToast.MainWindow?.Success($"Uid {uid}", message, 5000);
        return records.Count > 0 ? uid : 0;
    }


    private static JsonElement GetListElement(JsonElement root)
    {
        if (TryGetProperty(root, "list", out var listElement))
        {
            return listElement;
        }
        return root.ValueKind is JsonValueKind.Array ? root : default;
    }


    private static bool TryParseImportRecord(JsonElement element, long infoUid, long? currentUid, string? infoLang, out ArknightsGachaRecord record, out string reason)
    {
        record = new ArknightsGachaRecord();
        reason = "";

        long uid = GetLong(element, "uid") ?? infoUid;
        if (uid <= 0 && currentUid is > 0)
        {
            uid = currentUid.Value;
        }
        if (uid <= 0)
        {
            reason = "缺少 UID";
            return false;
        }

        string? charName = GetString(element, "charName", "name");
        if (string.IsNullOrWhiteSpace(charName))
        {
            reason = "缺少 charName";
            return false;
        }

        int? rarity = GetInt(element, "rarity");
        if (rarity is null)
        {
            int? rankType = GetInt(element, "rank_type", "RankType");
            if (rankType is >= 1 and <= 6)
            {
                rarity = rankType.Value - 1;
            }
        }
        if (rarity is not >= 0 or > 5)
        {
            reason = "缺少或无效 rarity";
            return false;
        }

        long? gachaTs = GetLong(element, "gachaTs", "GachaTs");
        if (gachaTs is null)
        {
            gachaTs = ParseTimeToGachaTs(GetString(element, "time", "Time"));
        }
        if (gachaTs is not > 0)
        {
            reason = "缺少 gachaTs/time";
            return false;
        }

        long? position = GetLong(element, "pos", "position", "Position");
        if (position is not >= 0)
        {
            reason = "缺少 pos/position";
            return false;
        }

        record = new ArknightsGachaRecord
        {
            Uid = uid,
            CategoryId = EmptyToNull(GetString(element, "category_id", "category", "CategoryId")),
            CategoryName = EmptyToNull(GetString(element, "category_name", "CategoryName")),
            PoolName = EmptyToNull(GetString(element, "poolName", "pool_name", "PoolName")),
            CharName = charName.Trim(),
            Rarity = rarity.Value,
            IsNew = GetBool(element, "isNew", "is_new", "IsNew"),
            Position = position.Value,
            GachaTs = gachaTs.Value,
            Lang = EmptyToNull(GetString(element, "lang", "Lang") ?? infoLang),
        };
        return true;
    }


    private static long? ParseTimeToGachaTs(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        value = value.Trim();
        if (long.TryParse(value, out long number))
        {
            return number > 9999999999 ? number : DateTimeOffset.FromUnixTimeSeconds(number).ToUnixTimeMilliseconds();
        }
        if (HasExplicitTimeZone(value) && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var offsetTime))
        {
            return offsetTime.ToUnixTimeMilliseconds();
        }
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dateTime))
        {
            dateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);
            return new DateTimeOffset(dateTime, ChinaTimeZone.BaseUtcOffset).ToUnixTimeMilliseconds();
        }
        return null;
    }


    private static bool HasExplicitTimeZone(string value)
    {
        if (value.EndsWith('Z') || value.EndsWith('z'))
        {
            return true;
        }
        int timeSeparator = Math.Max(value.IndexOf('T'), value.IndexOf(' '));
        if (timeSeparator < 0)
        {
            return false;
        }
        int plusIndex = value.IndexOf('+', timeSeparator + 1);
        int minusIndex = value.IndexOf('-', timeSeparator + 1);
        return plusIndex >= 0 || minusIndex >= 0;
    }


    private static string? GetString(JsonElement element, params string[] names)
    {
        if (TryGetProperty(element, names, out var value))
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                JsonValueKind.True => bool.TrueString,
                JsonValueKind.False => bool.FalseString,
                _ => null,
            };
        }
        return null;
    }


    private static long? GetLong(JsonElement element, params string[] names)
    {
        if (!TryGetProperty(element, names, out var value))
        {
            return null;
        }
        if (value.ValueKind is JsonValueKind.Number && value.TryGetInt64(out long number))
        {
            return number;
        }
        if (value.ValueKind is JsonValueKind.String && long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
        {
            return number;
        }
        return null;
    }


    private static int? GetInt(JsonElement element, params string[] names)
    {
        long? value = GetLong(element, names);
        return value is >= int.MinValue and <= int.MaxValue ? (int)value.Value : null;
    }


    private static bool? GetBool(JsonElement element, params string[] names)
    {
        if (!TryGetProperty(element, names, out var value))
        {
            return null;
        }
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number when value.TryGetInt32(out int number) => number != 0,
            JsonValueKind.String when bool.TryParse(value.GetString(), out bool result) => result,
            JsonValueKind.String when int.TryParse(value.GetString(), out int number) => number != 0,
            _ => null,
        };
    }


    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        return TryGetProperty(element, [name], out value);
    }


    private static bool TryGetProperty(JsonElement element, string[] names, out JsonElement value)
    {
        if (element.ValueKind is JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                foreach (string name in names)
                {
                    if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        value = property.Value;
                        return true;
                    }
                }
            }
        }
        value = default;
        return false;
    }


    private void TryRefreshGachaPoolsIfNeeded()
    {
        if (!ShouldUpdateGachaPool())
        {
            return;
        }
        try
        {
            UpdateGachaPoolCacheAsync(CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh Arknights gacha pool metadata; continue with existing cache.");
        }
    }


    private async Task UpdateGachaPoolCacheAsync(CancellationToken cancellationToken = default)
    {
        var table = await _client.GetGachaTableAsync(cancellationToken).ConfigureAwait(false);
        var pools = table.GachaPoolClient.Where(x => !string.IsNullOrWhiteSpace(x.GachaPoolId) && !string.IsNullOrWhiteSpace(x.GachaPoolName)).ToList();
        if (pools.Count == 0)
        {
            throw new InvalidOperationException("Arknights gacha table contains no valid pool metadata.");
        }

        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        dapper.Execute("DELETE FROM ArknightsGachaPool;", transaction: t);
        dapper.Execute("""
            INSERT OR REPLACE INTO ArknightsGachaPool (GachaPoolId, GachaPoolName, OpenTime, EndTime, GachaRuleType, GuaranteeName)
            VALUES (@GachaPoolId, @GachaPoolName, @OpenTime, @EndTime, @GachaRuleType, @GuaranteeName);
            """, pools, t);
        dapper.Execute("""
            INSERT OR REPLACE INTO KVT (Key, Value, Time)
            VALUES (@Key, @Value, @Time);
            """, new { Key = GachaPoolUpdatedAtKey, Value = "1", Time = DateTime.Now }, t);
        t.Commit();
    }


    private static bool ShouldUpdateGachaPool()
    {
        using var dapper = DatabaseService.CreateConnection();
        int count = dapper.QueryFirstOrDefault<int>("SELECT COUNT(*) FROM ArknightsGachaPool;");
        if (count == 0)
        {
            return true;
        }
        DatabaseService.GetValue<string>(GachaPoolUpdatedAtKey, out DateTime time);
        return time == DateTime.MinValue || DateTime.Now - time >= GachaPoolRefreshInterval;
    }


    private static List<ArknightsGachaPool> GetCachedGachaPools()
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<ArknightsGachaPool>("SELECT * FROM ArknightsGachaPool;").ToList();
    }


    private static GachaLogItemEx ToGachaLogItemEx(ArknightsGachaRecord record, IReadOnlyCollection<ArknightsGachaPool> pools, IReadOnlyDictionary<(string Name, int RankType), string> icons)
    {
        var match = MatchGachaPool(record, pools);
        int gachaType = GetDisplayGachaType(record, match);
        int rankType = record.Rarity + 1;
        return new GachaLogItemEx
        {
            Uid = record.Uid,
            Id = CreateDerivedId(record),
            Name = record.CharName,
            Time = GetRecordTime(record.GachaTs),
            ItemId = GetStableItemId(record.CharName),
            ItemType = "干员",
            RankType = rankType,
            GachaType = gachaType,
            Count = 1,
            Lang = record.Lang ?? "zh-cn",
            PoolName = record.PoolName,
            Position = record.Position,
            GachaTs = record.GachaTs,
            IsNew = record.IsNew ?? false,
            Icon = icons.GetValueOrDefault((record.CharName, rankType)) ?? "",
        };
    }


    private static ArknightsGachaPool? MatchGachaPool(ArknightsGachaRecord record, IReadOnlyCollection<ArknightsGachaPool> pools)
    {
        if (string.IsNullOrWhiteSpace(record.PoolName) || pools.Count == 0)
        {
            return null;
        }
        long recordTimeSeconds = record.GachaTs / 1000;
        var candidates = pools.Where(x => string.Equals(x.GachaPoolName, record.PoolName, StringComparison.Ordinal)
                                      && x.OpenTime <= recordTimeSeconds
                                      && recordTimeSeconds <= x.EndTime)
                              .ToList();
        return candidates.Count == 1 ? candidates[0] : null;
    }


    private static int GetDisplayGachaType(ArknightsGachaRecord record, ArknightsGachaPool? pool)
    {
        int? type = GetGachaTypeFromPool(pool);
        if (type.HasValue)
        {
            return type.Value;
        }
        type = GetGachaTypeFromText(record.CategoryName);
        if (type.HasValue)
        {
            return type.Value;
        }
        type = GetGachaTypeFromText(record.PoolName);
        return type ?? ArknightsGachaType.UnknownHeadhunting;
    }


    private static int? GetGachaTypeFromPool(ArknightsGachaPool? pool)
    {
        if (pool is null)
        {
            return null;
        }
        if (!string.IsNullOrWhiteSpace(pool.GachaPoolId))
        {
            string id = pool.GachaPoolId;
            if (id.StartsWith("CLASSIC_DOUBLE", StringComparison.OrdinalIgnoreCase)
                || id.StartsWith("CLASSIC_ATTAIN", StringComparison.OrdinalIgnoreCase))
            {
                return ArknightsGachaType.KernelHeadhunting;
            }
            string prefix = id.Split('_', 2)[0].ToUpperInvariant();
            int? type = prefix switch
            {
                "NORM" or "DOUBLE" or "SINGLE" => ArknightsGachaType.StandardHeadhunting,
                "LIMITED" => ArknightsGachaType.LimitedHeadhunting,
                "CLASSIC" or "FESCLASSIC" => ArknightsGachaType.KernelHeadhunting,
                "LINKAGE" or "SPECIAL" or "ATTAIN" or "RETURN" => ArknightsGachaType.SpecialHeadhunting,
                _ => null,
            };
            if (type.HasValue)
            {
                return type.Value;
            }
        }
        return pool.GachaRuleType switch
        {
            0 or 5 or 9 => ArknightsGachaType.StandardHeadhunting,
            1 => ArknightsGachaType.LimitedHeadhunting,
            4 or 6 or 7 or 10 => ArknightsGachaType.KernelHeadhunting,
            2 or 3 or 8 or 11 => ArknightsGachaType.SpecialHeadhunting,
            _ => null,
        };
    }


    private static int? GetGachaTypeFromText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (ContainsAny(value, "中坚", "CLASSIC", "FESCLASSIC", "中坚选调", "中坚甄选"))
        {
            return ArknightsGachaType.KernelHeadhunting;
        }
        if (ContainsAny(value, "限定", "LIMITED"))
        {
            return ArknightsGachaType.LimitedHeadhunting;
        }
        if (ContainsAny(value, "联动", "特殊", "联合行动", "定向寻访", "跨年欢庆", "复刻", "LINKAGE", "SPECIAL", "ATTAIN", "RETURN"))
        {
            return ArknightsGachaType.SpecialHeadhunting;
        }
        if (ContainsAny(value, "标准", "常驻标准", "标准选调", "NORM", "DOUBLE"))
        {
            return ArknightsGachaType.StandardHeadhunting;
        }
        return null;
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


    private static DateTime GetRecordTime(long gachaTs)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(gachaTs).ToOffset(ChinaTimeZone.BaseUtcOffset).DateTime;
    }


    private static DateTimeOffset ToChinaTimeOffset(DateTime time)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Unspecified), ChinaTimeZone.BaseUtcOffset);
    }


    private static long CreateDerivedId(ArknightsGachaRecord record)
    {
        unchecked
        {
            long hash = GetStableItemId(record.CharName);
            long id = record.GachaTs * 100000 + record.Position * 100 + hash % 100;
            return id == long.MinValue ? long.MaxValue : Math.Abs(id);
        }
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


    private static string? EmptyToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }


    private enum ArknightsGachaExportMode
    {
        Official,
        Derived,
    }

}
