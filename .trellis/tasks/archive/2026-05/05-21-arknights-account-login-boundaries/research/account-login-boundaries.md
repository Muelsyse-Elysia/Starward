# Hypergryph Arknights Account Login Boundary Research

Date: 2026-05-26

## Conclusion

No-Go for Arknights game login, account switching, and auth ticket support.

The existing Starward login, account switcher, battle record, daily note, and SelfQuery flows are HoYo-specific. They depend on HoYo cookies, `stoken`, `mid`, `device_fp`, HoYo role APIs, HoYo game registry keys, and HoYo auth-ticket endpoints. None of those contracts apply to `GameBiz.arknights_cn`.

The only currently verified Hypergryph Account Center credential flow is Arknights gacha sync. Its `x-account-token`, `x-role-token`, and optional `Cookie` are captured from the official Account Center WebView request and used transiently. They must not become a general login source, game auth source, account switcher source, battle-record source, or persisted credential store.

## Repository Evidence

### HoYo game auth ticket

- `src/Starward/Features/GameLauncher/GameAuthLoginService.cs`
  - Verifies `AppConfig.stoken` and `AppConfig.mid` with `https://passport-api.mihoyo.com/account/ma-cn-session/app/verify`.
  - Creates auth tickets through `https://passport-api.mihoyo.com/account/ma-cn-verifier/app/createAuthTicketByGameBiz`.
  - Requires HoYo `x-rpc-*` headers and `GameRecordService.UpdateDeviceFpAsync(...)`.
  - Only runs for CN HoYo `GameId` values.

### HoYo account switcher

- `src/Starward/Features/GameAccount/GameAccountService.cs`
  - Reads and writes Unity/HoYo registry values such as `MIHOYOSDK_ADL_PROD_CN_h3123967166`, `MIHOYOSDK_ADL_PROD_OVERSEA_h1158948810`, `App_LastUserID_h2841727341`, and `GENERAL_DATA_V2_LastLoginUserId_h47158221`.
  - Persists opaque account bytes in the `GameAccount` table and writes them back to the HoYo game registry.
  - Relies on `GameBiz.GetGameRegistryKey()`, which is not a verified Arknights account-switching contract.

### HoYo battle record, daily note, and SelfQuery

- `GameRecordService`, `HyperionClient`, and `HoyolabClient` persist HoYo cookies in `GameRecordUser.Cookie` and `GameRecordRole.Cookie`.
- `DailyNoteButton` and record pages operate on `GameRecordRole` from HoYo/Miyoushe/HoYoLAB APIs.
- `SelfQueryClient` is a HoYo self-query URL flow, not a Hypergryph Account Center flow.

### Current Arknights capability gate

- `src/Starward/Features/GameFeatureConfig.cs`
  - `arknights_cn` supports `GameLauncherPage`, `GameSettingPage`, and `GachaLogPage`.
  - It does not set `SupportGameAccountSwitcher`, `SupportDailyNote`, `GameRecordPage`, or `SelfQueryPage`.

### Current Arknights Account Center credential boundary

- `src/Starward/Features/Gacha/ArknightsGachaCredentialWindow.xaml.cs`
  - Opens `https://ak.hypergryph.com/user/headhunting`.
  - Captures credentials only from `/user/api/inquiry/gacha/cate` or `/user/api/inquiry/gacha/history`.
  - Requires positive `uid`, `x-account-token`, and `x-role-token`.
- `src/Starward.Core/Gacha/Arknights/ArknightsGachaCredentials.cs`
  - Models `Uid`, `AccountToken`, `RoleToken`, and optional `Cookie`.
- `.trellis/spec/backend/arknights-gacha-account-center.md`
  - Allows persisting UID and gacha records only; tokens/cookies remain transient.

## Boundary Decisions

- Do not enable `SupportGameAccountSwitcher` for `arknights_cn`.
- Do not create or request a Hypergryph game auth ticket until an official contract is documented.
- Do not reuse HoYo `stoken`, `mid`, `device_fp`, `DS`, cookie, game role, or auth-ticket flows for Arknights.
- Do not save Arknights `x-account-token`, `x-role-token`, Account Center Cookie, launcher token, device secret, or private signature material.
- Do not treat Account Center gacha WebView credentials as game login credentials.
- Do not use local launcher files, local game files, registry values, process memory, TLS interception, injected scripts, or anti-automation bypasses as login evidence.
- Keep Arknights Account Center role/UID discovery as a separate research candidate, scoped to non-sensitive profile/role identity only.

## Implementation Decision

No implementation task should be split from this boundary research. Future account-related work must be separate and must prove a public official contract before adding any user-visible capability.

Allowed future research candidates:

- Account Center role/UID discovery using an official public page or API, without token/Cookie persistence.
- Non-sensitive Account Center profile display, if an official contract exists and no credential storage is required.

Explicitly forbidden implementation paths:

- Automatic game login.
- Automatic account switching.
- HoYo auth-ticket equivalent for Arknights.
- Credential persistence for Account Center token/Cookie/device secret values.
- HoYo/Miyoushe/HoYoLAB role, battle-record, daily-note, or SelfQuery reuse for Arknights.
