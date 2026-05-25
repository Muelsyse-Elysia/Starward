# Hypergryph Account Center Role / UID Discovery Research

Date: 2026-05-26

## Conclusion

Limited-Go for transient role identity validation/display inside an explicit Account Center capture or sync session. No-Go for a standalone persisted Arknights role store until a no-credential refresh contract is proven.

The current official Account Center flow exposes non-sensitive role identity through `/user/api/role/info`, and Starward already models the response as `ArknightsRoleInfo` with `uid`, `name`, and `channelId`. However, that endpoint requires the same transient `x-account-token`, `x-role-token`, and optional `Cookie` used by Account Center gacha sync. Those credentials must not be persisted, logged, exported, or reused as a background refresh token.

## Repository Evidence

### Current role info endpoint and model

- `src/Starward.Core/Gacha/Arknights/ArknightsGachaClient.cs`
  - `GetRoleInfoAsync(...)` sends `GET /user/api/role/info`.
  - Requests use `ArknightsGachaCredentials` through the same `SendGetAsync(...)` path as gacha categories/history.
- `src/Starward.Core/Gacha/Arknights/ArknightsRoleInfo.cs`
  - Persistable/non-sensitive fields by content: `Uid`, `Name`, `ChannelId`.
  - It does not model account tokens, role tokens, cookies, device ids, or secret material.
- `src/Starward/Features/Gacha/ArknightsGachaService.cs`
  - `ValidateRoleInfoIfAvailableAsync(...)` calls `/role/info` during sync.
  - If the returned UID conflicts with the requested UID, sync fails.
  - Other role-info failures log only UID and continue with gacha-history validation.
- `src/Starward/Features/Gacha/GachaLogPage.xaml.cs`
  - Manual credential entry persists only `arknights_gacha_uid`.
  - `AccountToken` and `RoleToken` are assigned only to an in-memory `ArknightsGachaCredentials`.

## Persistable Fields

- `uid`: already persisted as `arknights_gacha_uid` and as source-of-truth gacha record identity.
- `name`: non-sensitive display metadata, but do not persist it until a small UX/storage task defines stale-data behavior.
- `channelId`: non-sensitive display metadata, but do not persist it until a small UX/storage task defines channel semantics.

## Forbidden Fields

- `x-account-token`
- `x-role-token`
- Account Center `Cookie`
- WebView request headers
- launcher token
- device id / device secret
- private signatures or anti-automation state

## Refresh and Lifetime Rule

- Current safe refresh point: during an explicit Account Center WebView capture or manual-token sync session, while credentials are in memory.
- No safe background refresh point is proven. Refreshing role display after app restart would require either re-opening Account Center or persisting credentials, and credential persistence is forbidden.
- If a future role display feature is added, stale role identity must be treated as display-only and not used as authorization, login, account switching, battle record, daily note, or SelfQuery input.

## Implementation Decision

Do not split a broad implementation task now.

Possible future implementation task, if wanted:

- Display returned `uid`, `name`, and `channelId` after a successful Account Center gacha capture/sync in the same UI session.
- Persist only `uid` unless a separate UX and storage task explicitly approves storing `name`/`channelId` as display metadata.

Not allowed:

- Background role refresh without user re-authentication.
- Saving Account Center credentials to support refresh.
- Treating `name`/`channelId` as proof of login or as a game-account switcher source.
- Reusing HoYo `GameRecordRole`, cookie storage, battle record, daily note, or SelfQuery flows.
