# Arknights series support research handoff

## Scope decision for MVP

Based on the current Starward architecture, the safest first iteration is:

- In scope: one PC title family represented by the mainland Windows release of Arknights (`arknights_cn` as a proposed business identifier).
- Optional later follow-up: Bilibili-published mainland variant only if it has distinct install/launch identity and can be verified locally.
- Out of scope for MVP: overseas/mobile/emulator variants, account integration, patching/downloading/repair, and any launcher-protocol emulation.

This is a product-safety decision driven by current code constraints, not a final market statement.

## Why code changes should not start from the parent task

The parent task is a coordinating decomposition task. Current repository reality shows strong HoYoPlay coupling in multiple places:

- `src/Starward.Core/HoYoPlay/GameId.cs` maps every supported `GameBiz` to a HoYoPlay `GameId`.
- `src/Starward.Core/HoYoPlay/LauncherId.cs` assumes launcher families based on HoYoPlay or Bilibili HoYoPlay launchers.
- `src/Starward/Frameworks/PageBase.cs` converts `GameBiz` back into `GameId` with `GameId.FromGameBiz(biz)!`.
- `src/Starward/Features/GameSelector/GameBizIcon.cs` also constructs `GameId` from `GameBiz` unconditionally.
- `src/Starward/Features/GameSelector/GameSelector.xaml.cs` auto-searches installs from HoYoPlay/HYP registry paths.
- `src/Starward/Features/GameLauncher/GameLauncherService.cs` mixes generic install-path logic with HoYoPlay-specific version/package/branch operations.

Without subtask-level design, adding Arknights directly from the parent task would either:

1. fake a HoYoPlay `GameId`, which violates the PRD; or
2. introduce null/branch hazards across navigation, selector, and launcher flows.

## Confirmed implementation direction

The implementation should proceed in subtasks with this order:

1. Research local install/launch evidence and explicit unknowns.
2. Add a non-HoYoPlay-capable identity layer or nullable bridge points.
3. Gate launcher features so Arknights can support manual install path + direct launch without invoking HoYoPlay package/update APIs.
4. Expose UI only after the above exists, hiding unsupported actions.

## Current codebase constraints discovered

### Identity constraints

- `GameBiz` is a string-backed value object and can technically hold new values safely.
- `GameBiz.TryParse()` and `IsKnown()` only recognize hard-coded supported values.
- `ToGameName()`, `ToGameServerName()`, and `GetGameRegistryKey()` are still hard-coded.

### HoYoPlay coupling constraints

- `GameId.FromGameBiz()` returns `null` for unknown games.
- Several call sites still apply the null-forgiving operator after `FromGameBiz()`.
- Some services assume `LauncherId.FromGameBiz()` always resolves by server suffix, which would be wrong for Arknights.

### Launcher-flow constraints

- `GameLauncherService.GetGameInstallPath(GameBiz)` and `ChangeGameInstallPath(GameBiz, path)` are generic and reusable.
- `GetGameExeName(GameBiz)` is mostly local-switch-based and could support a non-HoYoPlay game.
- `StartGameAsync(GameId, installPath)` still requires `GameId`, so a neutral identity or alternate start request is needed.
- Version/update methods are HoYoPlay-backed and must remain unavailable for Arknights in MVP.

### UI constraints

- Selector icons can be created from `GameBiz` alone for known games.
- But current `GameBizIcon(GameBiz)` still forces `GameId.FromGameBiz(gameBiz)!`.
- Current selector auto-search only knows HoYoPlay registry layouts.

## Recommended subtask outputs

### Backend identity subtask

Produce a design that introduces one of:

- a neutral `GameIdentity`/`LauncherGameIdentity` model with optional HoYoPlay metadata; or
- a narrower bridge where UI/runtime code can carry `GameBiz` for non-HoYoPlay games and only require `GameId` inside HoYoPlay-specific flows.

Minimum acceptance for that subtask:

- no fake HoYoPlay ids for Arknights;
- existing HoYoverse values unchanged;
- `PageBase`/selector paths no longer require `FromGameBiz(...)!` for every game.

### Launcher flows subtask

Define and implement only:

- persisted manual install path;
- local exe existence check;
- direct process start;
- clear unsupported-state messaging for update/pre-download/repair.

### UI selector subtask

Define and implement only after identity work:

- selector entry creation without mandatory HoYoPlay `GameId`;
- localized display name/server label;
- hidden/disabled HoYoPlay-only actions.

## Unknowns still requiring research files

These must be persisted in research artifacts before code work starts:

- authoritative Windows executable name(s);
- registry keys or config files usable for reliable install detection;
- whether Bilibili and official CN PC clients share executable/layout;
- whether any launcher arguments are required or optional;
- process naming/runtime constraints relevant to playtime tracking.
