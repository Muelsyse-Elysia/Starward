# Design: 终末地抽卡接口设计

## Scope

本设计只启用 `endfield_cn` 与 `endfield_bilibili` 的终末地在线寻访记录同步。`endfield_global` 保持本地导入/导出/统计兼容，不进入在线同步、WebView token 捕获或 U8 接口路径。

## Affected Layers

| Layer | Files |
| --- | --- |
| Core HTTP/API | `src/Starward.Core/Gacha/Arknights/ArknightsGachaClient.cs`, `Endfield*.cs`, `GachaLogJsonContext.cs` |
| Persistence | `src/Starward/Features/Database/DatabaseService.cs`, `ArknightsGachaRecord.cs` |
| Service | `src/Starward/Features/Gacha/ArknightsGachaService.cs` |
| UI | `src/Starward/Features/Gacha/GachaLogPage.xaml.cs`, `ArknightsGachaCredentialWindow.xaml.cs` |
| Contracts/tests | `src/Starward.ContractTests/Program.cs` |

## API Boundary

终末地在线同步不复用明日方舟 `/user/api/inquiry/gacha/*`。国服/B服使用 Hypergryph provider host:

```text
POST https://as.hypergryph.com/user/oauth2/v2/grant
GET  https://binding-api-account-prod.hypergryph.com/account/binding/v1/binding_list?token=...&appCode=endfield
POST https://binding-api-account-prod.hypergryph.com/account/binding/v1/u8_token_by_uid
POST https://u8.hypergryph.com/game/role/v1/confirm_server
POST https://u8.hypergryph.com/game/role/v1/query_role_list
GET  https://ef-webview.hypergryph.com/api/record/char?lang=zh-cn&token=...&server_id=1&pool_type=...&seq_id=...
GET  https://ef-webview.hypergryph.com/api/record/weapon/pool?lang=zh-cn&token=...&server_id=1
GET  https://ef-webview.hypergryph.com/api/record/weapon?lang=zh-cn&token=...&server_id=1&pool_id=...&seq_id=...
```

All auth values are transient. The service may persist only `Uid` and normalized records.

## Data Model

`ArknightsGachaRecord` remains the shared Hypergryph gacha source table. For Endfield it stores:

| Column | Endfield Meaning |
| --- | --- |
| `GameBiz` | `endfield_cn` or `endfield_bilibili` |
| `Uid` | Endfield bound account UID |
| `CategoryId` | character `pool_type`, or weapon category id |
| `CategoryName` | display category name |
| `PoolName` | pool display name |
| `GachaPoolId` | character `poolId` or weapon `poolId` |
| `ItemId` | `charId` or `weaponId` |
| `ItemType` | `干员` or `武器` |
| `CharName` | character or weapon display name |
| `Rarity` | Endfield displayed rarity value |
| `Position` | numeric `seqId`, or stable hash fallback for non-numeric `seqId` |
| `GachaTs` | Unix milliseconds, converting seconds if needed |
| `SeqId` | official Endfield page cursor / source identity |
| `Lang` | `zh-cn` |

The Endfield unique identity is `GameBiz + Uid + CategoryId + GachaPoolId + SeqId` when `SeqId` is present. Legacy Arknights records keep the old `GameBiz + Uid + Position + GachaTs + CharName` identity.

## UI Flow

`GachaLogPage` keeps the Hypergryph gacha page structure:

1. Page selection sets `ArknightsGachaService.ActiveGameBiz`.
2. Online sync menu is visible only when `SupportsOnlineSync(CurrentGameBiz)` is true.
3. Manual input for Endfield asks for UID, U8 token, and fixed `server_id=1`.
4. Web capture for Endfield opens the Hypergryph binding page, captures a login token or existing record URL token, converts it to `EndfieldGachaCredentials`, and closes.
5. The sync method dispatches by credential type to Arknights Account Center or Endfield U8/WebView APIs.

## Error and Security Rules

- HTTP failure, API error object, empty token, invalid UID, invalid page cursor, and invalid required record fields fail or skip visibly; no mock success.
- Logs may include `GameBiz`, `Uid`, pool id/type, page/cursor, and validation reason.
- Logs must not include U8 token, OAuth token, login token, Cookie, or full record URL query strings.
- WebView event handlers must unsubscribe on capture and close.

## Compatibility

- Existing Arknights imports/exports continue to read and write records with `SeqId` null.
- Derived export may include newly persisted Endfield display fields, but official Arknights export must not invent Endfield-only fields for Arknights data.
- `endfield_global` remains selectable only through existing local capability gates and does not call online sync.
