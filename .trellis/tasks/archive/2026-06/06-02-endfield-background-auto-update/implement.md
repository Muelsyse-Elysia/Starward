# Implement: Endfield background auto update

## Ordered Checklist

1. Registry capability
   - Edit `src/Starward.Core/Hypergryph/HypergryphGameRegistry.cs`.
   - Set `LauncherVisualAssets = true` for `endfield_cn`.
   - Add verified `endfield_bilibili` launcher identity using Endfield appcode and channel/sub_channel `2/2`.
   - Set `LauncherVisualAssets = true` for `endfield_bilibili` only; do not enable package/feed/repair/predownload.
   - Keep `endfield_global` known but `LauncherVisualAssets = false` while it is hidden.

2. Contract test capability matrix
   - Edit `src/Starward.ContractTests/Program.cs`.
   - Update `AssertCapabilityMatrix()` expected values:
     - `endfield_cn`: `launcherVisualAssets=true`.
     - `endfield_bilibili`: `launcherVisualAssets=true`.
     - `endfield_global`: `launcherVisualAssets=false`.

3. Contract test launcher visual asset requests
   - Add or extend a fake HTTP handler for `get_main_bg_image` requests.
   - Assert CN request:
     - host `launcher.hypergryph.com`
     - appcode `HypergryphClient.EndfieldCnAppCode`
     - channel/sub_channel `"1"` / `"1"`
     - language `"zh-cn"`
     - kind `get_main_bg_image`
   - Assert Bilibili request:
     - host `launcher.hypergryph.com`
     - appcode `HypergryphClient.EndfieldCnAppCode`
     - channel/sub_channel `"2"` / `"2"`
     - language `"zh-cn"`
     - kind `get_main_bg_image`
   - Return a valid `proxy_rsps[].get_main_bg_image_rsp.main_bg_image` with `https` URL and 32-hex MD5.
   - Assert parsed `HypergryphLauncherVisualAssets.MainBackgroundImage` values.

4. Contract test background integration
   - Update Endfield background service tests that currently expect only official-site media backgrounds.
   - Use a combined fake handler that responds to both:
     - launcher `POST /api/proxy/web/batch_proxy` for `get_main_bg_image`
     - official-site `GET /api/content/info_video`
   - Expect Endfield CN backgrounds to include both:
     - first launcher main background `hypergryph-main-bg:{md5}`
     - existing valid official media video background
   - Expect Endfield Bilibili backgrounds to include only launcher main background.
   - Expect Endfield Global compatibility background path to use only existing official-site media while hidden from selector/auto-search.

5. Spec update
   - Edit `.trellis/spec/backend/hypergryph-launcher-content.md` scenario 13.
   - Change status and provider list to include verified Endfield CN / Bilibili launcher main background.
   - Update requirements/error matrix lines so Global is hidden/currently not `LauncherVisualAssets`, while compatibility official-site paths remain separate.
   - Preserve separation between launcher visual assets and package/feed/official-site/account capabilities.

6. Selector hiding
   - Edit `src/Starward/Features/GameSelector/GameSelector.xaml.cs`.
   - Exclude `endfield_global` from selectable server rows, pinned icon restoration, and `HypergryphAutoSearchCandidates`.
   - Keep constants and parsing compatibility intact.

7. Review diff
   - Ensure UI changes are limited to hiding `endfield_global` selection/auto-search.
   - Ensure no HoYoPlay mappings added.
   - Ensure no private token/device/cookie fields added to requests.
   - Ensure no broad formatting or unrelated refactor.

## Validation Commands

Prefer targeted checks first:

```powershell
dotnet build "src/Starward.ContractTests/Starward.ContractTests.csproj" -p:Platform=x64 --no-restore
dotnet run --project "src/Starward.ContractTests/Starward.ContractTests.csproj" --no-build
```

If the contract-test build requires the main app output first, run a quick compile check for the app (not a full project build):

```powershell
dotnet build "src/Starward/Starward.csproj" -p:Platform=x64 --no-restore
```

Do not run `build.ps1` unless the user explicitly requests a full build or accepts its cleanup side effect.

## Risk / Rollback Points

- Main risk: fake handler or existing tests assume Endfield official-site visual assets call only one endpoint; update expectations intentionally because launcher main background is now a verified extra source for CN/Bilibili.
- Rollback: revert registry capability booleans, Bilibili launcher identity, selector hiding gate, and associated test/spec updates.
- No DB migration, config migration, or asset cleanup is required.

## Review Gates Before Start

- PRD/design/implement are written.
- Public API verification showed Endfield CN / Bilibili return `https` main background URL plus valid 32-char MD5.
- Owner approval is required before `task.py start` and code edits.
