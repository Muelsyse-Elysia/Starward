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

internal partial class ArknightsGachaService : GachaLogService
{

    private const string GachaInfoUpdatedAtKey = "arknights_gacha_info_updated_at";

    private const string GachaPoolUpdatedAtKey = "arknights_gacha_pool_updated_at";

    private const string AvatarUrlPrefix = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/avatar/";

    private const string UnknownLimitedPoolKey = "未知限定池";

    private const string UnknownPoolName = "未知卡池";

    private const string FirstTenGuaranteeUsedText = "5★首次十连保底：已使用";

    private const string FirstTenGuaranteeUnusedText = "5★首次十连保底：未使用";

    private static readonly TimeSpan GachaInfoRefreshInterval = TimeSpan.FromDays(7);

    private static readonly TimeSpan GachaPoolRefreshInterval = TimeSpan.FromDays(7);

    private static readonly TimeZoneInfo ChinaTimeZone = TimeZoneInfo.CreateCustomTimeZone("UTC+8", TimeSpan.FromHours(8), "UTC+8", "UTC+8");


    protected override GameBiz CurrentGameBiz => ActiveGameBiz;

    public GameBiz ActiveGameBiz { get; private set; } = GameBiz.arknights_cn;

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


    public void SetActiveGameBiz(GameBiz gameBiz)
    {
        if (!IsSupportedGameBiz(gameBiz))
        {
            throw new NotSupportedException($"Hypergryph gacha records are not supported for {gameBiz}.");
        }
        ActiveGameBiz = gameBiz;
    }


    public static bool IsSupportedGameBiz(GameBiz gameBiz)
    {
        return gameBiz.Value is GameBiz.arknights_cn
            or GameBiz.arknights_bilibili
            or GameBiz.arknights_global
            or GameBiz.endfield_cn
            or GameBiz.endfield_global
            or GameBiz.endfield_bilibili;
    }


    public static bool SupportsAccountCenterSync(GameBiz gameBiz)
    {
        return gameBiz.Value is GameBiz.arknights_cn;
    }


    public override List<long> GetUids()
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<long>($"SELECT DISTINCT Uid FROM {GachaTableName} WHERE GameBiz = @GameBiz;", new { GameBiz = CurrentGameBiz }).ToList();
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
            WHERE GameBiz = @GameBiz AND Uid = @uid
            ORDER BY GachaTs, Position, CharName;
            """, new { GameBiz = CurrentGameBiz, uid }).ToList();

        var icons = GetIcons(records);
        var list = records.Select(record => ToGachaLogItemEx(record, pools, icons)).ToList();
        var queryGachaTypeValues = QueryGachaTypes.Select(x => x.Value).ToHashSet();
        foreach (var group in list.Where(x => queryGachaTypeValues.Contains(x.GachaType)).GroupBy(GetSixStarPityScopeKey))
        {
            SetSixStarPity(group);
        }
        return list;
    }


    public async Task<long> GetGachaLogByAccountCenterAsync(ArknightsGachaCredentials credentials, bool _, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        if (!SupportsAccountCenterSync(credentials.GameBiz))
        {
            throw new NotSupportedException($"Account Center gacha sync is not verified for {credentials.GameBiz}.");
        }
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
                    list.Add(ToGachaRecord(credentials.GameBiz, credentials.Uid, category, item));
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
        int oldCount = dapper.QueryFirstOrDefault<int>($"SELECT COUNT(*) FROM {GachaTableName} WHERE GameBiz = @GameBiz AND Uid = @Uid;", new { credentials.GameBiz, credentials.Uid });
        var mergeSummary = new ArknightsGachaImportSummary { Source = ArknightsGachaImportSource.Official, Uid = credentials.Uid };
        InsertGachaRecords(CreateOfficialMillisecondsRecords(list), mergeSummary);
        if (mergeSummary.ConflictCount > 0)
        {
            _logger.LogWarning("Arknights gacha sync kept existing values for {ConflictCount} conflicting fields (Uid: {Uid}).", mergeSummary.ConflictCount, credentials.Uid);
        }
        if (mergeSummary.TimestampUpgradeCount > 0)
        {
            _logger.LogInformation("Arknights gacha sync upgraded {Count} second-level records to official millisecond timestamps (Uid: {Uid}).", mergeSummary.TimestampUpgradeCount, credentials.Uid);
        }
        int newCount = dapper.QueryFirstOrDefault<int>($"SELECT COUNT(*) FROM {GachaTableName} WHERE GameBiz = @GameBiz AND Uid = @Uid;", new { credentials.GameBiz, credentials.Uid });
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


    private static ArknightsGachaRecord ToGachaRecord(GameBiz gameBiz, long uid, ArknightsGachaCategory category, ArknightsGachaHistoryItem item)
    {
        return new ArknightsGachaRecord
        {
            GameBiz = gameBiz,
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


    private static int InsertGachaRecords(List<NormalizedArknightsGachaRecord> records, ArknightsGachaImportSummary summary)
    {
        if (records.Count == 0)
        {
            return 0;
        }

        NormalizeRecords(records);
        var cachedPools = GetCachedGachaPools();
        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        int affect = 0;
        foreach (var item in records)
        {
            RepairTimestampPrecision(dapper, t, item, summary, cachedPools);
            var old = QueryRecordByUniqueKey(dapper, t, item.Record);
            if (old is null)
            {
                affect += InsertRecord(dapper, t, item.Record);
                continue;
            }

            var merged = MergeRecord(old, item, cachedPools, summary);
            if (!RecordEquals(old, merged))
            {
                affect += UpdateRecord(dapper, t, merged, old);
            }
        }
        t.Commit();
        summary.InsertedOrAffected += affect;
        return affect;
    }


    private static void NormalizeRecords(List<NormalizedArknightsGachaRecord> records)
    {
        foreach (var item in records)
        {
            var record = item.Record;
            record.CategoryId = EmptyToNull(record.CategoryId);
            record.CategoryName = EmptyToNull(record.CategoryName);
            record.PoolName = EmptyToNull(record.PoolName);
            record.CharName = record.CharName.Trim();
            record.Lang = EmptyToNull(record.Lang);
        }
    }


    private static void RepairTimestampPrecision(System.Data.IDbConnection dapper, System.Data.IDbTransaction transaction, NormalizedArknightsGachaRecord item, ArknightsGachaImportSummary summary, IReadOnlyCollection<ArknightsGachaPool> pools)
    {
        var record = item.Record;
        long unixSeconds = record.GachaTs / 1000;
        long secondStartUnixMilliseconds = unixSeconds * 1000;
        long secondEndUnixMilliseconds = secondStartUnixMilliseconds + 1000;
        var existing = dapper.Query<ArknightsGachaRecord>("""
            SELECT *
            FROM ArknightsGachaRecord
            WHERE GameBiz = @GameBiz
              AND Uid = @Uid
              AND Position = @Position
              AND CharName = @CharName
              AND Rarity = @Rarity
              AND GachaTs >= @SecondStartUnixMilliseconds
              AND GachaTs < @SecondEndUnixMilliseconds
            ORDER BY GachaTs;
            """, new
        {
            record.GameBiz,
            record.Uid,
            record.Position,
            record.CharName,
            record.Rarity,
            SecondStartUnixMilliseconds = secondStartUnixMilliseconds,
            SecondEndUnixMilliseconds = secondEndUnixMilliseconds,
        }, transaction).ToList();

        if (item.TimestampPrecision is ArknightsGachaTimestampPrecision.SecondsFallback)
        {
            var millisecondRecord = existing.FirstOrDefault(x => x.GachaTs != secondStartUnixMilliseconds);
            if (millisecondRecord is not null)
            {
                record.GachaTs = millisecondRecord.GachaTs;
            }
            return;
        }

        if (item.Source is not ArknightsGachaImportSource.Official || record.GachaTs == secondStartUnixMilliseconds)
        {
            return;
        }

        var secondsRecord = existing.FirstOrDefault(x => x.GachaTs == secondStartUnixMilliseconds);
        if (secondsRecord is null)
        {
            return;
        }

        var targetMillisecondRecord = existing.FirstOrDefault(x => x.GachaTs == record.GachaTs);
        if (targetMillisecondRecord is null)
        {
            if (QueryRecordByUniqueKey(dapper, transaction, record) is not null)
            {
                return;
            }
            int updated = dapper.Execute("""
                UPDATE ArknightsGachaRecord
                SET GachaTs = @NewGachaTs
                WHERE GameBiz = @GameBiz AND Uid = @Uid AND Position = @Position AND GachaTs = @OldGachaTs AND CharName = @CharName;
                """, new
            {
                NewGachaTs = record.GachaTs,
                secondsRecord.GameBiz,
                secondsRecord.Uid,
                secondsRecord.Position,
                OldGachaTs = secondsRecord.GachaTs,
                secondsRecord.CharName,
            }, transaction);
            if (updated > 0)
            {
                summary.TimestampUpgradeCount += updated;
            }
            return;
        }

        var secondsItem = new NormalizedArknightsGachaRecord(secondsRecord, ArknightsGachaImportSource.Xiaoheihe, ArknightsGachaTimestampPrecision.SecondsFallback)
        {
            HasExplicitCategoryId = false,
            HasExplicitCategoryName = false,
        };
        var merged = MergeRecord(targetMillisecondRecord, secondsItem, pools, summary);
        if (!RecordEquals(targetMillisecondRecord, merged))
        {
            UpdateRecord(dapper, transaction, merged, targetMillisecondRecord);
        }
        dapper.Execute("""
            DELETE FROM ArknightsGachaRecord
            WHERE GameBiz = @GameBiz AND Uid = @Uid AND Position = @Position AND GachaTs = @GachaTs AND CharName = @CharName;
            """, secondsRecord, transaction);
        summary.TimestampUpgradeCount++;
    }


    private static ArknightsGachaRecord? QueryRecordByUniqueKey(System.Data.IDbConnection dapper, System.Data.IDbTransaction transaction, ArknightsGachaRecord record)
    {
        return dapper.QueryFirstOrDefault<ArknightsGachaRecord>("""
            SELECT *
            FROM ArknightsGachaRecord
            WHERE GameBiz = @GameBiz AND Uid = @Uid AND Position = @Position AND GachaTs = @GachaTs AND CharName = @CharName
            LIMIT 1;
            """, record, transaction);
    }


    private static int InsertRecord(System.Data.IDbConnection dapper, System.Data.IDbTransaction transaction, ArknightsGachaRecord record)
    {
        return dapper.Execute("""
            INSERT INTO ArknightsGachaRecord (GameBiz, Uid, CategoryId, CategoryName, PoolName, CharName, Rarity, IsNew, Position, GachaTs, Lang)
            VALUES (@GameBiz, @Uid, @CategoryId, @CategoryName, @PoolName, @CharName, @Rarity, @IsNew, @Position, @GachaTs, @Lang);
            """, record, transaction);
    }


    private static int UpdateRecord(System.Data.IDbConnection dapper, System.Data.IDbTransaction transaction, ArknightsGachaRecord record, ArknightsGachaRecord oldKey)
    {
        return dapper.Execute("""
            UPDATE ArknightsGachaRecord
            SET CategoryId = @CategoryId,
                CategoryName = @CategoryName,
                PoolName = @PoolName,
                Rarity = @Rarity,
                IsNew = @IsNew,
                Lang = @Lang
            WHERE GameBiz = @OldGameBiz AND Uid = @OldUid AND Position = @OldPosition AND GachaTs = @OldGachaTs AND CharName = @OldCharName;
            """, new
        {
            record.CategoryId,
            record.CategoryName,
            record.PoolName,
            record.Rarity,
            record.IsNew,
            record.Lang,
            OldGameBiz = oldKey.GameBiz,
            OldUid = oldKey.Uid,
            OldPosition = oldKey.Position,
            OldGachaTs = oldKey.GachaTs,
            OldCharName = oldKey.CharName,
        }, transaction);
    }


    private static ArknightsGachaRecord MergeRecord(ArknightsGachaRecord old, NormalizedArknightsGachaRecord incoming, IReadOnlyCollection<ArknightsGachaPool> pools, ArknightsGachaImportSummary summary)
    {
        var merged = CloneRecord(old);
        var record = incoming.Record;
        merged.CategoryId = MergeCategoryField(merged.CategoryId, record.CategoryId, old, incoming, pools, summary, isCategoryId: true);
        merged.CategoryName = MergeCategoryField(merged.CategoryName, record.CategoryName, old, incoming, pools, summary, isCategoryId: false);
        merged.PoolName = MergeStringField(merged.PoolName, record.PoolName, summary);
        if (merged.Rarity != record.Rarity)
        {
            summary.ConflictCount++;
        }
        merged.IsNew = MergeBoolField(merged.IsNew, record.IsNew, summary);
        merged.Lang = MergeStringField(merged.Lang, record.Lang, summary);
        return merged;
    }


    private static string? MergeCategoryField(string? oldValue, string? newValue, ArknightsGachaRecord oldRecord, NormalizedArknightsGachaRecord incoming, IReadOnlyCollection<ArknightsGachaPool> pools, ArknightsGachaImportSummary summary, bool isCategoryId)
    {
        if (string.IsNullOrWhiteSpace(newValue))
        {
            return oldValue;
        }
        if (string.IsNullOrWhiteSpace(oldValue))
        {
            return newValue;
        }
        if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            return oldValue;
        }

        bool explicitCategory = isCategoryId ? incoming.HasExplicitCategoryId : incoming.HasExplicitCategoryName;
        if (incoming.Source is ArknightsGachaImportSource.Official && explicitCategory && TryInferCategory(oldRecord, pools, out var inferred))
        {
            string? inferredValue = isCategoryId ? inferred.Id : inferred.Name;
            if (string.Equals(oldValue, inferredValue, StringComparison.Ordinal))
            {
                summary.CategoryOverrideCount++;
                return newValue;
            }
        }
        summary.ConflictCount++;
        return oldValue;
    }


    private static string? MergeStringField(string? oldValue, string? newValue, ArknightsGachaImportSummary summary)
    {
        if (string.IsNullOrWhiteSpace(newValue))
        {
            return oldValue;
        }
        if (string.IsNullOrWhiteSpace(oldValue))
        {
            return newValue;
        }
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            summary.ConflictCount++;
        }
        return oldValue;
    }


    private static bool? MergeBoolField(bool? oldValue, bool? newValue, ArknightsGachaImportSummary summary)
    {
        if (!newValue.HasValue)
        {
            return oldValue;
        }
        if (!oldValue.HasValue)
        {
            return newValue;
        }
        if (oldValue.Value != newValue.Value)
        {
            summary.ConflictCount++;
        }
        return oldValue;
    }


    private static bool RecordEquals(ArknightsGachaRecord left, ArknightsGachaRecord right)
    {
        return left.Rarity == right.Rarity
            && left.IsNew == right.IsNew
            && string.Equals(left.CategoryId, right.CategoryId, StringComparison.Ordinal)
            && string.Equals(left.CategoryName, right.CategoryName, StringComparison.Ordinal)
            && string.Equals(left.PoolName, right.PoolName, StringComparison.Ordinal)
            && string.Equals(left.Lang, right.Lang, StringComparison.Ordinal);
    }


    private static ArknightsGachaRecord CloneRecord(ArknightsGachaRecord record)
    {
        return new ArknightsGachaRecord
        {
            GameBiz = record.GameBiz,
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
        };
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

                bool isLimitedHeadhunting = type.Value == ArknightsGachaType.LimitedHeadhunting;
                IReadOnlyDictionary<string, int>? limitedPoolTotalCounts = null;
                if (isLimitedHeadhunting)
                {
                    limitedPoolTotalCounts = list.GroupBy(GetLimitedPityGroupKey)
                                                 .ToDictionary(x => x.Key, x => x.Count(), StringComparer.Ordinal);
                }

                string recentSixStarScopeKey = GetSixStarPityScopeKey(list.Last());
                var queryGachaTypeValues = QueryGachaTypes.Select(x => x.Value).ToHashSet();
                var currentSixStarPityItems = allItems.Where(x => queryGachaTypeValues.Contains(x.GachaType)
                                                               && string.Equals(GetSixStarPityScopeKey(x), recentSixStarScopeKey, StringComparison.Ordinal))
                                                      .ToList();
                string recentPoolKey = GetConcretePoolGroupKey(list.Last());
                var currentFiveStarPityItems = list.Where(x => string.Equals(GetConcretePoolGroupKey(x), recentPoolKey, StringComparison.Ordinal)).ToList();
                foreach (var group in list.GroupBy(GetConcretePoolGroupKey))
                {
                    SetFiveStarPity(group);
                }

                stats.Pity_5 = GetCurrentPity(currentSixStarPityItems, 6);
                stats.Average_5 = stats.Count_5 == 0 ? 0 : (double)(stats.Count - stats.Pity_5) / stats.Count_5;
                stats.Pity_4 = GetCurrentPity(currentFiveStarPityItems, 5);
                stats.ArknightsFirstTenGuaranteeText = GetFirstTenGuaranteeText(list);
                stats.List_5 = CreateRarityListWithPoolSeparators(list, 6, type.Value, limitedPoolTotalCounts);
                stats.List_4 = CreateRarityListWithPoolSeparators(list, 5, type.Value, limitedPoolTotalCounts);

                stats.List_5.Insert(0, new GachaLogItemEx
                {
                    GachaType = type.Value,
                    Name = Lang.GachaStatsCard_Pity,
                    Pity = stats.Pity_5,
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


    private static List<GachaLogItemEx> CreateRarityListWithPoolSeparators(List<GachaLogItemEx> items, int rankType, int displayGachaType, IReadOnlyDictionary<string, int>? limitedPoolTotalCounts = null)
    {
        var result = new List<GachaLogItemEx>();
        bool showLimitedPoolCount = displayGachaType == ArknightsGachaType.LimitedHeadhunting && limitedPoolTotalCounts is not null;
        string? previousPoolKey = null;
        foreach (var item in items.Where(x => x.RankType == rankType).Reverse())
        {
            string poolName = GetPoolDisplayName(item);
            string poolKey = showLimitedPoolCount ? GetLimitedPityGroupKey(item) : poolName;
            if (!string.Equals(poolKey, previousPoolKey, StringComparison.Ordinal))
            {
                string? rightText = null;
                if (showLimitedPoolCount && limitedPoolTotalCounts!.TryGetValue(poolKey, out int totalCount))
                {
                    rightText = $"{totalCount} 抽";
                }
                result.Add(new GachaLogItemEx
                {
                    GachaType = displayGachaType,
                    Name = poolName,
                    GroupHeaderText = poolName,
                    GroupHeaderRightText = rightText,
                    IsGroupHeader = true,
                    Time = item.Time,
                    PoolName = poolName,
                    GachaPoolId = item.GachaPoolId,
                });
                previousPoolKey = poolKey;
            }
            result.Add(item);
        }
        return result;
    }


    private static void SetSixStarPity(IEnumerable<GachaLogItemEx> items)
    {
        int index = 0;
        int pity = 0;
        foreach (var item in items)
        {
            item.Index = ++index;
            item.Pity = ++pity;
            if (item.RankType == 6)
            {
                pity = 0;
            }
        }
    }


    private static void SetFiveStarPity(IEnumerable<GachaLogItemEx> items)
    {
        int pity = 0;
        foreach (var item in items)
        {
            pity++;
            if (item.RankType == 5)
            {
                item.Pity = pity;
                pity = 0;
            }
        }
    }


    private static int GetCurrentPity(IReadOnlyList<GachaLogItemEx> items, int resetRankType)
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i].RankType == resetRankType)
            {
                return items.Count - 1 - i;
            }
        }
        return items.Count;
    }


    private static string GetFirstTenGuaranteeText(List<GachaLogItemEx> items)
    {
        string recentPoolKey = GetConcretePoolGroupKey(items.Last());
        bool used = items.Where(x => string.Equals(GetConcretePoolGroupKey(x), recentPoolKey, StringComparison.Ordinal))
                         .Take(10)
                         .Any(x => x.RankType >= 5);
        return used ? FirstTenGuaranteeUsedText : FirstTenGuaranteeUnusedText;
    }


    private static string GetLimitedPityGroupKey(GachaLogItemEx item)
    {
        return GetPoolGroupKey(item, UnknownLimitedPoolKey);
    }


    private static string GetConcretePoolGroupKey(GachaLogItemEx item)
    {
        return GetPoolGroupKey(item, UnknownPoolName);
    }


    private static string GetSixStarPityScopeKey(GachaLogItemEx item)
    {
        if (ShouldUseConcreteSixStarPityScope(item))
        {
            return $"pool:{GetConcretePoolGroupKey(item)}";
        }
        return $"type:{item.GachaType}";
    }


    private static bool ShouldUseConcreteSixStarPityScope(GachaLogItemEx item)
    {
        string? gachaPoolId = item.GachaPoolId;
        if (!string.IsNullOrWhiteSpace(gachaPoolId))
        {
            if (IsOfficialLimitedException(gachaPoolId)
                || gachaPoolId.StartsWith("LIMITED", StringComparison.OrdinalIgnoreCase)
                || gachaPoolId.StartsWith("LINKAGE", StringComparison.OrdinalIgnoreCase)
                || gachaPoolId.StartsWith("CLASSIC_ATTAIN", StringComparison.OrdinalIgnoreCase)
                || gachaPoolId.StartsWith("ATTAIN", StringComparison.OrdinalIgnoreCase)
                || gachaPoolId.StartsWith("RETURN", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (gachaPoolId.StartsWith("SPECIAL", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        if (ContainsAny(item.PoolName, "跨年欢庆"))
        {
            return true;
        }
        return item.GachaType is ArknightsGachaType.LimitedHeadhunting or ArknightsGachaType.SpecialHeadhunting;
    }


    private static string GetPoolGroupKey(GachaLogItemEx item, string unknownPoolKey)
    {
        string? gachaPoolId = item.GachaPoolId;
        if (!string.IsNullOrWhiteSpace(gachaPoolId))
        {
            return gachaPoolId.Trim();
        }
        string? poolName = item.PoolName;
        if (!string.IsNullOrWhiteSpace(poolName))
        {
            return poolName.Trim();
        }
        return unknownPoolKey;
    }


    private static string GetPoolDisplayName(GachaLogItemEx item)
    {
        string? poolName = item.PoolName;
        return string.IsNullOrWhiteSpace(poolName) ? UnknownPoolName : poolName.Trim();
    }


    public override int DeleteUid(long uid)
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Execute($"DELETE FROM {GachaTableName} WHERE GameBiz = @GameBiz AND Uid = @uid;", new { GameBiz = CurrentGameBiz, uid });
    }


    public override int DeleteGachaLogByTime(long uid, DateTime begin, DateTime end)
    {
        long beginGachaTs = ToChinaTimeOffset(begin).ToUnixTimeMilliseconds();
        long endGachaTs = ToChinaTimeOffset(end).ToUnixTimeMilliseconds();
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Execute($"DELETE FROM {GachaTableName} WHERE GameBiz = @GameBiz AND Uid = @uid AND GachaTs >= @beginGachaTs AND GachaTs <= @endGachaTs;", new { GameBiz = CurrentGameBiz, uid, beginGachaTs, endGachaTs });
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
        return dapper.Query<ArknightsGachaRecord>($"SELECT * FROM {GachaTableName} WHERE GameBiz = @GameBiz AND Uid = @uid ORDER BY GachaTs, Position, CharName;", new { GameBiz = CurrentGameBiz, uid }).ToList();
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
            GachaPoolId = match?.GachaPoolId,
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
        type = GetGachaTypeOverrideFromPoolName(record.PoolName);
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
            if (IsOfficialLimitedException(id))
            {
                return ArknightsGachaType.LimitedHeadhunting;
            }
            if (id.StartsWith("SPECIAL", StringComparison.OrdinalIgnoreCase))
            {
                return ArknightsGachaType.StandardHeadhunting;
            }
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
                "LINKAGE" or "ATTAIN" or "RETURN" => ArknightsGachaType.SpecialHeadhunting,
                _ => null,
            };
            if (type.HasValue)
            {
                return type.Value;
            }
        }
        if (ContainsAny(pool.GachaPoolName, "定向甄选"))
        {
            return ArknightsGachaType.StandardHeadhunting;
        }
        return pool.GachaRuleType switch
        {
            0 or 5 or 8 or 9 => ArknightsGachaType.StandardHeadhunting,
            1 => ArknightsGachaType.LimitedHeadhunting,
            4 or 6 or 7 or 10 => ArknightsGachaType.KernelHeadhunting,
            2 or 3 or 11 => ArknightsGachaType.SpecialHeadhunting,
            _ => null,
        };
    }


    private static bool IsOfficialLimitedException(string? gachaPoolId)
    {
        return string.Equals(gachaPoolId?.Trim(), "NORM_6_0_4", StringComparison.OrdinalIgnoreCase);
    }


    private static int? GetGachaTypeOverrideFromPoolName(string? value)
    {
        if (ContainsAny(value, "地生五金"))
        {
            return ArknightsGachaType.LimitedHeadhunting;
        }
        if (ContainsAny(value, "定向甄选"))
        {
            return ArknightsGachaType.StandardHeadhunting;
        }
        return null;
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
        if (ContainsAny(value, "地生五金"))
        {
            return ArknightsGachaType.LimitedHeadhunting;
        }
        if (ContainsAny(value, "标准", "常驻标准", "标准选调", "联合行动", "前路回响", "定向甄选", "NORM", "DOUBLE"))
        {
            return ArknightsGachaType.StandardHeadhunting;
        }
        if (ContainsAny(value, "联动", "特殊", "定向寻访", "跨年欢庆", "复刻", "归航", "LINKAGE", "SPECIAL", "ATTAIN", "RETURN"))
        {
            return ArknightsGachaType.SpecialHeadhunting;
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
