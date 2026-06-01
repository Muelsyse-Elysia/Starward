// 文件说明：ArknightsGachaService.Import 封装明日方舟 JSON 导入来源识别、解析、规范化与导入汇总。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha.Arknights;
using Starward.Helpers;
using Starward.Core;
using Starward.Language;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Starward.Features.Gacha;

internal enum ArknightsGachaImportSource
{
    Official,
    Xiaoheihe,
}


internal enum ArknightsGachaTimestampPrecision
{
    SecondsFallback,
    MillisecondsOfficial,
}


internal sealed class NormalizedArknightsGachaRecord
{
    public ArknightsGachaRecord Record { get; }

    public ArknightsGachaImportSource Source { get; }

    public ArknightsGachaTimestampPrecision TimestampPrecision { get; set; }

    public bool HasExplicitCategoryId { get; set; }

    public bool HasExplicitCategoryName { get; set; }

    public NormalizedArknightsGachaRecord(ArknightsGachaRecord record, ArknightsGachaImportSource source, ArknightsGachaTimestampPrecision timestampPrecision)
    {
        Record = record;
        Source = source;
        TimestampPrecision = timestampPrecision;
    }
}


internal sealed class ArknightsGachaImportSummary
{
    public ArknightsGachaImportSource Source { get; set; }

    public long Uid { get; set; }

    public int ParsedRecords { get; set; }

    public int NormalizedRecords { get; set; }

    public int InsertedOrAffected { get; set; }

    public int FileDuplicateCount { get; set; }

    public int SkippedRecords { get; set; }

    public int SkippedGroups { get; set; }

    public int ConflictCount { get; set; }

    public int CategoryInferredCount { get; set; }

    public int CategoryMismatchWarningCount { get; set; }

    public int TimestampUpgradeCount { get; set; }

    public int CategoryOverrideCount { get; set; }

    public Dictionary<string, int> WarningReasons { get; } = [];

    public void AddWarning(string reason, int count = 1)
    {
        WarningReasons[reason] = WarningReasons.GetValueOrDefault(reason) + count;
    }
}


internal partial class ArknightsGachaService
{
    private const long MinReasonableUnixSeconds = 946684800; // 2000-01-01T00:00:00Z

    private const long MaxReasonableUnixSeconds = 4102444800; // 2100-01-01T00:00:00Z

    public static string GetImportSourceDisplayText(ArknightsGachaImportSource source)
    {
        return source is ArknightsGachaImportSource.Xiaoheihe
            ? Lang.GachaLogPage_ArknightsImportSourceXiaoheihe
            : Lang.GachaLogPage_ArknightsImportSourceOfficial;
    }


    public static ArknightsGachaImportSource DetectImportSourceHint(string file)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var root = document.RootElement;
            if (root.ValueKind is not JsonValueKind.Object)
            {
                return ArknightsGachaImportSource.Official;
            }
            if (TryGetProperty(root, "list", out var listElement) && listElement.ValueKind is JsonValueKind.Array)
            {
                return ArknightsGachaImportSource.Official;
            }
            if (TryGetProperty(root, "data", out var dataElement) && dataElement.ValueKind is JsonValueKind.Object)
            {
                return ArknightsGachaImportSource.Xiaoheihe;
            }
            if (HasRootTimestampGroup(root))
            {
                return ArknightsGachaImportSource.Xiaoheihe;
            }
        }
        catch
        {
        }
        return ArknightsGachaImportSource.Official;
    }


    public override long ImportGachaLog(string file)
    {
        return ImportGachaLog(file, null, ArknightsGachaImportSource.Official);
    }


    public bool ImportNeedsCurrentUid(string file, ArknightsGachaImportSource source)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var root = document.RootElement;
        return source switch
        {
            ArknightsGachaImportSource.Xiaoheihe => XiaoheiheNeedsCurrentUid(root),
            _ => OfficialNeedsCurrentUid(root),
        };
    }


    public long ImportGachaLog(string file, long? currentUid, ArknightsGachaImportSource source)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var summary = new ArknightsGachaImportSummary { Source = source };
        var records = source switch
        {
            ArknightsGachaImportSource.Xiaoheihe => ParseXiaoheiheImport(document.RootElement, CurrentGameBiz, currentUid, summary),
            _ => ParseOfficialImport(document.RootElement, CurrentGameBiz, currentUid, summary),
        };

        if (records.Count == 0)
        {
            ShowNoImportableRecordSummary(summary);
            return 0;
        }

        DeduplicateImportRecords(records, summary);
        InferMissingCategories(records, summary);
        summary.NormalizedRecords = records.Count;
        summary.Uid = records.First().Record.Uid;
        InsertGachaRecords(records, summary);
        ShowImportSummary(summary);
        return summary.Uid;
    }


    private static List<NormalizedArknightsGachaRecord> CreateOfficialMillisecondsRecords(List<ArknightsGachaRecord> records)
    {
        return records.Select(x => new NormalizedArknightsGachaRecord(x, ArknightsGachaImportSource.Official, ArknightsGachaTimestampPrecision.MillisecondsOfficial)
        {
            HasExplicitCategoryId = !string.IsNullOrWhiteSpace(x.CategoryId),
            HasExplicitCategoryName = !string.IsNullOrWhiteSpace(x.CategoryName),
        }).ToList();
    }


    private static bool OfficialNeedsCurrentUid(JsonElement root)
    {
        if (root.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }
        if (TryGetProperty(root, "info", out var infoElement) && TryGetPositiveUid(infoElement, out _))
        {
            return false;
        }
        if (!TryGetProperty(root, "list", out var listElement) || listElement.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }
        if (listElement.GetArrayLength() == 0)
        {
            return false;
        }
        var uids = new HashSet<long>();
        foreach (var item in listElement.EnumerateArray())
        {
            if (TryGetProperty(item, "uid", out var uidElement) && TryParsePositiveUid(uidElement, out long uid))
            {
                uids.Add(uid);
            }
        }
        return uids.Count == 0 && HasPotentialOfficialRecords(listElement);
    }


    private static bool XiaoheiheNeedsCurrentUid(JsonElement root)
    {
        if (root.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }
        if (TryGetProperty(root, "info", out var infoElement) && TryGetPositiveUid(infoElement, out _))
        {
            return false;
        }
        if (TryGetProperty(root, "data", out var dataElement) && dataElement.ValueKind is JsonValueKind.Object)
        {
            return HasPotentialXiaoheiheRecords(dataElement);
        }
        return HasPotentialXiaoheiheRecords(root);
    }


    private List<NormalizedArknightsGachaRecord> ParseOfficialImport(JsonElement root, GameBiz gameBiz, long? currentUid, ArknightsGachaImportSummary summary)
    {
        if (root.ValueKind is not JsonValueKind.Object)
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_OfficialImportRequiresObjectWithList);
        }
        ValidateExportApp(root, ArknightsGachaImportSource.Official);
        bool hasList = TryGetProperty(root, "list", out var listElement);
        bool hasData = TryGetProperty(root, "data", out _);
        if (hasList && hasData)
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_ImportContainsListAndData);
        }
        if (!hasList || listElement.ValueKind is not JsonValueKind.Array)
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_OfficialImportRequiresList);
        }
        if (listElement.GetArrayLength() == 0)
        {
            return [];
        }

        JsonElement infoElement = default;
        bool hasInfo = TryGetProperty(root, "info", out infoElement) && infoElement.ValueKind is JsonValueKind.Object;
        long infoUid = hasInfo && TryGetPositiveUid(infoElement, out long uid) ? uid : 0;
        string? infoLang = hasInfo ? GetStrictString(infoElement, "lang") : null;
        long fileUid = ResolveOfficialUid(listElement, infoUid, currentUid);
        if (fileUid <= 0)
        {
            return [];
        }
        var records = new List<NormalizedArknightsGachaRecord>();
        int index = 0;
        foreach (var item in listElement.EnumerateArray())
        {
            index++;
            summary.ParsedRecords++;
            if (TryParseOfficialRecord(item, gameBiz, fileUid, infoLang, out var record, out var precision, out string reason, out bool invalidIsNew, out bool hasCategoryId, out bool hasCategoryName))
            {
                if (invalidIsNew)
                {
                    summary.AddWarning(Lang.ArknightsGachaService_WarningInvalidIsNewSavedNull);
                }
                records.Add(new NormalizedArknightsGachaRecord(record, ArknightsGachaImportSource.Official, precision)
                {
                    HasExplicitCategoryId = hasCategoryId,
                    HasExplicitCategoryName = hasCategoryName,
                });
            }
            else
            {
                summary.SkippedRecords++;
                summary.AddWarning(string.Format(Lang.ArknightsGachaService_WarningOfficialRecordSkippedWithIndex, index, reason));
            }
        }
        return records;
    }


    private static long ResolveOfficialUid(JsonElement listElement, long infoUid, long? currentUid)
    {
        var recordUids = new HashSet<long>();
        foreach (var item in listElement.EnumerateArray())
        {
            if (TryGetProperty(item, "uid", out var uidElement) && TryParsePositiveUid(uidElement, out long uid))
            {
                recordUids.Add(uid);
            }
        }
        if (infoUid > 0)
        {
            if (recordUids.Any(x => x != infoUid))
            {
                throw new InvalidDataException(Lang.ArknightsGachaService_InfoUidMismatch);
            }
            return infoUid;
        }
        if (recordUids.Count > 1)
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_ImportContainsMultipleUid);
        }
        if (recordUids.Count == 1)
        {
            return recordUids.First();
        }
        if (currentUid is > 0)
        {
            return currentUid.Value;
        }
        if (!HasPotentialOfficialRecords(listElement))
        {
            return 0;
        }
        throw new InvalidDataException(Lang.ArknightsGachaService_ImportMissingUid);
    }


    private static bool TryParseOfficialRecord(JsonElement element, GameBiz gameBiz, long uid, string? infoLang, out ArknightsGachaRecord record, out ArknightsGachaTimestampPrecision precision, out string reason, out bool invalidIsNew, out bool hasCategoryId, out bool hasCategoryName)
    {
        record = new ArknightsGachaRecord();
        precision = ArknightsGachaTimestampPrecision.SecondsFallback;
        reason = "";
        invalidIsNew = false;
        hasCategoryId = TryGetProperty(element, ["category_id", "CategoryId"], out var categoryIdElement) && IsNonEmptyStringLike(categoryIdElement);
        hasCategoryName = TryGetProperty(element, ["category_name", "CategoryName"], out var categoryNameElement) && IsNonEmptyStringLike(categoryNameElement);

        string? charName = GetStrictString(element, "charName", "CharName");
        if (string.IsNullOrWhiteSpace(charName))
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingCharName;
            return false;
        }
        if (!TryGetProperty(element, ["rarity", "Rarity"], out var rarityElement) || !TryParseRarity(rarityElement, out int rarity))
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingOrInvalidRarity;
            return false;
        }
        if (!TryGetProperty(element, ["gachaTs", "GachaTs"], out var gachaTsElement) || !TryParseGachaTs(gachaTsElement, out long gachaTs, out precision))
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingOrInvalidGachaTs;
            return false;
        }
        if (!TryGetProperty(element, ["pos", "position", "Position"], out var positionElement) || !TryParseNonNegativeLong(positionElement, out long position))
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingOrInvalidPos;
            return false;
        }

        bool? isNew = null;
        if (TryGetProperty(element, ["isNew", "IsNew"], out var isNewElement) && !TryParseStrictBool(isNewElement, out isNew))
        {
            invalidIsNew = true;
        }

        record = new ArknightsGachaRecord
        {
            GameBiz = gameBiz,
            Uid = uid,
            CategoryId = EmptyToNull(GetString(element, "category_id", "CategoryId")),
            CategoryName = EmptyToNull(GetString(element, "category_name", "CategoryName")),
            PoolName = EmptyToNull(GetString(element, "poolName", "PoolName")),
            CharName = charName.Trim(),
            Rarity = rarity,
            IsNew = isNew,
            Position = position,
            GachaTs = gachaTs,
            Lang = EmptyToNull(GetStrictString(element, "lang", "Lang") ?? infoLang),
        };
        return true;
    }


    private List<NormalizedArknightsGachaRecord> ParseXiaoheiheImport(JsonElement root, GameBiz gameBiz, long? currentUid, ArknightsGachaImportSummary summary)
    {
        if (root.ValueKind is not JsonValueKind.Object)
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_XiaoheiheImportRequiresObject);
        }
        ValidateExportApp(root, ArknightsGachaImportSource.Xiaoheihe);
        if (TryGetProperty(root, "list", out _))
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_XiaoheiheImportRejectsList);
        }
        if (TryGetProperty(root, "records", out _) || TryGetProperty(root, "gacha", out _))
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_XiaoheiheImportRejectsAliasFields);
        }

        JsonElement infoElement = default;
        bool hasInfo = TryGetProperty(root, "info", out infoElement) && infoElement.ValueKind is JsonValueKind.Object;
        long uid = hasInfo && TryGetPositiveUid(infoElement, out long infoUid) ? infoUid : currentUid ?? 0;
        string lang = EmptyToNull(hasInfo ? GetStrictString(infoElement, "lang") : null) ?? "zh-cn";

        bool hasData = TryGetProperty(root, "data", out var dataElement);
        JsonElement groupRoot;
        if (hasData)
        {
            if (dataElement.ValueKind is not JsonValueKind.Object)
            {
                throw new InvalidDataException(Lang.ArknightsGachaService_XiaoheiheDataRequiresObject);
            }
            if (HasRootTimestampGroup(root))
            {
                throw new InvalidDataException(Lang.ArknightsGachaService_XiaoheiheImportRejectsMixedDataAndRootGroups);
            }
            groupRoot = dataElement;
        }
        else
        {
            groupRoot = root;
        }

        var records = new List<NormalizedArknightsGachaRecord>();
        foreach (var group in groupRoot.EnumerateObject())
        {
            if (string.Equals(group.Name, "info", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (!TryParseUnixSecondsKey(group.Name, out long unixSeconds))
            {
                summary.SkippedGroups++;
                summary.AddWarning(Lang.ArknightsGachaService_WarningSkippedInvalidTimestampGroup);
                continue;
            }
            if (!TryParseXiaoheiheGroup(group.Value, gameBiz, uid, lang, unixSeconds, records, summary, out string reason))
            {
                summary.SkippedGroups++;
                summary.AddWarning(reason);
            }
        }
        if (records.Count > 0 && uid <= 0)
        {
            throw new InvalidDataException(Lang.ArknightsGachaService_ImportMissingUid);
        }
        return records;
    }


    private static bool TryParseXiaoheiheGroup(JsonElement group, GameBiz gameBiz, long uid, string lang, long unixSeconds, List<NormalizedArknightsGachaRecord> records, ArknightsGachaImportSummary summary, out string reason)
    {
        reason = "";
        if (group.ValueKind is not JsonValueKind.Object)
        {
            reason = Lang.ArknightsGachaService_SkipReasonNonObjectGroup;
            return false;
        }
        string? poolName = GetStrictString(group, "p");
        if (string.IsNullOrWhiteSpace(poolName))
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingPoolNameGroup;
            return false;
        }
        if (!TryGetProperty(group, "c", out var charsElement) || charsElement.ValueKind is not JsonValueKind.Array)
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingCharacterArrayGroup;
            return false;
        }
        int length = charsElement.GetArrayLength();
        if (length == 0)
        {
            reason = Lang.ArknightsGachaService_SkipReasonEmptyCharacterArrayGroup;
            return false;
        }
        if (length > 10)
        {
            summary.AddWarning(Lang.ArknightsGachaService_WarningXiaoheiheGroupHasMoreThanTenCharacters);
        }

        int index = 0;
        foreach (var item in charsElement.EnumerateArray())
        {
            summary.ParsedRecords++;
            if (TryParseXiaoheiheEntry(item, gameBiz, uid, lang, poolName, unixSeconds, index, out var record, out bool invalidIsNew, out string entryReason))
            {
                if (invalidIsNew)
                {
                    summary.AddWarning(Lang.ArknightsGachaService_WarningInvalidIsNewSavedNull);
                }
                records.Add(new NormalizedArknightsGachaRecord(record, ArknightsGachaImportSource.Xiaoheihe, ArknightsGachaTimestampPrecision.SecondsFallback));
            }
            else
            {
                summary.SkippedRecords++;
                summary.AddWarning(entryReason);
            }
            index++;
        }
        return true;
    }


    private static bool TryParseXiaoheiheEntry(JsonElement item, GameBiz gameBiz, long uid, string lang, string poolName, long unixSeconds, int position, out ArknightsGachaRecord record, out bool invalidIsNew, out string reason)
    {
        record = new ArknightsGachaRecord();
        invalidIsNew = false;
        reason = "";
        if (item.ValueKind is not JsonValueKind.Array || item.GetArrayLength() < 2)
        {
            reason = Lang.ArknightsGachaService_SkipReasonInvalidCharacterRecord;
            return false;
        }
        var values = item.EnumerateArray().ToArray();
        string? charName = GetStrictStringValue(values[0]);
        if (string.IsNullOrWhiteSpace(charName))
        {
            reason = Lang.ArknightsGachaService_SkipReasonMissingCharNameRecord;
            return false;
        }
        if (!TryParseRarity(values[1], out int rarity))
        {
            reason = Lang.ArknightsGachaService_SkipReasonInvalidRarityRecord;
            return false;
        }
        bool? isNew = null;
        if (values.Length > 2)
        {
            if (!TryParseStrictBool(values[2], out isNew))
            {
                invalidIsNew = true;
            }
        }
        else
        {
            invalidIsNew = true;
        }
        record = new ArknightsGachaRecord
        {
            GameBiz = gameBiz,
            Uid = uid,
            PoolName = poolName.Trim(),
            CharName = charName.Trim(),
            Rarity = rarity,
            IsNew = isNew,
            Position = position,
            GachaTs = unixSeconds * 1000,
            Lang = lang,
        };
        return true;
    }


    private void DeduplicateImportRecords(List<NormalizedArknightsGachaRecord> records, ArknightsGachaImportSummary summary)
    {
        var deduped = records.GroupBy(x => new ImportIdentity(x.Record.GameBiz, x.Record.Uid, x.Record.GachaTs / 1000, x.Record.Position, x.Record.CharName, x.Record.Rarity))
                             .Select(group => MergeFileDuplicates(group.ToList(), summary))
                             .ToList();
        summary.FileDuplicateCount += records.Count - deduped.Count;
        records.Clear();
        records.AddRange(deduped);
    }


    private NormalizedArknightsGachaRecord MergeFileDuplicates(List<NormalizedArknightsGachaRecord> group, ArknightsGachaImportSummary summary)
    {
        var result = group.OrderByDescending(x => x.TimestampPrecision is ArknightsGachaTimestampPrecision.MillisecondsOfficial)
                          .First();
        foreach (var item in group)
        {
            if (ReferenceEquals(item, result))
            {
                continue;
            }
            result.Record.CategoryId = MergeDuplicateField(result.Record.CategoryId, item.Record.CategoryId, summary);
            result.Record.CategoryName = MergeDuplicateField(result.Record.CategoryName, item.Record.CategoryName, summary);
            result.Record.PoolName = MergeDuplicateField(result.Record.PoolName, item.Record.PoolName, summary);
            result.Record.IsNew = MergeDuplicateBool(result.Record.IsNew, item.Record.IsNew, summary);
            result.Record.Lang = MergeDuplicateField(result.Record.Lang, item.Record.Lang, summary);
            result.HasExplicitCategoryId |= item.HasExplicitCategoryId;
            result.HasExplicitCategoryName |= item.HasExplicitCategoryName;
        }
        return result;
    }


    private static string? MergeDuplicateField(string? target, string? value, ArknightsGachaImportSummary summary)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return target;
        }
        if (string.IsNullOrWhiteSpace(target))
        {
            return value;
        }
        if (!string.Equals(target, value, StringComparison.Ordinal))
        {
            summary.ConflictCount++;
        }
        return target;
    }


    private static bool? MergeDuplicateBool(bool? target, bool? value, ArknightsGachaImportSummary summary)
    {
        if (!value.HasValue)
        {
            return target;
        }
        if (!target.HasValue)
        {
            return value;
        }
        if (target.Value != value.Value)
        {
            summary.ConflictCount++;
        }
        return target;
    }


    private void InferMissingCategories(List<NormalizedArknightsGachaRecord> records, ArknightsGachaImportSummary summary)
    {
        if (!records.Any(x => NeedsCategoryInference(x.Record)))
        {
            WarnCategoryMismatch(records, summary, GetCachedGachaPools());
            return;
        }
        TryRefreshGachaPoolsIfNeeded();
        var pools = GetCachedGachaPools();
        foreach (var item in records)
        {
            if (NeedsCategoryInference(item.Record) && TryInferCategory(item.Record, pools, out var category))
            {
                bool inferred = false;
                if (string.IsNullOrWhiteSpace(item.Record.CategoryId))
                {
                    item.Record.CategoryId = category.Id;
                    inferred = true;
                }
                if (string.IsNullOrWhiteSpace(item.Record.CategoryName))
                {
                    item.Record.CategoryName = category.Name;
                    inferred = true;
                }
                if (inferred)
                {
                    summary.CategoryInferredCount++;
                }
            }
        }
        WarnCategoryMismatch(records, summary, pools);
    }


    private static bool NeedsCategoryInference(ArknightsGachaRecord record)
    {
        return (!string.IsNullOrWhiteSpace(record.PoolName))
            && (string.IsNullOrWhiteSpace(record.CategoryId) || string.IsNullOrWhiteSpace(record.CategoryName));
    }


    private static void WarnCategoryMismatch(List<NormalizedArknightsGachaRecord> records, ArknightsGachaImportSummary summary, IReadOnlyCollection<ArknightsGachaPool> pools)
    {
        if (pools.Count == 0)
        {
            return;
        }
        foreach (var item in records)
        {
            if (!string.IsNullOrWhiteSpace(item.Record.CategoryId)
                && !string.IsNullOrWhiteSpace(item.Record.CategoryName)
                && TryInferCategory(item.Record, pools, out var category)
                && (!string.Equals(item.Record.CategoryId, category.Id, StringComparison.Ordinal)
                    || !string.Equals(item.Record.CategoryName, category.Name, StringComparison.Ordinal)))
            {
                summary.CategoryMismatchWarningCount++;
            }
        }
    }


    private static bool TryInferCategory(ArknightsGachaRecord record, IReadOnlyCollection<ArknightsGachaPool> pools, out (string Id, string Name) category)
    {
        category = default;
        var pool = MatchGachaPool(record, pools);
        if (pool is null)
        {
            return false;
        }
        int? type = GetGachaTypeFromPool(pool);
        if (!type.HasValue)
        {
            return false;
        }
        category = type.Value switch
        {
            ArknightsGachaType.StandardHeadhunting => ("normal", "标准寻访"),
            ArknightsGachaType.KernelHeadhunting => ("classic", "中坚寻访"),
            ArknightsGachaType.SpecialHeadhunting => ("special", "特殊寻访"),
            ArknightsGachaType.LimitedHeadhunting => GetLimitedCategory(pool),
            _ => default,
        };
        return !string.IsNullOrWhiteSpace(category.Id);
    }


    private static (string Id, string Name) GetLimitedCategory(ArknightsGachaPool pool)
    {
        int month = DateTimeOffset.FromUnixTimeSeconds(pool.OpenTime).ToOffset(ChinaTimeZone.BaseUtcOffset).Month;
        return month switch
        {
            1 or 2 => ("spring_fest", "限定寻访\n春节"),
            7 or 8 or 9 => ("summer_fest", "限定寻访\n夏季"),
            _ => ("anniver_fest", "限定寻访\n庆典"),
        };
    }


    private static void ShowNoImportableRecordSummary(ArknightsGachaImportSummary summary)
    {
        var parts = new List<string>
        {
            Lang.ArknightsGachaService_NoImportableRecords,
            string.Format(Lang.ArknightsGachaService_ImportSummarySource, GetImportSourceDisplayText(summary.Source)),
        };
        if (summary.SkippedGroups > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummarySkippedGroups, summary.SkippedGroups));
        }
        if (summary.SkippedRecords > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummarySkippedRecords, summary.SkippedRecords));
        }
        if (summary.WarningReasons.Count > 0)
        {
            parts.Add(FormatImportSummaryWarnings(summary));
        }
        InAppToast.MainWindow?.Warning(GetImportSourceDisplayText(summary.Source), string.Join(Lang.ArknightsGachaService_ImportSummaryPartSeparator, parts), 5000);
    }


    private void ShowImportSummary(ArknightsGachaImportSummary summary)
    {
        var parts = new List<string>
        {
            string.Format(Lang.ArknightsGachaService_ImportSummarySource, GetImportSourceDisplayText(summary.Source)),
            string.Format(Lang.ArknightsGachaService_ImportSummaryParsedRecords, summary.ParsedRecords),
            string.Format(Lang.ArknightsGachaService_ImportSummaryImportedOrMergedRecords, summary.NormalizedRecords),
        };
        if (summary.SkippedGroups > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummarySkippedGroups, summary.SkippedGroups));
        }
        if (summary.SkippedRecords > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummarySkippedRecords, summary.SkippedRecords));
        }
        if (summary.FileDuplicateCount > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummaryFileDuplicates, summary.FileDuplicateCount));
        }
        if (summary.ConflictCount > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummaryConflictsKeptExisting, summary.ConflictCount));
        }
        if (summary.CategoryInferredCount > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummaryInferredCategories, summary.CategoryInferredCount));
        }
        if (summary.CategoryMismatchWarningCount > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummaryCategoryMismatchWarnings, summary.CategoryMismatchWarningCount));
        }
        if (summary.TimestampUpgradeCount > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummaryOfficialTimestampUpgrades, summary.TimestampUpgradeCount));
        }
        if (summary.CategoryOverrideCount > 0)
        {
            parts.Add(string.Format(Lang.ArknightsGachaService_ImportSummaryOfficialCategoryOverrides, summary.CategoryOverrideCount));
        }
        if (summary.WarningReasons.Count > 0)
        {
            parts.Add(FormatImportSummaryWarnings(summary));
        }
        InAppToast.MainWindow?.Success($"Uid {summary.Uid}", string.Join(Lang.ArknightsGachaService_ImportSummaryPartSeparator, parts), 7000);
    }


    private static string FormatImportSummaryWarnings(ArknightsGachaImportSummary summary)
    {
        string warnings = string.Join(
            Lang.ArknightsGachaService_ImportSummaryWarningSeparator,
            summary.WarningReasons.Take(5).Select(x => string.Format(Lang.ArknightsGachaService_ImportSummaryWarningItem, x.Key, x.Value)));
        return string.Format(Lang.ArknightsGachaService_ImportSummaryWarnings, warnings);
    }


    private static void ValidateExportApp(JsonElement root, ArknightsGachaImportSource source)
    {
        foreach (string exportApp in GetExportAppMetadata(root))
        {
            bool isStarward = exportApp.Contains("Starward", StringComparison.OrdinalIgnoreCase);
            bool isXiaoheihe = exportApp.Contains("小黑盒", StringComparison.OrdinalIgnoreCase) || exportApp.Contains("xiaoheihe", StringComparison.OrdinalIgnoreCase) || exportApp.Contains("heybox", StringComparison.OrdinalIgnoreCase);
            if ((source is ArknightsGachaImportSource.Official && isXiaoheihe) || (source is ArknightsGachaImportSource.Xiaoheihe && isStarward))
            {
                throw new InvalidDataException(Lang.ArknightsGachaService_ImportMetadataSourceMismatch);
            }
        }
    }


    private static IEnumerable<string> GetExportAppMetadata(JsonElement root)
    {
        if (TryGetProperty(root, "info", out var infoElement))
        {
            string? infoExportApp = GetString(infoElement, "export_app");
            if (!string.IsNullOrWhiteSpace(infoExportApp))
            {
                yield return infoExportApp;
            }
        }
        string? rootExportApp = GetString(root, "export_app");
        if (!string.IsNullOrWhiteSpace(rootExportApp))
        {
            yield return rootExportApp;
        }
    }


    private static bool HasRootTimestampGroup(JsonElement root)
    {
        return HasTimestampGroup(root, skipRootMetadata: true);
    }


    private static bool HasTimestampGroup(JsonElement root, bool skipRootMetadata)
    {
        if (root.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }
        foreach (var property in root.EnumerateObject())
        {
            if (skipRootMetadata
                && (string.Equals(property.Name, "info", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(property.Name, "data", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(property.Name, "list", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            if (TryParseUnixSecondsKey(property.Name, out _) && property.Value.ValueKind is JsonValueKind.Object)
            {
                return true;
            }
        }
        return false;
    }


    private static bool HasPotentialOfficialRecords(JsonElement listElement)
    {
        foreach (var item in listElement.EnumerateArray())
        {
            if (item.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            if (!string.IsNullOrWhiteSpace(GetStrictString(item, "charName", "CharName"))
                && TryGetProperty(item, ["rarity", "Rarity"], out var rarityElement)
                && TryParseRarity(rarityElement, out _)
                && TryGetProperty(item, ["gachaTs", "GachaTs"], out var gachaTsElement)
                && TryParseGachaTs(gachaTsElement, out _, out _)
                && TryGetProperty(item, ["pos", "position", "Position"], out var positionElement)
                && TryParseNonNegativeLong(positionElement, out _))
            {
                return true;
            }
        }
        return false;
    }


    private static bool HasPotentialXiaoheiheRecords(JsonElement groupRoot)
    {
        if (groupRoot.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }
        foreach (var property in groupRoot.EnumerateObject())
        {
            if (string.Equals(property.Name, "info", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (!TryParseUnixSecondsKey(property.Name, out _) || property.Value.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            if (!TryGetProperty(property.Value, "p", out var poolElement) || string.IsNullOrWhiteSpace(GetStrictStringValue(poolElement)))
            {
                continue;
            }
            if (TryGetProperty(property.Value, "c", out var charsElement) && charsElement.ValueKind is JsonValueKind.Array && HasPotentialXiaoheiheEntry(charsElement))
            {
                return true;
            }
        }
        return false;
    }


    private static bool HasPotentialXiaoheiheEntry(JsonElement charsElement)
    {
        foreach (var item in charsElement.EnumerateArray())
        {
            if (item.ValueKind is not JsonValueKind.Array || item.GetArrayLength() < 2)
            {
                continue;
            }
            var values = item.EnumerateArray().ToArray();
            if (!string.IsNullOrWhiteSpace(GetStrictStringValue(values[0])) && TryParseRarity(values[1], out _))
            {
                return true;
            }
        }
        return false;
    }


    private static bool TryParseUnixSecondsKey(string value, out long unixSeconds)
    {
        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out unixSeconds)
            && unixSeconds is >= MinReasonableUnixSeconds and <= MaxReasonableUnixSeconds;
    }


    private static bool TryParseGachaTs(JsonElement element, out long unixMilliseconds, out ArknightsGachaTimestampPrecision precision)
    {
        unixMilliseconds = 0;
        precision = ArknightsGachaTimestampPrecision.SecondsFallback;
        if (!TryParseNonNegativeLong(element, out long value))
        {
            return false;
        }
        if (value is >= MinReasonableUnixSeconds and <= MaxReasonableUnixSeconds)
        {
            unixMilliseconds = value * 1000;
            return true;
        }
        long minUnixMilliseconds = MinReasonableUnixSeconds * 1000;
        long maxUnixMilliseconds = MaxReasonableUnixSeconds * 1000;
        if (value >= minUnixMilliseconds && value <= maxUnixMilliseconds)
        {
            unixMilliseconds = value;
            precision = ArknightsGachaTimestampPrecision.MillisecondsOfficial;
            return true;
        }
        return false;
    }


    private static bool TryParseRarity(JsonElement element, out int rarity)
    {
        rarity = 0;
        if (element.ValueKind is JsonValueKind.Number && element.TryGetInt32(out int number) && IsJsonIntegerNumber(element))
        {
            rarity = number;
            return rarity is >= 0 and <= 5;
        }
        if (element.ValueKind is JsonValueKind.String && int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
        {
            rarity = number;
            return rarity is >= 0 and <= 5;
        }
        return false;
    }


    private static bool TryParseStrictBool(JsonElement element, out bool? value)
    {
        value = null;
        switch (element.ValueKind)
        {
            case JsonValueKind.True:
                value = true;
                return true;
            case JsonValueKind.False:
                value = false;
                return true;
            case JsonValueKind.Number when element.TryGetInt32(out int number) && IsJsonIntegerNumber(element) && number is 0 or 1:
                value = number == 1;
                return true;
            case JsonValueKind.String:
                string? text = element.GetString()?.Trim();
                if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase))
                {
                    value = true;
                    return true;
                }
                if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase))
                {
                    value = false;
                    return true;
                }
                if (text is "0" or "1")
                {
                    value = text == "1";
                    return true;
                }
                return false;
            default:
                return false;
        }
    }


    private static bool TryGetPositiveUid(JsonElement element, out long uid)
    {
        uid = 0;
        return TryGetProperty(element, "uid", out var uidElement) && TryParsePositiveUid(uidElement, out uid);
    }


    private static bool TryParsePositiveUid(JsonElement element, out long uid)
    {
        return TryParseNonNegativeLong(element, out uid) && uid > 0;
    }


    private static bool TryParseNonNegativeLong(JsonElement element, out long value)
    {
        value = 0;
        if (element.ValueKind is JsonValueKind.Number && element.TryGetInt64(out long number) && IsJsonIntegerNumber(element))
        {
            value = number;
            return value >= 0;
        }
        if (element.ValueKind is JsonValueKind.String && long.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
        {
            value = number;
            return value >= 0;
        }
        return false;
    }


    private static bool IsJsonIntegerNumber(JsonElement element)
    {
        string raw = element.GetRawText();
        return raw.IndexOf('.') < 0 && raw.IndexOf('e') < 0 && raw.IndexOf('E') < 0;
    }


    private static string? GetString(JsonElement element, params string[] names)
    {
        if (TryGetProperty(element, names, out var value))
        {
            return GetStringValue(value);
        }
        return null;
    }


    private static string? GetStringValue(JsonElement value)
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


    private static string? GetStrictString(JsonElement element, params string[] names)
    {
        return TryGetProperty(element, names, out var value) ? GetStrictStringValue(value) : null;
    }


    private static string? GetStrictStringValue(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.String ? value.GetString() : null;
    }


    private static bool IsNonEmptyStringLike(JsonElement value)
    {
        return !string.IsNullOrWhiteSpace(GetStringValue(value));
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


    private readonly record struct ImportIdentity(GameBiz GameBiz, long Uid, long UnixSeconds, long Position, string CharName, int Rarity);
}
