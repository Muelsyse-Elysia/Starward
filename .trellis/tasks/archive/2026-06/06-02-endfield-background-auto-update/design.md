# Design: Endfield background auto update

## Architecture / Boundaries

### Existing owner

- Capability source: `src/Starward.Core/Hypergryph/HypergryphGameRegistry.cs`.
- External launcher visual asset client: `src/Starward.Core/Hypergryph/HypergryphClient.cs`.
- Background conversion/cache owner: `src/Starward/Features/Background/BackgroundService.cs`.
- Runtime UI owner: `src/Starward/Features/Background/AppBackground.xaml.cs`.
- Contract tests: `src/Starward.ContractTests/Program.cs`.
- Durable project contract: `.trellis/spec/backend/hypergryph-launcher-content.md`.

### Intended change

Enable `HypergryphGameCapabilityKind.LauncherVisualAssets` only for verified active Endfield launcher identities:

- `GameBiz.endfield_cn`
- `GameBiz.endfield_bilibili`

Hide `GameBiz.endfield_global` from the game selector and Hypergryph auto-search candidates for now, while preserving constants and compatibility-only code paths. Do not add a new service, new setting, new UI path, or provider-specific fallback. The existing GameBiz background path already branches correctly when `CurrentHoYoPlayGameId` is null.

## Data Flow

1. User selects an Endfield game.
2. `AppBackground.CurrentHoYoPlayGameId` returns null because Endfield is not HoYoPlay-backed.
3. `AppBackground.UpdateBackgroundAsync(...)` calls `UpdateGameBizBackgroundAsync(...)`.
4. `BackgroundService.GetSuggestedGameBackgroundAsync(CurrentGameBiz, ...)` calls `GetGameBackgroundsAsync(GameBiz)`.
5. With `LauncherVisualAssets=true`, `BackgroundService` calls `HypergryphClient.GetLauncherVisualAssetsAsync(gameBiz)`.
6. `HypergryphClient` sends existing `batch_proxy` request:
   - kind: `get_main_bg_image`
   - CN/Bilibili host: `launcher.hypergryph.com`
   - CN identity: Endfield appcode, channel/sub_channel `1/1`
   - Bilibili identity: Endfield appcode, channel/sub_channel `2/2`
   - language from `GetLauncherContentLanguage(...)` (`zh-cn` for Hypergryph host)
7. `BackgroundService.CreateHypergryphMainBackground(...)` accepts only `http/https` URL plus 32-hex MD5 and creates ID `hypergryph-main-bg:{md5}`.
8. `GetBackgroundFileAsync(GameBackground)` downloads by full URL, caches by `UrlFileName.GetFromUrlPath(...)`, and validates MD5.
9. `AppBackground.UpdateGameBizBackgroundAsync(...)` displays the file and writes:
   - `AppConfig.bg_{biz}` = cache filename
   - `AppConfig.game_background_ids_{biz}` = `hypergryph-main-bg:{md5}`
10. When the official launcher background MD5 changes, the first background ID changes, so the existing suggestion logic selects and caches the new background.

## Contracts

- Endfield launcher visual assets are public presentation assets only.
- They do not enable HoYoPlay identity, package metadata, install/update, repair, predownload, red-dot, account, or gacha capabilities.
- `endfield_bilibili` is supported for launcher visual assets only because its independent Hypergryph launcher identity (`channel/sub_channel=2/2`) and public `get_main_bg_image` response were verified.
- `endfield_global` remains known for compatibility but is hidden from selection/auto-search and does not enable `LauncherVisualAssets` in the current scope.
- `video_url` remains ignored by existing conversion; current verification observed it empty for CN and Bilibili. If it later becomes populated, playback needs a separate media/cache contract.
- Network / parse / validation failures remain optional-enhancement failures and fall back through existing cached or bundled background paths.

## Compatibility

- HoYoPlay games continue through `GameId` overloads and HoYoPlay background APIs.
- `arknights_cn` continues using the same `LauncherVisualAssets` path.
- `arknights_global`, `endfield_cn`, and the compatibility-only `endfield_global` official-site visual assets continue to work behind `OfficialVisualAssets`; for Endfield CN, launcher main background is added before official-site videos because `BackgroundService` appends launcher backgrounds first. Bilibili gets only the launcher main background because no official-site media provider is enabled for it.
- Existing custom background selection still wins because `GetSuggestedGameBackgroundAsync(...)` checks custom background first.

## Testing Strategy

Update contract tests to verify:

- Capability matrix now expects `LauncherVisualAssets=true` for Endfield CN / Bilibili and `false` for Global.
- `GetLauncherVisualAssetsAsync(GameBiz.endfield_cn)` sends `get_main_bg_image` to `launcher.hypergryph.com` with Endfield CN appcode/channel/sub_channel `1/1` and `zh-cn`.
- `GetLauncherVisualAssetsAsync(GameBiz.endfield_bilibili)` sends `get_main_bg_image` to `launcher.hypergryph.com` with Endfield appcode/channel/sub_channel `2/2` and `zh-cn`.
- Parsed main background image has public URL and MD5.
- Background service returns launcher main background plus existing official-site media background for Endfield CN, only launcher main background for Endfield Bilibili, and only compatibility official-site media background for Endfield Global.
- Game selector auto-search candidates exclude hidden `endfield_global` while keeping constants and compatibility behavior available.

## Rollback

Revert the registry capability booleans, `endfield_bilibili` launcher identity, selector hiding gate, and associated tests/spec lines. No migration or persisted data conversion is needed; stale cached background files under cache `bg/` are harmless and can remain unused.
