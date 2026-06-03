# Arknights Account Center Gacha Contracts

> Starward's Arknights gacha sync is an official Hypergryph Account Center flow, not a HoYo game-local `authkey` URL flow. Keep token handling, pagination, source-of-truth records, derived projections, and display metadata explicit.

Use this spec before changing Arknights gacha credential capture, sync, database storage, statistics, import/export, pool metadata, or any proposed game-local auto-read path.

## Scenario: Account Center Gacha Sync and Record Storage

### 1. Scope / Trigger

- Trigger: code touches `src/Starward.Core/Gacha/Arknights`, `src/Starward/Features/Gacha/ArknightsGachaService.cs`, `ArknightsGachaCredentialWindow`, gacha database tables, or Arknights gacha UI commands.
- Trigger: code proposes replacing or bypassing the Hypergryph Account Center WebView flow.
- Trigger: code changes Arknights or Endfield category, pagination, token, UID, import/export, pool metadata, derived gacha type, source identity, or statistics semantics.
- This is a cross-layer contract: WebView2 request capture -> transient credentials -> Core API client -> service sync/import/export -> SQLite -> UI stats/export.

### 2. Signatures

Current credential/API boundary:

```csharp
public class ArknightsGachaCredentials
{
    public GameBiz GameBiz { get; set; } = GameBiz.arknights_cn;
    public long Uid { get; set; }
    public string AccountToken { get; set; } = "";
    public string RoleToken { get; set; } = "";
    public string? Cookie { get; set; }
}

public Task<List<ArknightsGachaCategory>> GetGachaCategoriesAsync(
    ArknightsGachaCredentials credentials,
    CancellationToken cancellationToken = default);

public Task<ArknightsRoleInfo> GetRoleInfoAsync(
    ArknightsGachaCredentials credentials,
    CancellationToken cancellationToken = default);

public Task<ArknightsGachaHistoryResult> GetGachaHistoryAsync(
    ArknightsGachaCredentials credentials,
    string category,
    int size,
    long? position = null,
    long? gachaTs = null,
    CancellationToken cancellationToken = default);

public Task<long> GetGachaLogByAccountCenterAsync(
    ArknightsGachaCredentials credentials,
    bool all,
    IProgress<string>? progress = null,
    CancellationToken cancellationToken = default);
```

Current external endpoints:

```text
GET https://ak.hypergryph.com/user/api/role/info
GET https://ak.hypergryph.com/user/api/inquiry/gacha/cate?uid={uid}
GET https://ak.hypergryph.com/user/api/inquiry/gacha/history?uid={uid}&category={category}&size={1..50}&pos={position?}&gachaTs={gachaTs?}
```

Current WebView capture boundary:

```csharp
private static bool TryGetCredentials(
    CoreWebView2WebResourceRequestedEventArgs args,
    GameBiz gameBiz,
    out ArknightsGachaCredentials credentials);
```

Current source-of-truth record model:

```csharp
public class ArknightsGachaRecord
{
    [JsonIgnore]
    public GameBiz GameBiz { get; set; } = GameBiz.arknights_cn;
    public long Uid { get; set; }
    public string? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? PoolName { get; set; }
    public string CharName { get; set; } = "";
    public int Rarity { get; set; }          // Hypergryph 0-based rarity
    public bool? IsNew { get; set; }
    public long Position { get; set; }       // history `pos`; required in phase 1
    public long GachaTs { get; set; }        // Unix milliseconds
    public string? Lang { get; set; }
}
```

Current persistence boundary:

```text
AppConfig setting: arknights_gacha_uid                 // UID only, legacy/current key for GameBiz.arknights_cn
AppConfig setting: arknights_gacha_uid_{GameBiz}       // UID only, per non-CN Hypergryph game/server
KVT key: arknights_gacha_pool_updated_at     // last successful pool metadata refresh
KVT key: arknights_gacha_info_updated_at     // last successful operator metadata refresh

Table: ArknightsGachaRecord(
    GameBiz TEXT NOT NULL DEFAULT 'arknights_cn',
    Uid INTEGER NOT NULL,
    CategoryId TEXT,
    CategoryName TEXT,
    PoolName TEXT,
    CharName TEXT NOT NULL,
    Rarity INTEGER NOT NULL,
    IsNew INTEGER,
    Position INTEGER NOT NULL,
    GachaTs INTEGER NOT NULL,
    Lang TEXT,
    UNIQUE(GameBiz, Uid, Position, GachaTs, CharName)
)

Table: ArknightsGachaPool(
    GachaPoolId TEXT NOT NULL PRIMARY KEY,
    GachaPoolName TEXT NOT NULL,
    OpenTime INTEGER NOT NULL,
    EndTime INTEGER NOT NULL,
    GachaRuleType INTEGER,
    GuaranteeName TEXT
)

Table kept for display metadata only:
ArknightsGachaInfo(CharId, Name, Icon, Rarity, Priority)
```

Legacy test-stage tables are intentionally dropped by migration and must not be written by new code:

```text
DROP TABLE IF EXISTS ArknightsGachaItem;
DROP TABLE IF EXISTS ArknightsGachaCategory;
```

`ArknightsGachaItem` is a compile-time obsolete legacy type. Do not introduce new code that depends on it.

### 3. Contracts

- Only `GameBiz.arknights_cn` has verified Account Center online gacha sync. Other Hypergryph `GameBiz` values must not call `/user/api/inquiry/gacha/*` unless a current official endpoint contract is documented.
- `GameBiz.endfield_cn` and `GameBiz.endfield_bilibili` use the separate Endfield U8/WebView gacha contract below. `GameBiz.arknights_global`, `GameBiz.arknights_bilibili`, and `GameBiz.endfield_global` may expose the gacha page for local JSON import/export/statistics only. Their online sync commands stay hidden or return a controlled unsupported message.
- `GameBiz` is part of the source-record identity. Reads, writes, deletes, imports, exports, UID lists, duplicate merge, and timestamp repair must filter or key by `GameBiz` as well as `Uid`.
- `ArknightsGachaRecord.GameBiz` is persisted in SQLite but ignored in official JSON export. Official JSON identity still follows the external format; Starward chooses the target `GameBiz` from the active page/import context.
- `Uid` may be persisted as `arknights_gacha_uid`; `AccountToken`, `RoleToken`, `Cookie`, WebView cookies, and raw request headers are transient sync inputs only.
- The WebView flow captures credentials only from official `ak.hypergryph.com` gacha inquiry API requests.
- The manual credential dialog is a fallback path and must follow the same no-persistence/no-logging token rules.
- `x-account-token` and `x-role-token` are required headers for API calls; `Cookie` is optional but may be needed to mirror the official WebView session.
- Generic `GetGachaLogAsync(string gachaUrl, ...)` and HoYo game-local WebCache extraction stay unsupported for Arknights unless a verified official local source is documented.
- `ArknightsGachaRecord` is the sole persisted source of truth for Arknights gacha records. It stores only official history fields and request context.
- For Arknights Account Center records, do not persist these derived or non-official fields in `ArknightsGachaRecord`: `Id`, `GachaType`, `GachaPoolId`, `RankType`, `Time`, `ItemId`, `ItemType`, `SeqId`, `Count`. Endfield records may use `GachaPoolId`, `ItemId`, `ItemType`, and `SeqId` only under the Endfield contract below.
- `CategoryId` stores the raw official category `id` / history request `category` value. `CategoryName` stores the raw official category `name`. There is no separate category table.
- Read order for source records is `ORDER BY GachaTs ASC, Position ASC, CharName ASC`.
- Repeated sync/import uses merge/upsert by `GameBiz + Uid + Position + GachaTs + CharName`: fill old empty optional fields from new non-empty values; never overwrite old non-empty optional fields with empty values; keep old values on conflicts and report/log conflicts.
- `Rarity` is Hypergryph's zero-based value. Projected `RankType` is always `Rarity + 1` and is computed at query/export time.
- Projected `Time` is derived from `GachaTs` at query/export time. Keep numeric unit explicit: `GachaTs` is Unix milliseconds; pool metadata `OpenTime`/`EndTime` are Unix seconds.
- Unknown/unclassified records (`GachaType = 0`) remain readable and exportable but must not participate in standard/limited/kernel/special pity statistics.
- Pool separator rows are UI-only projections. They must not be stored, exported, counted, or used for pity/average calculations.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `Uid <= 0` | Reject before sync with a controlled validation error |
| Missing account token or role token | Do not start sync; show validation feedback |
| Account Center sync requested for any `GameBiz` except `arknights_cn` | Reject with a controlled unsupported message before making API calls |
| WebView request is not from `ak.hypergryph.com` gacha inquiry API | Ignore it |
| WebView request has UID but no required token headers | Ignore it and keep waiting |
| `/role/info` returns a different UID | Fail sync; do not write records |
| `/role/info` is unavailable but history API can validate later | Log warning without token values and continue |
| HTTP failure or API error object from Account Center | Throw/surface controlled failure; do not log token/header values |
| Empty category list | Report no recent records and return UID without DB item writes |
| `hasMore`/`has_more` is missing or null | Continue only while returned list count is at least requested page size |
| `pos=0` cursor is returned | Treat it as valid cursor data |
| Cursor does not advance or `gachaTs <= 0` | Log warning with UID/category/cursor only, then stop that category loop |
| History item missing `pos`, `gachaTs`, or `charName` | Skip and log/report without token values |
| Official JSON import item missing required `charName`, `rarity`, `gachaTs`, or `pos`/`position` | Skip and report reason; do not use `name`, `rank_type`, or `time` fallback |
| Import file has no UID but contains otherwise importable records and current selected UID is confirmed by user | Use the confirmed current UID |
| Import file has no UID but contains no importable records | Report no importable records; do not require UID confirmation |
| Existing record conflicts with new optional field values | Keep existing non-empty value; report/log conflict; do not overwrite |
| Token/cookie appears in logs, database, config, export, or screenshots | Security bug; remove before release |

### 5. Good/Base/Bad Cases

- Good: default Arknights `更新记录` opens the Account Center WebView, captures headers from official gacha requests, syncs using transient credentials, and persists only UID plus `ArknightsGachaRecord` rows.
- Good: non-CN Arknights and `endfield_global` gacha pages reuse `ArknightsGachaRecord` import/export/statistics with `GameBiz` isolation, while online sync stays disabled until official endpoint evidence exists.
- Good: `CategoryId = category.id` and `CategoryName = category.name` are copied onto each record during sync; no `ArknightsGachaCategory` write occurs.
- Good: repeated sync pages all categories using `pos` and `gachaTs`, treats `pos=0` as valid, and lets SQLite upsert deduplicate repeated rows.
- Good: query projects `RankType`, `Time`, display `GachaType`, exact-match `GachaPoolId`, stable display `Id`, and avatar `Icon` without persisting those values back to `ArknightsGachaRecord`.
- Good: unknown records are present in the item collection and export, while pity cards iterate only standard/limited/kernel/special query types.
- Base: HoYo games still use existing `authkey` URL/WebCache flows and their `GachaLogItem` storage tables.
- Bad: reading `localStorage` or game-local files, persisting role tokens, and treating those values as a stable automatic login source without a verified official contract.
- Bad: sharing a mutable active `GameBiz` across concurrent pages or dialogs through a singleton gacha service.
- Bad: querying or deleting Arknights records by `Uid` alone after any non-CN/Endfield gacha page is exposed.
- Bad: writing `ArknightsGachaItem`, `ArknightsGachaCategory`, or persisted Arknights `GachaType`/`RankType`/`Time` values after the account-center record migration.
- Bad: stopping "sync all" after the first page because older rows already exist; duplicate rows should be deduplicated by SQLite, not used as the page-stop signal.

### 6. Tests Required

- Credential capture tests or focused manual checks: official host/path filtering, UID parsing, required header detection, optional cookie capture, and unsubscribe/cleanup on window close.
- Token-safety review: `rg` for `AccountToken`, `RoleToken`, `x-account-token`, `x-role-token`, `Cookie`, and `arknights_gacha_uid`; assert only UID is persisted and no token/header value is logged/exported.
- API parsing tests where practical: `hasMore`, `has_more`, bool/string/number/null forms, non-numeric category ids, `pos`, and `gachaTs`.
- Pagination tests: all pages fetched for a category, `pos=0` accepted, non-advancing cursor stops without infinite loop, and duplicate existing rows do not stop sync early.
- Database review: migration creates `ArknightsGachaRecord` with `GameBiz`, preserves existing rows as `arknights_cn`, allows the same `Uid + Position + GachaTs + CharName` under different `GameBiz` values, creates `ArknightsGachaPool`, drops only `ArknightsGachaItem`/`ArknightsGachaCategory`, and preserves `ArknightsGachaInfo`.
- Query/statistics manual check: empty/partial/full datasets, standard/limited/kernel/special display sections, unknown records visible/exportable, limited pool separator rows, and pity/average unaffected by separators or unknown records.
- Capability gate check: `arknights_cn` can open Account Center sync; `endfield_cn` and `endfield_bilibili` can open Endfield sync; all other Hypergryph gacha pages keep online sync hidden/blocked and still allow JSON import/export/statistics.
- Import checks: strict official JSON, derived JSON where official fields are still present, Xiaoheihe `info+data`, bare timestamp root, and `info+root timestamp`; missing required fields skip with reason; missing UID requires user confirmation only when otherwise importable records exist.
- Export checks: official JSON has no derived fields; derived JSON adds `gacha_type`, `gacha_type_name`, `gacha_pool_id`, `rank_type`, and `time`; Excel mirrors the selected mode.
- Build validation: run `dotnet build src/Starward/Starward.csproj -p:Platform=x64`; live sync still needs manual real-account validation.

### 7. Wrong vs Correct

#### Wrong

```csharp
// Arknights does not have a HoYo-style game-local authkey URL contract.
string url = await GachaLogClient.GetGachaUrlFromWebCache(gameBiz, installPath);
await _gachaLogService.GetGachaLogAsync(url);
```

#### Correct

```csharp
ArknightsGachaCredentials? credentials = await CaptureArknightsCredentialsFromWebAsync();
if (credentials is null)
{
    credentials = await InputArknightsCredentialsAsync();
}

if (credentials is not null)
{
    await arknightsGachaService.GetGachaLogByAccountCenterAsync(credentials, all: true, progress, cancellationToken);
}
```

#### Wrong

```csharp
logger.LogInformation("Arknights sync headers: {AccountToken} {RoleToken} {Cookie}",
    credentials.AccountToken,
    credentials.RoleToken,
    credentials.Cookie);
```

#### Correct

```csharp
logger.LogInformation("Start Arknights gacha sync for uid {Uid}.", credentials.Uid);
```

#### Wrong

```csharp
var item = new ArknightsGachaItem
{
    Uid = uid,
    Id = generatedId,
    GachaType = category.Value,
    RankType = history.Rarity + 1,
    Time = DateTimeOffset.FromUnixTimeMilliseconds(history.GachaTs).LocalDateTime,
};
```

#### Correct

```csharp
var record = new ArknightsGachaRecord
{
    Uid = uid,
    CategoryId = category.Id,
    CategoryName = category.Name,
    PoolName = history.PoolName,
    CharName = history.CharName,
    Rarity = history.Rarity,
    IsNew = history.IsNew,
    Position = history.Position,
    GachaTs = history.GachaTs,
    Lang = "zh-cn",
};
```

## Scenario: Endfield U8/WebView Gacha Sync

### 1. Scope / Trigger

- Trigger: code changes `EndfieldGachaCredentials`, `EndfieldGachaType`, Endfield API DTOs, `ArknightsGachaClient` Endfield methods, `ArknightsGachaService.GetEndfieldGachaLogAsync(...)`, Endfield WebView capture, or `ArknightsGachaRecord` Endfield columns.
- Trigger: code changes online sync capability gates for `GameBiz.endfield_cn`, `GameBiz.endfield_bilibili`, or `GameBiz.endfield_global`.
- This scenario is a cross-layer contract: Hypergryph account WebView/login token or manual U8 token -> transient Endfield credentials -> U8/WebView record API -> normalized `ArknightsGachaRecord` rows -> shared Hypergryph gacha UI/statistics/export.

### 2. Signatures

Current Endfield credential/API boundary:

```csharp
public class EndfieldGachaCredentials
{
    public GameBiz GameBiz { get; set; } = GameBiz.endfield_cn;
    public long Uid { get; set; }
    public string U8Token { get; set; } = "";
    public string ServerId { get; set; } = "1";
}

public static bool SupportsEndfieldGachaSync(GameBiz gameBiz);
public static bool SupportsOnlineSync(GameBiz gameBiz);

public Task<EndfieldGachaCredentials> GetEndfieldGachaCredentialsFromLoginTokenAsync(
    GameBiz gameBiz,
    string loginToken,
    long? preferredUid = null,
    CancellationToken cancellationToken = default);

public Task<EndfieldGachaCredentials> GetEndfieldGachaCredentialsFromOAuthTokenAsync(
    GameBiz gameBiz,
    string oauthToken,
    long? preferredUid = null,
    CancellationToken cancellationToken = default);

public Task ConfirmEndfieldServerAsync(
    EndfieldGachaCredentials credentials,
    CancellationToken cancellationToken = default);

public Task<EndfieldRoleInfo> GetEndfieldRoleInfoAsync(
    EndfieldGachaCredentials credentials,
    CancellationToken cancellationToken = default);

public Task<EndfieldGachaResult<EndfieldCharacterGachaItem>> GetEndfieldCharacterGachaHistoryAsync(
    EndfieldGachaCredentials credentials,
    string poolType,
    string? seqId = null,
    string? lang = null,
    CancellationToken cancellationToken = default);

public Task<List<EndfieldWeaponPool>> GetEndfieldWeaponPoolsAsync(
    EndfieldGachaCredentials credentials,
    string? lang = null,
    CancellationToken cancellationToken = default);

public Task<EndfieldGachaResult<EndfieldWeaponGachaItem>> GetEndfieldWeaponGachaHistoryAsync(
    EndfieldGachaCredentials credentials,
    string poolId,
    string? seqId = null,
    string? lang = null,
    CancellationToken cancellationToken = default);

public Task<long> GetEndfieldGachaLogAsync(
    EndfieldGachaCredentials credentials,
    bool all,
    IProgress<string>? progress = null,
    CancellationToken cancellationToken = default);
```

Current external endpoints for `endfield_cn` / `endfield_bilibili`:

```text
POST https://as.hypergryph.com/user/oauth2/v2/grant
GET  https://binding-api-account-prod.hypergryph.com/account/binding/v1/binding_list?token={oauthToken}&appCode=endfield
POST https://binding-api-account-prod.hypergryph.com/account/binding/v1/u8_token_by_uid
POST https://u8.hypergryph.com/game/role/v1/confirm_server
POST https://u8.hypergryph.com/game/role/v1/query_role_list
GET  https://ef-webview.hypergryph.com/api/record/char?lang=zh-cn&token={u8Token}&server_id=1&pool_type={poolType}&seq_id={seqId?}
GET  https://ef-webview.hypergryph.com/api/record/weapon/pool?lang=zh-cn&token={u8Token}&server_id=1
GET  https://ef-webview.hypergryph.com/api/record/weapon?lang=zh-cn&token={u8Token}&server_id=1&pool_id={poolId}&seq_id={seqId?}
```

Endfield source columns in `ArknightsGachaRecord`:

```text
GachaPoolId TEXT NULL
ItemId      TEXT NULL
ItemType    TEXT NULL
SeqId       TEXT NULL

UNIQUE INDEX UX_ArknightsGachaRecord_GameBiz_Uid_Category_Pool_SeqId
ON ArknightsGachaRecord(GameBiz, Uid, COALESCE(CategoryId, ''), COALESCE(GachaPoolId, ''), SeqId)
WHERE SeqId IS NOT NULL AND SeqId <> ''
```

### 3. Contracts

- Only `GameBiz.endfield_cn` and `GameBiz.endfield_bilibili` have verified Endfield online gacha sync. `GameBiz.endfield_global` must not enter login-token capture, U8 token exchange, U8 role APIs, or `ef-webview` record APIs.
- Endfield online sync uses Hypergryph provider host `hypergryph` only. Do not add a Gryphline/global provider branch without a separate verified official gacha-record contract.
- `server_id` is fixed to `"1"` for current CN/Bilibili Endfield gacha sync. Manual input may show the value, but it must not allow an alternate online provider path.
- `U8Token`, OAuth token, login token, WebView cookies, and raw record URLs are transient sync inputs only. Persist only UID and normalized records.
- Endfield WebView credential capture may continue from the Hypergryph account-center `binding_list?token=...&appCode=endfield` request: capture the OAuth token in memory, call `GetEndfieldGachaCredentialsFromOAuthTokenAsync(...)`, then complete with short-lived U8 credentials. Do not wait exclusively for an `ef-webview` record URL after the personal center is opened.
- While an Endfield OAuth/U8 exchange is already in progress, ignore later Endfield WebView resource requests from the same temporary credential window so duplicate request events cannot complete the capture twice.
- Endfield HTTP failure exceptions must not include raw response bodies or full URLs because either may contain or echo token values into logs.
- `ArknightsGachaRecord` remains the shared source table. For Endfield, `SeqId` is the official source identity; `GachaPoolId`, `ItemId`, and `ItemType` are source/display fields, not derived Arknights fields.
- Endfield source identity is `GameBiz + Uid + CategoryId + GachaPoolId + SeqId`. The SQLite unique index must use `COALESCE` for nullable category/pool fields so `NULL` does not allow duplicate source rows.
- Endfield records with `SeqId` use the Endfield key path. Legacy Arknights records with `SeqId` null keep the old `GameBiz + Uid + Position + GachaTs + CharName` key path.
- Character records store `CategoryId = pool_type`, `CategoryName = EndfieldGachaType.ToLocalization()`, `GachaPoolId = poolId`, `ItemId = charId`, `ItemType = "干员"`, `CharName = charName`, `Rarity = rarity`, `GachaTs = Unix milliseconds`, `SeqId = seqId`, and `Lang = "zh-cn"`.
- Weapon records store `CategoryId = EndfieldGachaType.Weapon.ToString()`, `CategoryName = "武器寻访"`, `GachaPoolId = poolId`, `ItemId = weaponId`, `ItemType = "武器"`, `CharName = weaponName`, `Rarity = rarity`, `GachaTs = Unix milliseconds`, `SeqId = seqId`, and `Lang = "zh-cn"`.
- Incremental sync stops per character `pool_type` or weapon `poolId` when the API returns a `SeqId` less than or equal to the latest stored `SeqId` for that same source bucket. `all: true` disables this stop condition.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Endfield sync requested for any `GameBiz` except `endfield_cn` / `endfield_bilibili` | Throw `NotSupportedException` before token exchange, U8 HTTP, WebView URL capture, or record API calls |
| `Uid <= 0` after role validation and credential capture | Reject before writing records |
| Missing U8 token | Reject before HTTP |
| Account-center `binding_list` request lacks `appCode=endfield` or `token` | Ignore it and keep waiting; do not log the URL |
| Login token exchange returns empty OAuth token, binding UID, or U8 token | Throw a controlled error; do not write records |
| OAuth token exchange returns empty binding UID or U8 token | Throw a controlled error; do not write records |
| Role info returns a UID different from the selected/captured UID | Fail sync and do not write records |
| Role info validation fails without UID mismatch | Log warning with UID only and continue to history API validation |
| HTTP non-success from Endfield APIs | Throw with API name and status code only; do not log raw response body, full URL, U8 token, OAuth token, or login token |
| Endfield API error object (`code`/`status` non-success) | Throw/surface controlled failure; do not log token values |
| Character item missing `charName`, `rarity`, `gachaTs`, or `seqId` | Skip and log UID, pool type, seqId, and reason only |
| Weapon item missing `weaponName`, `rarity`, `gachaTs`, or `seqId` | Skip and log UID, pool id, seqId, and reason only |
| `gachaTs` is seconds | Convert to Unix milliseconds before storage |
| `seqId` is non-numeric | Store raw `SeqId`; use a stable numeric hash only for legacy `Position` projection |
| Page returns no items or `hasMore`/`has_more` false | Stop that page loop |
| Cursor does not advance | Log UID plus pool bucket and stop that page loop |
| Token/cookie/raw URL appears in logs, database, config, export, or screenshots | Security bug; remove before release |

### 5. Good/Base/Bad Cases

- Good: `endfield_cn` and `endfield_bilibili` show online sync controls, capture either a login token or the account-center `binding_list` OAuth token from `user.hypergryph.com`, exchange it for a transient U8 token, fetch character and weapon history, and persist only UID plus normalized records.
- Good: `endfield_global` can still use local import/export/statistics paths but rejects online sync before provider URL selection or HTTP.
- Good: repeated Endfield sync fetches newer pages until stored `SeqId` is reached, then deduplicates through the service key path and SQLite `SeqId` unique index.
- Good: Endfield character rows with missing `GachaPoolId` still deduplicate because the unique index normalizes nullable category/pool values with `COALESCE`.
- Base: Arknights CN Account Center sync continues to use `x-account-token` / `x-role-token` and old `Position + GachaTs + CharName` identity for rows with null `SeqId`.
- Bad: adding `GameBiz.endfield_global => "gryphline"` in the Endfield gacha provider switch without a documented Global gacha endpoint.
- Bad: logging `HttpRequestException` messages built from raw Endfield response bodies when the response may echo token-bearing URLs.
- Bad: using `Uid` alone, or `SeqId` alone, to query/update/delete records across Hypergryph gacha pages.

### 6. Tests Required

- Contract tests assert `SupportsEndfieldGachaSync(endfield_cn/endfield_bilibili) == true`, all other Hypergryph games false, and `SupportsOnlineSync` is true only for `arknights_cn`, `endfield_cn`, and `endfield_bilibili`.
- Direct service-call tests assert `GetEndfieldGachaLogAsync(GameBiz.endfield_global, ...)` throws `NotSupportedException` before HTTP.
- Source/contract tests assert the Endfield provider switch maps only `endfield_cn` and `endfield_bilibili` to `hypergryph`.
- WebView/source tests assert `GetInitialUrl` maps only CN/Bilibili Endfield to `https://user.hypergryph.com/bindCharacters?game=endfield` and does not include `endfield_global`.
- WebView/source tests assert `TryGetEndfieldOAuthToken` rejects unsupported `GameBiz`, matches only `binding-api-account-prod.hypergryph.com/account/binding/v1/binding_list`, requires `appCode=endfield`, extracts only a non-empty `token`, and does not log the token-bearing URL.
- WebView/source tests assert `CoreWebView2_WebResourceRequested` calls the OAuth-token exchange path and ignores later Endfield resource requests while `isEndfieldCredentialCapturing` is true.
- Persistence tests/assertions cover nullable columns, the `COALESCE(CategoryId, '')` / `COALESCE(GachaPoolId, '')` unique index, insert/update/merge/equality fields, and legacy null-`SeqId` key behavior.
- Token-safety review searches for `U8Token`, `oauthToken`, `loginToken`, `AccountToken`, `RoleToken`, `Cookie`, and `token=`; assert new Endfield paths do not persist tokens and do not log raw token values, raw response bodies, or full token-bearing URLs.
- Build validation: run `dotnet run --project src/Starward.ContractTests/Starward.ContractTests.csproj`, a quick `dotnet build src/Starward/Starward.csproj -p:Platform=x64 --no-restore`, and `git diff --check`. Live Endfield sync still requires manual real-account validation.

### 7. Wrong vs Correct

#### Wrong

```csharp
private static string GetEndfieldProvider(GameBiz gameBiz)
{
    return gameBiz.Value switch
    {
        GameBiz.endfield_cn => "hypergryph",
        GameBiz.endfield_global => "gryphline",
        _ => throw new NotSupportedException(),
    };
}
```

#### Correct

```csharp
private static string GetEndfieldProvider(GameBiz gameBiz)
{
    return gameBiz.Value switch
    {
        GameBiz.endfield_cn or GameBiz.endfield_bilibili => "hypergryph",
        _ => throw new NotSupportedException($"Endfield gacha sync is not verified for {gameBiz}."),
    };
}
```

#### Wrong

```csharp
string message = await response.Content.ReadAsStringAsync(cancellationToken);
throw new HttpRequestException(message, null, response.StatusCode);
```

#### Correct

```csharp
string reason = string.IsNullOrWhiteSpace(response.ReasonPhrase)
    ? response.StatusCode.ToString()
    : response.ReasonPhrase;
throw new HttpRequestException($"{apiName} failed with HTTP {(int)response.StatusCode} {reason}", null, response.StatusCode);
```

## Scenario: Arknights JSON Import Source Normalization

### 1. Scope / Trigger

- Trigger: code changes `GachaLogPage.ImportGachaLogAsync`, `ArknightsGachaService.Import.cs`, Arknights JSON import/export shape, UID import confirmation, category inference, or seconds/milliseconds merge behavior.
- This scenario covers user-chosen JSON import sources, not the Account Center WebView credential capture itself.
- HoYo games must continue using their existing import flows; the source chooser is Arknights-only.

### 2. Signatures

Service-facing import boundary:

```csharp
internal enum ArknightsGachaImportSource
{
    Official,
    Xiaoheihe,
}

public static ArknightsGachaImportSource DetectImportSourceHint(string file);
public bool ImportNeedsCurrentUid(string file, ArknightsGachaImportSource source);
public long ImportGachaLog(string file, long? currentUid, ArknightsGachaImportSource source);
```

Internal merge metadata must remain transient and non-persistent:

```csharp
internal enum ArknightsGachaTimestampPrecision
{
    SecondsFallback,
    MillisecondsOfficial,
}
```

Persistence stays unchanged:

```text
UNIQUE(GameBiz, Uid, Position, GachaTs, CharName)
```

Service-level cross-source identity is stricter than the SQLite key:

```text
GameBiz + Uid + UnixSecond(GachaTs / 1000) + Position + CharName + Rarity
```

### 3. Contracts

- After picking a JSON file, Arknights import must show a Chinese hard-coded source chooser with exactly `Starward / 官方格式` and `小黑盒格式`; cancellation is a no-op.
- `DetectImportSourceHint` is lightweight and root-only: `list` array recommends official, `data` object or root timestamp groups recommend Xiaoheihe, and failures/defaults recommend official. Final validation still follows the user-selected source.
- Source metadata such as `export_app` is auxiliary: missing or unknown tools are allowed when structure matches; known other-source metadata is rejected.
- Official import requires root object plus `list` array. Root arrays, Xiaoheihe `data`, and mixed `list + data` are invalid.
- Official import is strict: accept case-insensitive official field names and `pos`/`position`, but do not use `name`, `rank_type`, or `time` fallbacks.
- Xiaoheihe import accepts only timestamp groups in `data` or at root (optionally beside `info`); it rejects `list`, `records`, `gacha`, and `data + root timestamp` mixing.
- Xiaoheihe timestamp keys are Unix seconds only in the reasonable range; values are stored as `seconds * 1000` with seconds-fallback precision.
- `rarity` is zero-based and must be an integer number or integer string in `0..5`; JSON decimals/exponents and out-of-range values are invalid.
- `isNew` accepts only bool, `0/1`, `"0"/"1"`, or `"true"/"false"`; invalid values become `null` and produce a warning without skipping the record.
- Missing UID requires current-UID confirmation only when the selected-source parser can see otherwise importable records. Empty or fully invalid files report no importable records without prompting.
- File-internal duplicates are merged in memory by cross-source identity; prefer official millisecond timestamps, fill empty optional fields, and keep the first non-empty conflicting value.
- Missing category fields may be inferred from exact `PoolName + GachaTs seconds` matches in cached `ArknightsGachaPool`; inference fills only missing fields and never corrects explicit file values.
- Official sources may overwrite old category values only when the old value equals what current pool inference would produce; `PoolName` remains conservative and is not auto-overwritten by official sources.
- Account Center sync and official JSON millisecond imports both repair touched seconds-fallback rows. No full-table cleanup is allowed.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Source chooser canceled | Return silently; do not parse or import |
| User selects official for root array or Xiaoheihe structure | File-level error; no fallback |
| User selects Xiaoheihe for `list` structure or alias fields | File-level error; no fallback |
| JSON contains both official `list` and Xiaoheihe `data` | Reject the whole import |
| `export_app` clearly names the other known source | Reject the whole import |
| Official `info.uid` conflicts with record UID or multiple record UIDs exist | Reject the whole import |
| File lacks UID and has importable records | Ask whether to import to current selected UID; no selected UID warns and returns |
| File lacks UID but has no importable records | Report no importable records; do not ask for UID |
| Empty official `list`, empty Xiaoheihe `data`, or no legal group/record | Report no importable records and return `0`; do not switch UID |
| Single official record missing/invalid required field | Skip that record and summarize |
| Single Xiaoheihe group has invalid timestamp, missing `p`, or missing/non-array `c` | Skip that group and summarize |
| Incoming seconds-fallback record finds existing millisecond row with same cross-source identity | Rewrite incoming `GachaTs` to the existing millisecond value and merge |
| Incoming official millisecond record finds existing seconds-fallback row with same cross-source identity | Upgrade seconds row to the official millisecond time, or merge/delete when target row already exists |
| Incoming row collides on SQLite unique key but has different `Rarity` | Treat as ordinary conflict; keep existing values and report |

### 5. Good/Base/Bad Cases

- Good: a Xiaoheihe `info + data` file imports `p` as `PoolName`, each `c` array entry as one `ArknightsGachaRecord`, position as the entry index, and timestamp key seconds as `GachaTs = seconds * 1000`.
- Good: a Xiaoheihe seconds import followed by Account Center sync for the same identity upgrades or merges the touched seconds row instead of inserting a duplicate.
- Good: an official JSON export with explicit category fields is treated as official-format data even when `export_app` is missing or unknown.
- Base: category inference fails because the pool cache is unavailable or no unique `PoolName + time` match exists; records still import with missing category fields.
- Base: non-zh-cn/lang semantics remain stored as provided/defaulted only; international-server behavior is not inferred here.
- Bad: accepting root arrays, `rank_type`, `time`, or `name` as official import fallback after strict import normalization.
- Bad: adding `ImportSource`, `TimestampPrecision`, or category-source columns to `ArknightsGachaRecord` for this flow.
- Bad: running full-database duplicate cleanup when only touched identities should be repaired.

### 6. Tests Required

- UI/manual: file picker cancel, source chooser cancel, wrong-source strict error, missing UID confirm, missing UID no-current warning, and cancel-confirm no-op.
- Official import: root object + list success, root array rejection, empty list no-op, mixed `list + data` rejection, UID conflict rejection, unique list UID fills missing record UIDs, strict field fallback rejection.
- Xiaoheihe import: `info+data`, bare timestamp root, `info+root timestamp`, empty data no-op, `data + root timestamp` rejection, invalid timestamp/p/c group skips, abnormal `c.length > 10` warning.
- Primitive parsing: rarity number/string `0..5`, reject decimals/exponents/out-of-range; strict `isNew` valid/invalid behavior.
- Merge: file-internal duplicates, seconds-first then official-millisecond import/sync, target-millisecond already exists merge/delete path, rarity-different unique-key conflict preservation.
- Category: exact unique pool match fills missing fields only, explicit id/name mismatch warns but imports, official category override only when old category is inferable.
- Security: token/cookie search still shows no import path logging or persistence of Account Center secrets.
- Build: `dotnet build src/Starward/Starward.csproj -p:Platform=x64`, `git diff --check`, and relevant PowerShell parse checks.

### 7. Wrong vs Correct

#### Wrong

```csharp
// Do not auto-detect and silently fall back to another source.
try
{
    ImportOfficial(root);
}
catch
{
    ImportXiaoheihe(root);
}
```

#### Correct

```csharp
ArknightsGachaImportSource? source = await SelectArknightsImportSourceAsync(file);
if (source is null)
{
    return;
}
long uid = arknightsGachaService.ImportGachaLog(file, currentUid, source.Value);
```

#### Wrong

```csharp
// Official import must not keep legacy broad fallback semantics.
string? name = GetString(item, "charName", "name");
int rarity = GetInt(item, "rarity") ?? GetInt(item, "rank_type") - 1;
long gachaTs = GetLong(item, "gachaTs") ?? ParseTime(GetString(item, "time"));
```

#### Correct

```csharp
string? charName = GetStrictString(item, "charName", "CharName");
int rarity = ParseRequiredZeroBasedRarity(item);
long gachaTs = ParseRequiredUnixSecondsOrMilliseconds(item);
```

#### Wrong

```csharp
// PoolName is not part of identity and must not be overwritten just because the incoming source is official.
old.PoolName = incoming.PoolName;
```

#### Correct

```csharp
// Fill old empty values, but keep old non-empty PoolName on conflict and report it.
old.PoolName = string.IsNullOrWhiteSpace(old.PoolName) ? incoming.PoolName : old.PoolName;
```

## Scenario: Pool Metadata Cache and Derived Projection

### 1. Scope / Trigger

- Trigger: code changes `ArknightsGachaPool`, pool metadata refresh, `GachaPoolId` matching, dynamic `GachaType`, statistics grouping, or derived export fields.
- This metadata is a local cache and projection aid; it is not the source of truth for user gacha records.

### 2. Signatures

External source:

```text
GET https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/gamedata/excel/gacha_table.json
```

Minimal DTO/cache shape:

```csharp
public class ArknightsGachaPool
{
    public string GachaPoolId { get; set; } = "";
    public string GachaPoolName { get; set; } = "";
    public long OpenTime { get; set; }       // Unix seconds
    public long EndTime { get; set; }        // Unix seconds
    public int? GachaRuleType { get; set; }
    public string? GuaranteeName { get; set; }
}

public class ArknightsGachaTable
{
    public List<ArknightsGachaPool> GachaPoolClient { get; set; } = [];
}
```

Derived gacha type values:

```text
0 = unknown / unclassified headhunting
1 = standard headhunting
2 = limited headhunting
3 = kernel/classic headhunting
4 = special headhunting
```

### 3. Contracts

- Cache only minimal summary fields: `GachaPoolId`, `GachaPoolName`, `OpenTime`, `EndTime`, `GachaRuleType`, `GuaranteeName`.
- Do not cache `gachaPoolDetail`, `dynMeta`, colors, linkage/limit params, or other large unused fields in this flow.
- Refresh when cache is empty and needed.
- Refresh opportunistically when last successful refresh is at least about 7 days old.
- On refresh failure, use existing cache; if no cache exists, classification falls back to category/pool text and uncertain records stay unknown.
- `GachaPoolId` is derived only when all are true:
  1. `record.PoolName == pool.GachaPoolName` exactly.
  2. `recordTimeSeconds = record.GachaTs / 1000`.
  3. `pool.OpenTime <= recordTimeSeconds <= pool.EndTime`.
  4. Exactly one candidate matches.
- Do not do fuzzy or keyword pool-id matching.
- `GachaType` priority:
  1. Matched pool metadata (`GachaPoolId` / ID prefix / `GachaRuleType`).
  2. `CategoryName`.
  3. `PoolName` keywords.
  4. Unknown (`0`).
- When using matched pool metadata for display `GachaType`, current public `gacha_table.json` maps with official-rule overrides:
  - `NORM_6_0_4` / `地生五金` -> limited (`2`) even though public metadata is `NORM` + rule `0`; official announcement calls the first run limited.
  - `0`/`5`/`9` (`NORM`/`SINGLE`/`DOUBLE`) -> standard (`1`), except the `NORM_6_0_4` official exception above.
  - `8` (`SPECIAL_*` / current public `定向甄选`) -> standard (`1`); official announcements call `定向甄选` standard headhunting.
  - `1` (`LIMITED`) -> limited (`2`).
  - `4`/`6`/`7`/`10` (`CLASSIC`/`FESCLASSIC`/`CLASSIC_ATTAIN`/`CLASSIC_DOUBLE`) -> kernel/classic (`3`).
  - `2`/`3`/`11` (`LINKAGE`/`ATTAIN`/`RETURN`) -> special (`4`).
  - Unknown future values must fall back to category/pool text, not be guessed. If a future `SPECIAL_*` pool is not `定向甄选`, re-check official rules before assuming either standard or special.
- Display `GachaType` is not the same as 6-star probability-increase pity scope. Keep this runtime-only; do not persist a scope key in `ArknightsGachaRecord`.
  - Ordinary standard pools share one 6-star scope: `NORM_*` except `NORM_6_0_4`, `SINGLE_*`, `DOUBLE_*`, and `SPECIAL_*`/`定向甄选`.
  - Ordinary kernel pools share one 6-star scope: `CLASSIC_*`, `FESCLASSIC_*`, and `CLASSIC_DOUBLE_*`.
  - Concrete-pool 6-star scopes are required for `LIMITED_*`, `NORM_6_0_4`, `LINKAGE_*`, `ATTAIN_*`, `CLASSIC_ATTAIN_*`, `RETURN_*`, and unknown special pools. Prefer exact `GachaPoolId`; fall back to exact `PoolName`; only then use an unknown-pool fallback key.
  - `CLASSIC_ATTAIN_*` displays as kernel because it uses the middle/kernel pool range, but its 6-star scope is concrete-pool isolated.
- Text fallback must prefer official/common Chinese branch names where metadata is unavailable:
  - `联合行动`, `前路回响`, and `定向甄选` -> standard (`1`).
  - `归航` -> special (`4`).
  - `地生五金` -> limited (`2`) when exact pool metadata is unavailable.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Pool cache empty | Try to download `gacha_table.json` before derived projection |
| Pool cache exists and refresh timestamp < 7 days old | Use cache without downloading |
| Pool cache exists and timestamp missing/old | Try refresh; on failure keep old cache |
| `gacha_table.json` contains no valid pools | Throw inside refresh; do not delete old cache |
| Pool match has 0 or >1 candidates | Return `GachaPoolId = null` |
| Matched metadata prefix/rule type unknown | Fall back to category/pool text classifier |
| `NORM_6_0_4` or exact first-run `地生五金` metadata is matched | Display/export/import-derived category is limited; 6-star pity scope is concrete pool |
| `SPECIAL_*` / rule `8` / `定向甄选` metadata is matched | Display/export/import-derived category is standard; 6-star pity scope is the shared standard scope |
| `LINKAGE_*`, `ATTAIN_*`, `CLASSIC_ATTAIN_*`, or `RETURN_*` metadata is matched | Display follows current four-category mapping, but 6-star pity scope is concrete pool |
| Category/pool text contains `联合行动` or `前路回响` with no metadata match | Classify as standard fallback |
| Category/pool text contains `归航` with no metadata match | Classify as special fallback |
| Category/pool text ambiguous | Keep `GachaType = 0` |

### 5. Good/Base/Bad Cases

- Good: `PoolName == GachaPoolName` and one time-range candidate matches -> derived export includes exact `gacha_pool_id`.
- Good: cache download fails with old rows present -> records still display using old cache.
- Good: cache unavailable and category says `中坚寻访` -> record classified as kernel without a `gacha_pool_id`.
- Good: `SPECIAL_54_0_5` / `定向甄选` displays and exports as standard, while `LINKAGE_*` and `RETURN_*` display as special with concrete-pool 6-star pity scopes.
- Good: `CLASSIC_ATTAIN_*` displays as kernel but does not share the ordinary kernel 6-star pity scope.
- Base: old records imported with only `PoolName` and no category may remain unknown if text has no clear keyword.
- Bad: deriving a pool id by contains/fuzzy matching when names are close but not identical.
- Bad: storing `GachaPoolId`, `GachaType`, or 6-star pity scope keys back into `ArknightsGachaRecord`.
- Bad: using display `SpecialHeadhunting` as a single shared pity scope for linkage, cross-year, return, and future special pools.

### 6. Tests Required

- Exact-match tests: one candidate, zero candidates, and duplicate candidates for the same name/time.
- Boundary tests: `OpenTime == recordTimeSeconds` and `EndTime == recordTimeSeconds` both match.
- Classifier tests: `NORM`, `DOUBLE`, `LIMITED`, `CLASSIC`, `FESCLASSIC`, `CLASSIC_DOUBLE`, `CLASSIC_ATTAIN`, `LINKAGE`, `SPECIAL`, `ATTAIN`, `RETURN`, and unknown prefixes.
- Official override tests: `NORM_6_0_4` -> limited; `SPECIAL_*` / rule `8` / `定向甄选` -> standard; fallback text `联合行动` and `前路回响` -> standard; fallback text `归航` -> special.
- 6-star pity-scope tests/manual checks: ordinary standard shares; ordinary kernel shares; `LIMITED_*`, `NORM_6_0_4`, `LINKAGE_*`, `ATTAIN_*`, `CLASSIC_ATTAIN_*`, and `RETURN_*` are concrete-pool isolated; `SPECIAL_*` / `定向甄选` uses shared standard scope.
- Arknights 5-star display check: do not show a generic top `Pity/已垫` list row for 5-star records; use the per-pool first-ten guarantee status instead.
- TTL tests: empty cache refreshes; fresh cache skips; stale cache attempts refresh; failed refresh preserves old cache.
- Export tests: official mode contains no derived pool/type fields; derived mode contains nullable `gacha_pool_id` and numeric `gacha_type`.

### 7. Wrong vs Correct

#### Wrong

```csharp
// Fuzzy match can assign the wrong official pool id.
var pool = pools.FirstOrDefault(x => record.PoolName?.Contains(x.GachaPoolName) is true);
record.GachaPoolId = pool?.GachaPoolId;
record.GachaType = Classify(pool);
```

#### Correct

```csharp
long recordTimeSeconds = record.GachaTs / 1000;
var candidates = pools.Where(x =>
    string.Equals(x.GachaPoolName, record.PoolName, StringComparison.Ordinal) &&
    x.OpenTime <= recordTimeSeconds &&
    recordTimeSeconds <= x.EndTime)
    .ToList();

string? gachaPoolId = candidates.Count == 1 ? candidates[0].GachaPoolId : null;
```

#### Wrong

```csharp
// Display category is not a safe pity scope for Arknights special/kernel variants.
foreach (var type in QueryGachaTypes)
{
    SetSixStarPity(items.Where(x => x.GachaType == type.Value));
}
```

#### Correct

```csharp
// Use a runtime scope: ordinary standard/kernel share, isolated variants use concrete pools.
foreach (var group in items.Where(IsKnownArknightsType).GroupBy(GetSixStarPityScopeKey))
{
    SetSixStarPity(group);
}
```

## Scenario: Operator Avatar Metadata

### 1. Scope / Trigger

- Trigger: code adds or changes Arknights operator avatars, item metadata refresh, `ArknightsGachaInfo`, or the `GachaLogItemEx.Icon` projection.
- This is display metadata only: it must not change Account Center credential capture, history pagination, stored official record fields, import/export official record shape, or pool metadata matching.

### 2. Signatures

Current public decoded metadata source:

```text
GET https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/gamedata/excel/character_table.json
GET https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/avatar/{CharId}.png
```

Current persistence boundary:

```text
Table: ArknightsGachaInfo(CharId, Name, Icon, Rarity, Priority)
Primary key: CharId
Index: IX_ArknightsGachaInfo_Name_Rarity_Priority(Name, Rarity, Priority)
Index: IX_ArknightsGachaInfo_CharId(CharId)
KVT key: arknights_gacha_info_updated_at // value is not semantically important; Time is the successful refresh timestamp
```

### 3. Contracts

- `ArknightsGachaInfo` is display metadata only. It must not become the source of truth for `ArknightsGachaRecord.CharName` or `Rarity`.
- Metadata refresh reads only `character_table.json` from `yuanyan3060/ArknightsGameResource`; do not fetch `skin_table.json` for this flow.
- The source `character_table.rarity` is zero-based. Store `ArknightsGachaInfo.Rarity = character.Rarity + 1` so it matches projected `RankType = ArknightsGachaRecord.Rarity + 1`.
- Build the avatar URL directly as `.../avatar/{CharId}.png`; do not resolve skin/default-avatar ids.
- Save all candidate rows, including `char_`, `token_`, and `trap_`, because duplicate names can exist and troubleshooting benefits from keeping candidates.
- Compute candidate priority as:
  - `0`: `char_` id, `profession` is not `TRAP`/`TOKEN`, and `isNotObtainable` is false.
  - `1`: `char_` id, `profession` is not `TRAP`/`TOKEN`, but the row is not obtainable.
  - `2`: `token_` id or `profession == TOKEN`.
  - `3`: `trap_` id or `profession == TRAP`.
  - `9`: unknown fallback.
- `GetGachaLogItemEx` must not join metadata in a way that duplicates gacha rows. For every item, project one icon by matching `CharName + projected RankType` and ordering metadata by `Priority, CharId`.
- The left out-record rows and the right-side Arknights item-stat grid both consume the same `GachaLogItemEx.Icon` projection; do not add a second XAML-only metadata lookup.
- In the right-side Arknights item-stat grid, render the operator avatar above the operator name, then render rarity/count text below the name.
- Refresh policy: if metadata is empty, refresh immediately; otherwise skip refresh until the last successful refresh timestamp is at least 7 days old.
- Successful refresh replaces `ArknightsGachaInfo` transactionally (`DELETE` then insert full current snapshot) and updates the KVT timestamp.
- Metadata fetch, missing mapping, and image 404/failure are non-fatal; existing text-only records must remain readable.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Metadata table is empty | Fetch metadata immediately |
| Metadata table is non-empty and last success is less than 7 days old | Skip download and return `zh-cn` |
| Metadata JSON fetch or parse fails | Let the caller's existing update-wiki error path log/fallback; do not delete old metadata |
| Character name is empty | Skip that candidate |
| Character rarity is invalid | Skip that candidate |
| Multiple metadata rows match `Name + Rarity` | Select only one row ordered by `Priority, CharId`; never duplicate gacha records |
| No `ArknightsGachaInfo` row matches an item | Return `Icon = ""` and keep row/card layout text intact |
| Avatar PNG URL fails in UI | Image slot remains blank; out-record rows and right-side item-stat cards still show operator name, rarity, and count/pity text |

### 5. Good/Base/Bad Cases

- Good: `阿米娅 + RankType 5 -> char_002_amiya -> avatar/char_002_amiya.png`, while lower-priority trap candidates remain harmless in metadata.
- Good: `Mon3tr + RankType 6` selects `char_4179_monstr` before `token_10002_kalts_mon3tr` due to priority.
- Good: New operators with missing `skin_table` entries still get avatars from direct `avatar/{CharId}.png`.
- Base: Records synced before metadata exists remain usable and display without icons.
- Bad: Joining `ArknightsGachaRecord` directly to all matching metadata rows by `CharName + Rarity`, duplicating records in statistics.
- Bad: Replacing Account Center sync or local game-file research with this display-only metadata path.

### 6. Tests Required

- Metadata parsing checks: sample operators `阿米娅`, `陈`, `维什戴尔`, and `可露希尔` resolve to their expected `char_...` icon URLs.
- Duplicate-name guard: `Mon3tr` resolves to the `char_...` row instead of the `token_...` row.
- TTL check: empty table refreshes; non-empty table refreshed within 7 days skips the 13MB download; success updates the KVT timestamp.
- Database review: migration keeps `ArknightsGachaInfo` and indexes while dropping only old test-stage record/category tables.
- UI/statistics manual check: 5-star/6-star out-record rows show avatars when metadata exists and preserve blank alignment when `Icon` is empty.
- Right-side item-stat pane manual check: mapped Arknights operator cards show the avatar above the operator name; clearing an `Icon` leaves a blank image area while name, rarity, and count remain readable.
- Build validation: run `dotnet build src/Starward/Starward.csproj -p:Platform=x64`.

### 7. Wrong vs Correct

#### Wrong

```csharp
var list = dapper.Query<GachaLogItemEx>("""
    SELECT item.*, info.Icon
    FROM ArknightsGachaRecord item
    LEFT JOIN ArknightsGachaInfo info
        ON item.CharName = info.Name AND item.Rarity + 1 = info.Rarity
    WHERE item.Uid = @uid;
    """, new { uid }).ToList();
```

#### Correct

```csharp
var records = dapper.Query<ArknightsGachaRecord>("""
    SELECT *
    FROM ArknightsGachaRecord
    WHERE Uid = @uid
    ORDER BY GachaTs, Position, CharName;
    """, new { uid }).ToList();

foreach (var record in records)
{
    string icon = dapper.QueryFirstOrDefault<string>("""
        SELECT info.Icon
        FROM ArknightsGachaInfo info
        WHERE info.Name = @name AND info.Rarity = @rankType
        ORDER BY info.Priority, info.CharId
        LIMIT 1;
        """, new { name = record.CharName, rankType = record.Rarity + 1 }) ?? "";
}
```

## Scenario: Proposed Game-Local Auto Read

Before implementing "read from running game" for Arknights, create a research artifact that proves a stable official source equivalent to HoYo `webCaches` exists.

Required constraints:

- Do not use process memory scraping, HTTPS interception, certificate installation, game file modification, private SDK calls, or anti-cheat-adjacent techniques.
- Do not persist or print candidate tokens/cookies while researching.
- If a local source is found, validate it by calling `/role/info` or categories/history with transient credentials.
- On any missing/invalid/local-source failure, fall back to the existing Account Center WebView flow.

## Scenario: Windows Settings and Registry Boundary

> Status as of 2026-05-26: Read-only evidence exists for `HKCU\Software\Hypergryph\Arknights`, but Starward must not write Arknights in-game settings until a dedicated Hypergryph settings provider has backup, rollback, and capability gating.

### 1. Scope / Trigger

- Trigger: adding Arknights resolution, fullscreen, voice, graphics, launcher language, or other Windows registry/config writes.
- Trigger: changing `GameSettingPage`, `GameSettingService`, `GameBiz.GetGameRegistryKey()`, or `GameFeatureConfig.arknights_cn` in a way that affects Arknights game settings.
- This scenario does not block Starward-owned launch settings such as launch arguments or popup window mode.

### 2. Repository and Local Evidence

Current Starward code keeps Arknights out of HoYo in-game setting writers:

```text
GameFeatureConfig.arknights_cn includes GameSettingPage.
GameSettingPage enables resolution only for bh3/hk4e/hkrpg/nap.
GameSettingPage enables voice language only for hk4e/hkrpg.
GameSettingPage enables graphics/HDR only for hkrpg/hk4e.
GameSettingService writes HoYo Unity registry values through GameBiz.GetGameRegistryKey().
GameBiz.GetGameRegistryKey() falls back to HKEY_CURRENT_USER for unhandled game values.
```

Read-only local Windows sample observed on 2026-05-26:

```text
HKCU\Software\Hypergryph\Arknights
```

Safe-to-name value families observed under that key:

```text
Screenmanager Resolution Width_h182942802       REG_DWORD
Screenmanager Resolution Height_h2627697771     REG_DWORD
Screenmanager Resolution Use Native_h1405027254 REG_DWORD
Screenmanager Fullscreen mode_h3630240806       REG_DWORD
UnityGraphicsQuality_h1669003810                REG_DWORD
KEY_GLOBAL_VOICE_LANG_h2490449076               REG_DWORD
```

The same key also contains binary account/cache/hot-update/local-state values. Related launcher and SDK keys exist under `HKCU\Software\Hypergryph\Launcher` and `HKCU\Software\Hypergryph\sdk_data`, but those values are not game-setting controls.

### 3. Contracts

- `GameSettingPage` may remain visible for `arknights_cn` only for Starward-owned base settings.
- Current allowed Arknights settings are `AppConfig.SetStartArgument(CurrentGameBiz, ...)` and `AppConfig.SetUsePopupWindow(CurrentGameBiz, ...)`.
- Do not add `GameBiz.arknights_cn` to `GameBiz.GetGameRegistryKey()` and then reuse HoYo `GameSettingService` writers.
- Do not write to the `GameBiz.GetGameRegistryKey()` fallback target `HKEY_CURRENT_USER`.
- Do not write Arknights resolution/fullscreen/voice/graphics values until a dedicated Hypergryph settings provider exists.
- A future Hypergryph settings provider must use an explicit key/value allowlist, back up every touched value before write, roll back on failure, and expose a capability gate separate from `GameSettingPage` visibility.
- Do not write SDK/account/cache/launcher identity values from the game settings page.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `arknights_cn` opens `GameSettingPage` | Show Starward-owned launch settings only. |
| Arknights resolution/fullscreen write requested without a dedicated provider | Keep controls hidden or reject the action; do not call `GameSettingService.SetGameResolutionSetting`. |
| `GameBiz.GetGameRegistryKey()` returns `HKEY_CURRENT_USER` | Treat as unsupported for writes. |
| Future provider writes an allowlisted Hypergryph setting | Back up the original value first and roll back on failure. |
| Value belongs to SDK/account/cache/hot-update/local-state family | Never write from general game-setting code. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` exposes launch arguments and popup window mode through `AppConfig` while resolution/language/graphics controls remain disabled.
- Good: future code introduces a small Hypergryph settings provider with allowlisted `Screenmanager` values, backup, rollback, and tests before enabling controls.
- Base: HoYo games keep existing `GameSettingService` registry behavior.
- Bad: using HoYo `SetGameResolutionSetting(GameBiz.arknights_cn, model)`.
- Bad: writing launcher `language`, SDK GUIDs, cached UID, username, hot-update, or account-like binary values from `GameSettingPage`.

### 6. Tests Required

Only after future code is added, assert:

- `arknights_cn` can include `GameSettingPage` without enabling HoYo in-game setting branches.
- Arknights does not call `GameSettingService.SetGameResolutionSetting`, `SetGameVoiceLanguageSetting`, `SetStarRailFPSIndex`, `SetGenshinEnableHDR`, or `SetGenshinHDRLuminance`.
- The Hypergryph settings provider rejects non-allowlisted value names.
- The Hypergryph settings provider backs up touched values before writing and restores them on failure.
- Existing HoYo game setting reads/writes remain unchanged.

### 7. Wrong vs Correct

#### Wrong

```csharp
// Fallback may be HKEY_CURRENT_USER, and this writer is HoYo-shaped.
GameSettingService.SetGameResolutionSetting(GameBiz.arknights_cn, model);
```

#### Correct

```csharp
// Until a dedicated Hypergryph settings provider exists, expose only Starward-owned settings.
AppConfig.SetStartArgument(GameBiz.arknights_cn, startArgument);
AppConfig.SetUsePopupWindow(GameBiz.arknights_cn, usePopupWindow);
```

## Scenario: Account Login and Account Switching Boundary

> Status as of 2026-05-26: No-Go. Do not implement Arknights game login, account switching, or auth-ticket support from existing HoYo paths.

### 1. Scope / Trigger

- Trigger: adding Arknights game login, automatic login, account switching, auth ticket creation, battle record, daily note, SelfQuery, or any credential persistence beyond the current gacha UID.
- Trigger: reusing HoYo `GameAuthLoginService`, `GameAccountService`, `GameRecordService`, `HyperionClient`, `HoyolabClient`, `SelfQueryClient`, or `GameRecordRole` for Arknights.
- This scenario does not change current Account Center gacha sync. It clarifies that gacha credentials are transient and task-scoped.

### 2. Repository Evidence

HoYo game auth ticket support is tied to HoYo account contracts:

```text
AppConfig.stoken
AppConfig.mid
passport-api.mihoyo.com/account/ma-cn-session/app/verify
passport-api.mihoyo.com/account/ma-cn-verifier/app/createAuthTicketByGameBiz
x-rpc-device_fp
```

Current guarded auth-login service shape:

```csharp
public Task<long?> GameAuthLoginService.GetHyperionAidAsync(GameId gameId, CancellationToken cancellationToken = default);
public Task<string?> GameAuthLoginService.CreateAuthTicketByGameBiz(GameId gameId);
public Task GameRecordService.UpdateDeviceFpAsync(GameBiz gameBiz, bool forceUpdate = false, CancellationToken cancellationToken = default);
public Task<GameRecordUser> GameRecordService.AddRecordUserAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default);
public List<GameRecordUser> GameRecordService.GetRecordUsers(GameBiz gameBiz);
public Task<List<GameRecordRole>> GameRecordService.AddGameRolesAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default);
public Task GameRecordService.RefreshAllGameRolesInfoAsync(GameBiz gameBiz);

private Task<long?> GameAuthLoginService.EnsureHyperionAidAsync(GameId gameId, CancellationToken cancellationToken = default);
private Task GameAuthLoginService.VerifyStokenAsync(GameId gameId, CancellationToken cancellationToken = default);
```

HoYo account switching is tied to HoYo Unity registry values:

```text
MIHOYOSDK_ADL_PROD_CN_h3123967166
MIHOYOSDK_ADL_PROD_OVERSEA_h1158948810
App_LastUserID_h2841727341
GENERAL_DATA_V2_LastLoginUserId_h47158221
```

Current Arknights Account Center gacha credential capture is narrower:

```text
https://ak.hypergryph.com/user/headhunting
/user/api/inquiry/gacha/cate
/user/api/inquiry/gacha/history
x-account-token
x-role-token
Cookie
```

### 3. Contracts

- `x-account-token`, `x-role-token`, and Account Center `Cookie` are transient gacha-sync request credentials only.
- Persist only the current verified Arknights UID and official gacha/history data described in this spec. Do not persist Account Center token, role token, Cookie, device secret, launcher token, private signature, or captured WebView headers.
- Do not treat Account Center gacha credentials as game login credentials, role-management credentials, auth-ticket credentials, battle-record credentials, daily-note credentials, or SelfQuery credentials.
- Do not reuse HoYo `stoken`, `mid`, `device_fp`, `DS`, `x-rpc-*`, `GameRecordRole.Cookie`, Miyoushe, HoYoLAB, or SelfQuery URL flows for Arknights.
- HoYo auth-login public service entry points must require a `GameId` and re-check `GameFeatureConfig.FromGameId(gameId).SupportGameAccountSwitcher` plus CN server scope before calling stoken verification, device-fingerprint refresh, or auth-ticket HTTP.
- HoYo device-fingerprint refresh must require a `GameBiz` and re-check `GameFeatureConfig.FromGameBiz(gameBiz).SupportedPages.Contains(nameof(GameRecordPage))` before refreshing or persisting `HyperionDeviceFp`.
- HoYo game-record user and role refresh entry points that accept a raw Cookie must require a `GameBiz` and re-check `GameFeatureConfig.FromGameBiz(gameBiz).SupportedPages.Contains(nameof(GameRecordPage))` before calling `GetGameRecordUserAsync(...)`, `GetAllGameRolesAsync(...)`, or reading persisted HoYo account cookies.
- HoYo stoken verification helpers without a `GameId`, and device-fingerprint / game-record user / role refresh helpers without a `GameBiz`, must stay private or removed. Do not expose a public `VerifyStokenAsync()`, parameterless public `GetHyperionAidAsync()`, parameterless public `UpdateDeviceFpAsync()`, public `AddRecordUserAsync(string cookie)`, public `AddGameRolesAsync(string cookie)`, public `GetRecordUsers()`, or public `RefreshAllGameRolesInfoAsync()` that a Hypergryph page or future command could call directly.
- Do not reuse HoYo account switching registry bytes, Unity registry keys, or `GameAccount` opaque account blobs for Arknights.
- Keep `GameFeatureConfig.arknights_cn` without `SupportGameAccountSwitcher`, `SupportDailyNote`, `GameRecordPage`, and `SelfQueryPage` until separate official Hypergryph contracts are proven.
- Account Center role/UID discovery is a separate research candidate only if it can use official non-sensitive role/profile data without credential persistence.
- Any future credential flow must include a separate security design, redaction review, persistence review, and explicit user-visible consent before implementation.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Existing HoYo auth-ticket code is available | Do not call it for Arknights. |
| `GameAuthLoginService` receives a forged Hypergryph `GameId` | Return `null` before stoken verification, device-fingerprint refresh, or HoYo auth HTTP. |
| Caller wants only Hyperion AID / stoken verification | Require a supported HoYo `GameId`; do not expose parameterless public verification. |
| Caller wants only HoYo device-fingerprint refresh | Require a supported HoYo game-record `GameBiz`; reject Hypergryph values before HoYo device-fingerprint HTTP or config writes. |
| Caller wants only HoYo game-record user/role refresh from a Cookie | Require a supported HoYo game-record `GameBiz`; reject Hypergryph values before HoYo account HTTP or persisted-cookie reads. |
| Existing HoYo account switcher can read/write registry bytes | Do not expose it for Arknights. |
| Account Center gacha WebView captures tokens | Use them only for the current gacha sync request; do not persist or generalize them. |
| Feature needs token/Cookie/device secret persistence | Treat as unsupported until a separate approved security design exists. |
| Feature needs launcher-private auth, process memory, TLS interception, or anti-automation bypass | Reject the feature path. |
| Future public Account Center role/UID contract is proven | Split a separate role/UID discovery task; keep login and switching out of scope. |

### 5. Good/Base/Bad Cases

- Good: Arknights gacha sync captures Account Center headers, syncs records, and persists only UID plus official gacha records.
- Good: `GameLauncherPage` does not show the HoYo account switcher or auth-ticket toggle for `arknights_cn`.
- Good: `GameAuthLoginButton` calls `GetHyperionAidAsync(CurrentGameId)` only after confirming `CurrentGameId` is a supported CN HoYo account-switcher target.
- Good: `GameAuthLoginService.CreateAuthTicketByGameBiz(fakeHypergryphGameId)` and `GetHyperionAidAsync(fakeHypergryphGameId)` return `null` before HoYo auth HTTP.
- Good: `GameRecordService.UpdateDeviceFpAsync(GameBiz.arknights_cn)` throws unsupported before HoYo device-fingerprint HTTP or `AppConfig.HyperionDeviceFp` writes.
- Good: `GameRecordService.AddRecordUserAsync(GameBiz.arknights_cn, cookie)`, `AddGameRolesAsync(GameBiz.arknights_cn, cookie)`, `GetRecordUsers(GameBiz.arknights_cn)`, and `RefreshAllGameRolesInfoAsync(GameBiz.arknights_cn)` throw unsupported before HoYo account HTTP or cookie-backed database reads.
- Good: future role/UID research records only non-sensitive role identity evidence and keeps credentials transient.
- Bad: storing Account Center `x-account-token`, `x-role-token`, or Cookie in config, SQLite, logs, exports, screenshots, or task artifacts.
- Bad: using HoYo `createAuthTicketByGameBiz` or `stoken/mid` logic for Arknights.
- Bad: writing HoYo Unity registry account blobs to switch Arknights accounts.
- Bad: enabling Arknights battle record, daily note, or SelfQuery by mapping it to HoYo `GameRecordRole`.

### 6. Tests Required

Only after future code is added, assert:

- Capability tests keep Arknights account switching, auth-ticket login, daily note, battle record, and SelfQuery disabled unless a separate verified Hypergryph contract exists.
- Security review checks that `x-account-token`, `x-role-token`, `Cookie`, device secret, and launcher token values are not persisted or logged.
- Routing tests prove Arknights does not call `GameAuthLoginService`, `GameAccountService.ChangeGameAccount`, HoYo `GameRecordClient`, or `SelfQueryClient`.
- Direct service-call tests prove forged Hypergryph `GameId` values cannot make `GameAuthLoginService` verify stoken, refresh HoYo device fingerprint, or create auth tickets.
- Direct service-call tests prove Hypergryph `GameBiz` values cannot make `GameRecordService.UpdateDeviceFpAsync(...)` refresh or persist HoYo device fingerprints.
- Direct service-call tests prove Hypergryph `GameBiz` values cannot make `GameRecordService.AddRecordUserAsync(...)`, `AddGameRolesAsync(...)`, `GetRecordUsers(...)`, or `RefreshAllGameRolesInfoAsync(...)` call HoYo account APIs or read persisted HoYo account cookies.
- Manual WebView validation proves Account Center gacha credentials are unsubscribed and discarded after sync capture.

### 7. Wrong vs Correct

#### Wrong

```csharp
long? aid = await gameAuthLoginService.GetHyperionAidAsync();
string? ticket = await gameAuthLoginService.CreateAuthTicketByGameBiz(fakeArknightsGameId);
await gameRecordService.UpdateDeviceFpAsync();
await gameRecordService.AddRecordUserAsync(cookie);
await gameRecordService.AddGameRolesAsync(cookie);
```

#### Correct

```csharp
if (!GameFeatureConfig.FromGameId(gameId).SupportGameAccountSwitcher || gameId.GameBiz.Server is not "cn")
{
    return null;
}

long? aid = await gameAuthLoginService.GetHyperionAidAsync(gameId, cancellationToken);
string? ticket = await gameAuthLoginService.CreateAuthTicketByGameBiz(gameId);
await gameRecordService.UpdateDeviceFpAsync(gameId.GameBiz, cancellationToken: cancellationToken);
await gameRecordService.AddRecordUserAsync(gameId.GameBiz, cookie, cancellationToken);
await gameRecordService.AddGameRolesAsync(gameId.GameBiz, cookie, cancellationToken);
```

#### Wrong

```csharp
AppConfig.ArknightsAccountToken = credentials.AccountToken;
AppConfig.ArknightsRoleToken = credentials.RoleToken;
```

#### Correct

```csharp
await arknightsGachaService.GetGachaLogByAccountCenterAsync(credentials, all: true, progress, cancellationToken);
credentials = null;
```

## Scenario: Daily Note Contract Boundary

> Status as of 2026-05-26: No-Go. Do not enable Arknights realtime daily-note support from existing HoYo paths or Account Center gacha credentials.

### 1. Scope / Trigger

- Trigger: adding Arknights realtime status, sanity/stamina display, daily note, background account refresh, or `SupportDailyNote=true`.
- Trigger: reusing HoYo `DailyNoteButton`, `GameRecordService`, `GameRecordRole`, `HyperionClient`, `HoyolabClient`, HoYo Cookie, `DS`, `x-rpc-device_fp`, Miyoushe, or HoYoLAB daily-note flows for Arknights.
- This scenario does not change current Account Center gacha sync.

### 2. Repository Evidence

Current daily note UI/service contracts are HoYo-specific:

```text
DailyNoteButton
GameRecordService
GameRecordRole
HyperionClient / HoyolabClient
BH3DailyNote / GenshinDailyNote / StarRailDailyNote / ZZZDailyNote
```

Current Arknights Account Center evidence is limited to role and inquiry endpoints:

```text
GET https://ak.hypergryph.com/user/api/role/info
GET https://ak.hypergryph.com/user/api/inquiry/diamond
GET https://ak.hypergryph.com/user/api/inquiry/gacha/cate
GET https://ak.hypergryph.com/user/api/inquiry/gacha/history
```

The current public Account Center bundle `https://web.hycdn.cn/arknights/user/index.842215.js` exposes `/api/inquiry`, `/api/role`, `/api/gift`, and privacy roots. It does not expose `理智`, `sanity`, `stamina`, `便笺`, `realtime`, or `daily` route/API strings.

### 3. Contracts

- Keep `GameFeatureConfig.arknights_cn.SupportDailyNote=false` until a separate official Hypergryph realtime status contract is proven.
- Do not treat Account Center `x-account-token`, `x-role-token`, `Cookie`, or `/user/api/role/info` as a daily-note refresh credential.
- Do not persist, log, export, or reuse Account Center credentials for background refresh.
- If a future official contract is found, implement it through a Hypergryph-specific provider/service and model; do not map it into HoYo daily-note DTOs or `GameRecordRole`.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `arknights_cn` selected and no verified daily-note contract exists | Keep daily-note hidden/disabled. |
| Account Center gacha credentials are captured | Use only for the current gacha sync request; do not start daily-note refresh. |
| `/user/api/role/info` returns UID/name/channelId | Use only as current-session validation/display evidence. |
| Guessed `/user/api/daily`, `/status`, or `/sanity` path returns SPA HTML | Treat as no contract. |
| Future API requires persisted token/Cookie/request headers | Require a separate security design and explicit consent before implementation. |

### 5. Good/Base/Bad Cases

- Good: `DailyNoteButton` returns early for Arknights because `SupportDailyNote` is false.
- Good: research records no-go status and keeps capability gates closed.
- Bad: enabling Arknights daily note by adding `SupportDailyNote=true` without a verified Hypergryph contract.
- Bad: converting Account Center role identity into `GameRecordRole` to make HoYo daily-note code run.
- Bad: guessing sanity/stamina endpoints from terms or SPA fallback routes.

### 6. Tests Required

Only after future code is added, assert:

- Capability tests keep `GameFeatureConfig.arknights_cn.SupportDailyNote=false` unless a separate verified Hypergryph contract exists.
- Routing tests prove Arknights does not call HoYo `GameRecordService`, `HyperionClient`, `HoyolabClient`, or `GameRecordRole` daily-note paths.
- Security review checks `x-account-token`, `x-role-token`, `Cookie`, WebView headers, launcher token, and device secrets are not logged, persisted, or used for background refresh.

### 7. Wrong vs Correct

#### Wrong

```csharp
GameFeatureConfig.arknights_cn.SupportDailyNote = true;
GenshinDailyNote note = await _gameRecordService.GetGenshinDailyNoteAsync(role, true);
```

#### Correct

```csharp
if (gameBiz == GameBiz.arknights_cn)
{
    throw new NotSupportedException("Arknights daily note is not supported without a verified Hypergryph contract.");
}
```

## Scenario: SelfQuery Contract Boundary

> Status as of 2026-05-26: No-Go. Do not enable Arknights SelfQuery support from existing HoYo self-help paths or Account Center gacha credentials.

### 1. Scope / Trigger

- Trigger: adding Arknights self-query/account-history pages, account ledger import, `SelfQueryPage` support, or background account-query refresh.
- Trigger: reusing HoYo `SelfQueryPage`, `SelfQueryService`, `SelfQueryClient`, Genshin/StarRail/ZZZ query types, HoYo self-help URL auth query, Mihoyo/Hoyoverse public-operation hosts, HoYo Cookie, Miyoushe, or HoYoLAB flows for Arknights.
- This scenario does not change current Account Center gacha sync.

### 2. Repository Evidence

Current SelfQuery UI/service contracts are HoYo-specific:

```text
SelfQueryPage
SelfQueryService
SelfQueryClient
GenshinQueryType / StarRailQueryType / ZZZQueryType
GenshinQueryItem / StarRailQueryItem / ZZZQueryItem
```

Current guarded SelfQuery service shape:

```csharp
public Task<SelfQueryUserInfo> SelfQueryService.InitializeAsync(string url, GameBiz gameBiz);
public void SelfQueryService.EnsureInitialized(GameBiz gameBiz);
public List<long> SelfQueryService.GetGenshinUids(GameBiz gameBiz);
public List<long> SelfQueryService.GetStarRailUids(GameBiz gameBiz);
public List<long> SelfQueryService.GetZZZUids(GameBiz gameBiz);
public (long Add, long Sub) SelfQueryService.GetGenshinQueryItemsNumSum(GameBiz gameBiz, long uid, GenshinQueryType type);
public (long Add, long Sub) SelfQueryService.GetStarRailQueryItemsNumSum(GameBiz gameBiz, long uid, StarRailQueryType type);
public (long Add, long Sub) SelfQueryService.GetZZZQueryItemsNumSum(GameBiz gameBiz, long uid, ZZZQueryType type);
public Task<(long Add, long Sub)> SelfQueryService.UpdateGenshinQueryItemsAsync(GameBiz gameBiz, GenshinQueryType type, IProgress<int> progress, bool all = false, CancellationToken cancellationToken = default);
public Task<(long Add, long Sub)> SelfQueryService.UpdateStarRailQueryItemsAsync(GameBiz gameBiz, StarRailQueryType type, IProgress<int> progress, bool all = false, CancellationToken cancellationToken = default);
public Task<(long Add, long Sub)> SelfQueryService.UpdateZZZQueryItemsAsync(GameBiz gameBiz, ZZZQueryType type, IProgress<int> progress, bool all = false, CancellationToken cancellationToken = default);
```

Current accepted HoYo self-help URL/API roots are:

```text
https://webstatic.mihoyo.com/csc-service-center-fe/index.html
https://webstatic.mihoyo.com/static/mihoyo-new-csc-service-hall-fe/index.html
https://cs.hoyoverse.com/csc-service-center-fe/index.html
https://cs.hoyoverse.com/static/hoyoverse-new-csc-service-hall-fe/index.html
https://public-operation-hk4e.mihoyo.com
https://api-takumi.mihoyo.com
https://public-operation-nap.mihoyo.com
https://public-operation-*-sg.hoyoverse.com
```

Current Arknights Account Center evidence is limited to role and inquiry endpoints:

```text
GET https://ak.hypergryph.com/user/api/role/info
GET https://ak.hypergryph.com/user/api/inquiry/diamond
GET https://ak.hypergryph.com/user/api/inquiry/gacha/cate
GET https://ak.hypergryph.com/user/api/inquiry/gacha/history
```

The current public Account Center bundle `https://web.hycdn.cn/arknights/user/index.842215.js` exposes `/api/inquiry`, `/api/role`, `/api/gift`, and privacy roots. It does not expose `/common/*_self_help_query`, `/common/*_self_help_inquiry`, Arknights query item types, or account ledger response models.

### 3. Contracts

- Keep `GameFeatureConfig.arknights_cn.SupportedPages` without `SelfQueryPage` until a separate official Hypergryph self-query contract is proven.
- Do not treat Account Center `x-account-token`, `x-role-token`, `Cookie`, `/user/api/role/info`, or gacha inquiry endpoints as SelfQuery credentials.
- Do not persist, log, export, or reuse Account Center credentials for account-history/background refresh.
- HoYo SelfQuery public service entry points must require a `GameBiz` and re-check `GameFeatureConfig.FromGameBiz(gameBiz).SupportedPages.Contains(nameof(SelfQueryPage))` before HoYo URL initialization, HoYo query HTTP, or HoYo query table reads.
- HoYo family-specific SelfQuery methods must also verify `gameBiz.ToGame()` matches the target family (`hk4e`, `hkrpg`, or `nap`) before reading or updating that family table.
- Do not expose public parameterless SelfQuery state/read/update helpers such as `EnsureInitialized()`, `GetGenshinUids()`, `GetStarRailUids()`, `GetZZZUids()`, `Get*QueryItemsNumSum(uid, type)`, or `Update*QueryItemsAsync(type, ...)` that a Hypergryph page or command could call directly.
- If a future official contract is found, implement it through a Hypergryph-specific provider/model/storage path; do not map it into HoYo query types or HoYo self-help tables.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `arknights_cn` selected and no verified SelfQuery contract exists | Keep `SelfQueryPage` hidden/disabled. |
| `SelfQueryService` receives a Hypergryph `GameBiz` | Throw unsupported before HoYo SelfQuery URL parsing, HTTP, or SQLite query-table reads. |
| Caller wants only cached HoYo SelfQuery UIDs/stats | Require the current supported HoYo `GameBiz`; reject Hypergryph values before creating a DB connection. |
| Caller wants to update HoYo SelfQuery items | Require the current supported HoYo `GameBiz`; reject Hypergryph values before `_selfQueryClient.EnsureInitialized()` or HoYo query HTTP. |
| Account Center gacha credentials are captured | Use only for the current gacha sync request; do not start SelfQuery refresh. |
| `/user/api/role/info` returns UID/name/channelId | Use only as current-session validation/display evidence. |
| Account Center bundle exposes only role/inquiry/gift/privacy roots | Treat as no SelfQuery contract. |
| Future API requires persisted token/Cookie/request headers | Require a separate security design and explicit consent before implementation. |

### 5. Good/Base/Bad Cases

- Good: `MainView` hides and rejects `SelfQueryPage` for Arknights because the page is not in `SupportedPages`.
- Good: `SelfQueryPage` re-checks `CurrentGameBiz` before navigation/load/input/update/delete paths and routes unsupported direct navigation back to the launcher page.
- Good: `SelfQueryService.InitializeAsync(GameBiz.arknights_cn)`, `GetGenshinUids(GameBiz.arknights_cn)`, `GetGenshinQueryItemsNumSum(GameBiz.arknights_cn, ...)`, and `UpdateGenshinQueryItemsAsync(GameBiz.arknights_cn, ...)` throw unsupported before HoYo client or DB work.
- Good: research records no-go status and keeps capability gates closed.
- Bad: adding `nameof(SelfQueryPage)` to `arknights_cn` without a verified Hypergryph contract.
- Bad: accepting an Arknights URL in `SelfQueryClient.InitializeAsync(...)` and replaying HoYo query code against it.
- Bad: using a parameterless public SelfQuery helper to bypass the `SupportedPages` gate from a future Hypergryph page.
- Bad: converting Account Center role identity or gacha credentials into HoYo self-help auth query state.

### 6. Tests Required

Only after future code is added, assert:

- Capability tests keep `GameFeatureConfig.arknights_cn.SupportedPages` without `SelfQueryPage` unless a separate verified Hypergryph contract exists.
- Routing tests prove Arknights does not call HoYo `SelfQueryClient`, `SelfQueryService`, or HoYo query table paths.
- Source tests prove `SelfQueryPage` has a local `SupportedPages` guard and passes `CurrentGameBiz` into service calls.
- Direct service-call tests prove Hypergryph `GameBiz` values cannot initialize HoYo SelfQuery, read cached HoYo UIDs/stats, or update HoYo query items.
- Security review checks `x-account-token`, `x-role-token`, `Cookie`, WebView headers, launcher token, and device secrets are not logged, persisted, or used for background query refresh.

### 7. Wrong vs Correct

#### Wrong

```csharp
SupportedPages = [nameof(GameLauncherPage), nameof(SelfQueryPage)];
SelfQueryUserInfo info = await _selfQueryService.InitializeAsync(arknightsUrl, GameBiz.arknights_cn);
List<long> uids = _selfQueryService.GetGenshinUids();
await _selfQueryService.UpdateGenshinQueryItemsAsync(type, progress, cancellationToken: token);
```

#### Correct

```csharp
if (!GameFeatureConfig.FromGameBiz(gameBiz).SupportedPages.Contains(nameof(SelfQueryPage)))
{
    throw new NotSupportedException("Arknights SelfQuery is not supported without a verified Hypergryph contract.");
}

SelfQueryUserInfo info = await _selfQueryService.InitializeAsync(hoyoUrl, gameBiz);
List<long> uids = _selfQueryService.GetGenshinUids(gameBiz);
await _selfQueryService.UpdateGenshinQueryItemsAsync(gameBiz, type, progress, cancellationToken: token);
```

## Scenario: Account Center Role / UID Discovery

> Status as of 2026-05-26: Limited-Go for transient role identity validation/display during an explicit Account Center capture or sync session. No standalone persisted role store until a no-credential refresh contract is proven.

### 1. Scope / Trigger

- Trigger: adding Arknights role display, UID discovery, Account Center profile display, or persistence for role identity fields.
- Trigger: changing `ArknightsRoleInfo`, `ArknightsGachaClient.GetRoleInfoAsync(...)`, `ArknightsGachaService.ValidateRoleInfoIfAvailableAsync(...)`, or any storage around `arknights_gacha_uid`.
- This scenario allows only non-sensitive identity fields and keeps Account Center credentials transient.

### 2. Signatures

Current role-info request:

```text
GET https://ak.hypergryph.com/user/api/role/info
Headers:
    x-account-token: {transient}
    x-role-token: {transient}
    Cookie: {optional transient}
```

Current model:

```csharp
public class ArknightsRoleInfo
{
    public long Uid { get; set; }
    public string? Name { get; set; }
    public int ChannelId { get; set; }
}
```

### 3. Contracts

- `Uid`, `Name`, and `ChannelId` are non-sensitive role identity fields by content.
- `Uid` is already persistable as `arknights_gacha_uid` and as the source-of-truth identity on `ArknightsGachaRecord`.
- `Name` and `ChannelId` may be displayed during the current capture/sync session. Do not persist them until a separate UX/storage task defines stale-data behavior and channel semantics.
- `/user/api/role/info` requires transient Account Center credentials. It is not a background refresh contract.
- Safe refresh point: only while the user has explicitly opened Account Center WebView or manually entered tokens for the current sync session.
- No safe background refresh point is proven. After app restart, refreshing `Name` or `ChannelId` would require re-authentication or credential persistence.
- Role identity is display/validation metadata only. Do not use it as authorization, game login, account switching, battle record, daily note, or SelfQuery input.
- Do not map Arknights role identity into HoYo `GameRecordRole`, HoYo cookie storage, or HoYo account-switcher state.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `/role/info` returns the same UID as captured credentials | Use as session validation/display evidence. |
| `/role/info` returns a different UID | Fail sync; do not write records. |
| `/role/info` fails but history API can validate later | Log warning without token/header values and continue current gacha sync. |
| User closes Account Center or sync completes | Discard Account Center credentials. |
| App restarts and no credentials are present | Do not refresh role display in background. |
| Feature wants persisted `Name`/`ChannelId` | Split a separate UX/storage task before implementation. |
| Feature wants persisted token/Cookie/request headers | Reject as a security violation. |

### 5. Good/Base/Bad Cases

- Good: after successful Account Center capture, UI may show `uid`, `name`, and `channelId` in the same session without saving credentials.
- Good: current gacha sync uses `/role/info` only to verify token/UID consistency and logs only UID on failure.
- Base: only `uid` is persisted; role name is unavailable after restart until the user captures credentials again.
- Bad: saving `x-account-token`, `x-role-token`, Cookie, or WebView headers to refresh role name later.
- Bad: treating `channelId` as a verified server/channel matrix for package management or account switching.
- Bad: storing Arknights role identity in `GameRecordRole` and enabling HoYo battle-record/daily-note/SelfQuery pages.

### 6. Tests Required

Only after future code is added, assert:

- Parser tests cover `uid`, nullable/empty `name`, and `channelId`.
- Validation tests fail on UID mismatch and do not write gacha records.
- Persistence tests assert only `uid` is stored unless a later approved task adds display metadata storage.
- Security review checks that `x-account-token`, `x-role-token`, Cookie, WebView headers, launcher token, and device secrets are not logged or persisted.

### 7. Wrong vs Correct

#### Wrong

```csharp
await database.InsertAsync(new GameRecordRole
{
    Uid = role.Uid,
    GameBiz = GameBiz.arknights_cn,
    Nickname = role.Name,
    Cookie = credentials.Cookie,
});
```

#### Correct

```csharp
ArknightsRoleInfo role = await client.GetRoleInfoAsync(credentials, cancellationToken);
if (role.Uid != credentials.Uid)
{
    throw new InvalidOperationException("Arknights role UID mismatch.");
}
```
