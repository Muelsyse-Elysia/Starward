# Research: arknights-pc-notes

- **Query**: Which Arknights-series PC title(s) should be MVP scope; what official PC launcher/distribution exists; what executable/process/install/registry/launch facts are publicly verifiable; what Starward can safely support for MVP; what unknowns block implementation.
- **Scope**: mixed
- **Date**: 2026-04-29

## Findings

### Scope decision

- **MVP candidate with strongest public evidence**: original mainland China Arknights Windows distribution from Hypergryph.
- **Not the same product**: `Arknights: Endfield` is a separate title/site/publisher surface (`endfield.gryphline.com` / GRYPHLINE) and should not be treated as the same launcher/install identity.
- **Emulator cases are separate**: the official Arknights homepage exposes emulator download links alongside mobile download links, which is evidence that emulator support is a separate distribution path from the native Windows launcher.

**Confidence**

- Original Arknights CN official Windows distribution exists: **High**
- Endfield should be excluded from this MVP: **Medium-High** for product/engineering fit, because it is a distinct title and no public launcher/install facts were verified.

### Files Found

| File Path | Description |
|---|---|
| `src/Starward.Core/GameBiz.cs` | Current supported game identities and registry-key mapping are hard-coded. |
| `src/Starward.Core/HoYoPlay/GameId.cs` | Only HoYoverse/Bilibili game IDs are mapped; unknown games return `null`. |
| `src/Starward.Core/HoYoPlay/LauncherId.cs` | Launcher IDs are HoYoPlay-specific and inferred from CN/global/bilibili suffixes. |
| `src/Starward/Frameworks/PageBase.cs` | Navigation from `GameBiz` still assumes `GameId.FromGameBiz(...)!`. |
| `src/Starward/Features/GameSelector/GameBizIcon.cs` | Selector icon construction also assumes every `GameBiz` has a HoYoPlay `GameId`. |
| `src/Starward/Features/GameSelector/GameSelector.xaml.cs` | Installed-game auto-search only checks HoYoPlay/HYP registry layouts. |
| `src/Starward/Features/GameLauncher/GameLauncherService.cs` | Manual install-path persistence, exe existence checks, and process start are reusable; update/version flows are HoYoPlay-backed. |
| `.trellis/tasks/04-29-04-29-add-arknights-series-game-support/research/implementation-handoff.md` | Existing task handoff already documents major internal coupling points. |

### Code Patterns

#### Internal facts that support a narrow MVP

- Starward already persists install paths by `GameBiz` in `AppConfig.Setting.cs:450-468` via:
  - `GetGameInstallPath(GameBiz biz)`
  - `SetGameInstallPath(GameBiz biz, string? value)`
  - `GetGameInstallPathRemovable(GameBiz biz)`
  - `SetGameInstallPathRemovable(GameBiz biz, bool value)`

- `GameLauncherService.GetGameInstallPath(GameBiz)` normalizes and validates a user-provided install path (`GameLauncherService.cs:59-80`).
- `GameLauncherService.ChangeGameInstallPath(GameBiz, string?)` stores a path without requiring HoYoPlay metadata (`GameLauncherService.cs:436-452`).
- Local executable existence checks are generic once an exe name is known: `IsGameExeExistsAsync(GameId, string?)` checks `Path.Join(installPath, await GetGameExeNameAsync(gameId))` (`GameLauncherService.cs:252-260`).
- Process start is local `ProcessStartInfo`-based (`GameLauncherService.cs:315-405`), but the current entry point still requires a `GameId`.

#### Internal facts that block full launcher integration

- `GameId.FromGameBiz(GameBiz)` only maps BH3 / Genshin / Star Rail / ZZZ values and returns `null` otherwise (`GameId.cs:20-40`).
- `LauncherId.FromGameBiz(GameBiz)` is HoYoPlay/Bilibili-oriented and also returns `null` for unsupported games (`LauncherId.cs:38-50`).
- `PageBase.OnNavigatedTo` still does `CurrentGameId = GameId.FromGameBiz(biz)!` for `GameBiz` navigation (`PageBase.cs:51-55`).
- `GameBizIcon(GameBiz)` still does `GameId = GameId.FromGameBiz(gameBiz)!` (`GameBizIcon.cs:52-56`).
- Installed-game auto-search assumes only HoYoPlay registry roots:
  - `HKEY_CURRENT_USER\Software\miHoYo\HYP\1_1\{gameBiz}` for CN
  - `HKEY_CURRENT_USER\Software\Cognosphere\HYP\1_0\{gameBiz}` for global
  (`GameSelector.xaml.cs:917-930`)
- `GameLauncherService.GetLatestGameVersionAsync(GameId)` is fully HoYoPlay-backed through `_hoYoPlayService` (`GameLauncherService.cs:173-197`).

### External References

#### 1) Original Arknights official CN site shows a Windows launcher path

- Official homepage: `https://ak.hypergryph.com/`
  - Title: `明日方舟 - Arknights`
  - The homepage payload contains a `downloadLinkMap` with:
    - `default`: `https://ak.hypergryph.com/download`
    - `iOS`: App Store URL
    - `Android`: `https://ak.hypergryph.com/downloads/android_lastest`
    - `MuMu`: NetEase MuMu emulator URL
    - `Leidian`: LDPlayer/雷电 dynamic-link URL
  - This is official evidence that Hypergryph distinguishes native/mobile/emulator download channels on the same site.
  - Source: Hypergryph official site HTML/script, fetched 2026-04-29.
  - Confidence: **High**

- Official download page: `https://ak.hypergryph.com/download`
  - The page contains a user-agent redirect script:

```js
if (isiOS) {
    location.href = "https://itunes.apple.com/cn/app/id1454663939?mt=8"
} else if (isWindows) {
    location.href = "https://launcher.hypergryph.com/launcher/get_latest_launcher?appcode=abYeZZ16BPluCFyT&ta=arknights&channel=1"
} else {
    location.href = "https://ak.hypergryph.com/downloads/android_lastest"
}
```

  - This is public, official evidence that Windows users are routed to a dedicated Hypergryph launcher installer endpoint.
  - Source: Hypergryph official download page script, fetched 2026-04-29.
  - Confidence: **High**

- Official launcher endpoint: `https://launcher.hypergryph.com/launcher/get_latest_launcher?appcode=abYeZZ16BPluCFyT&ta=arknights&channel=1`
  - HTTP `302` redirect observed on 2026-04-29.
  - `Location` header pointed to a signed installer URL whose filename contained:
    - `HypergryphLauncher_v1.3.0.1301_1_1_arknights.exe`
  - What this safely proves:
    - Hypergryph distributes a Windows launcher installer for Arknights.
    - The launcher installer filename currently follows a versioned `HypergryphLauncher_..._arknights.exe` pattern.
  - What this does **not** prove:
    - installed game executable name
    - post-install directory layout
    - registry key names
    - game launch arguments
  - Source: Hypergryph launcher endpoint response headers, fetched 2026-04-29.
  - Confidence: **High** for installer existence and current filename; **Medium** for long-term filename stability.

#### 2) Arknights: Endfield is a separate PC/mobile title surface

- Official site: `https://endfield.gryphline.com/`
  - Title: `Arknights: Endfield - Over the Frontier, Into the Front`
  - Meta description: `Arknights: Endfield is a real-time 3D RPG with strategic elements published by GRYPHLINE.`
  - Meta keywords explicitly include `Endfield PC` and `Endfield mobile`.
  - This is official evidence that Endfield is a separate product surface and is marketed for both PC and mobile.
  - Source: GRYPHLINE official site meta tags, fetched 2026-04-29.
  - Confidence: **High**

- No public Windows installer/download URL was found in the fetched Endfield page HTML during this research.
  - That absence is only evidence of **not found in current public page HTML**, not proof that no launcher exists.
  - Confidence: **Medium**

### Install detection inputs and confidence

| Input candidate | What was verified | Confidence | MVP use decision |
|---|---|---|---|
| Official Windows launcher download route | `https://ak.hypergryph.com/download` redirects Windows clients to `https://launcher.hypergryph.com/launcher/get_latest_launcher?...&ta=arknights&channel=1`. | **High** | Safe as evidence that an official Windows launcher exists. Not sufficient for local install detection. |
| Launcher installer filename pattern | Redirect target filename contained `HypergryphLauncher_v1.3.0.1301_1_1_arknights.exe` on 2026-04-29. | **High** for one observed installer; **Medium** for long-term stability | Useful as launcher-distribution evidence only, not as an installed-game detector. |
| Installed game executable name | Not verified from authoritative/public sources. | **Low / Unknown** | Must not be hard-coded for production detection yet. |
| Install directory layout | Not verified from authoritative/public sources. | **Low / Unknown** | Auto-detection should remain out of MVP. |
| Registry/config detection keys | Not verified from authoritative/public sources. | **Low / Unknown** | Do not add registry-based detection for Arknights in MVP. |
| Bilibili vs official CN install identity | No authoritative local install evidence found. | **Low / Unknown** | Treat as follow-up research only. |

### Launch behavior and constraints

- **Verified launcher behavior**: official Windows users are routed to a Hypergryph launcher installer endpoint, not directly to a publicly documented game executable.
- **What is safe to claim**: Starward can safely plan around manual install-path persistence first, because repository code already supports per-`GameBiz` path storage.
- **What is not safe to claim yet**:
  - the installed game binary name;
  - whether launch must go through a launcher bootstrap executable;
  - whether launch arguments are required;
  - what process name should be tracked at runtime.
- **Constraint for implementation**: until a local install or authoritative vendor documentation confirms the launch target, MVP should not promise one-click direct launch from a guessed executable path.
- **Research safety boundary**: this task intentionally stays within public/vendor-visible evidence and repository inspection only; it does not rely on reverse engineering, protocol emulation, anti-cheat interference, or unsupported launcher modification guidance.

### MVP support boundary justified by evidence

#### Safe MVP behavior

1. **Manual path persistence** for a dedicated Arknights identity is safe from current code structure.
   - Supported by generic install-path storage and normalization in `AppConfig.Setting.cs:450-468` and `GameLauncherService.cs:59-80,436-452`.
2. **Local path existence validation** is safe once the actual target executable is user-confirmed.
3. **Direct process launch** is only safe after the exact launch target is verified in local testing or authoritative docs.
   - Current code can launch a local executable, but external evidence collected here verifies only the official launcher installer endpoint, not the installed game binary.

#### Unsafe / non-MVP behavior

- **Installed-game auto-detection** based on registry/config paths is **not safe yet** because no authoritative Arknights registry/config location was verified, and current auto-search only knows HoYoPlay HYP registry roots.
- **Download / update / repair / predownload** are **not safe for MVP** because Starward’s existing version/package flows are HoYoPlay-based and no public Arknights launcher metadata contract was verified.
- **Endfield support** is **not MVP-safe** in this task because it is a separate title and no launcher/install details were verified.
- **Emulator/mobile variants** are **non-MVP**; official site evidence shows they are separate channels.

### Related Specs

- `.trellis/tasks/04-29-04-29-arknights-research/prd.md` — task goal and acceptance criteria for PC launcher metadata research.
- `.trellis/tasks/04-29-04-29-add-arknights-series-game-support/research/implementation-handoff.md` — internal coupling and subtask split already documented.

## Caveats / Not Found

### High-confidence unknowns that should block production implementation

These were **not** verified from authoritative/public sources in this research and should block production auto-detection/update work:

1. **Installed game executable name** for original Arknights after the launcher completes installation.
2. **Running process name** used by the installed game.
3. **Default install directory** used by the Hypergryph launcher.
4. **Registry uninstall key / install-location key / per-user config key**, if any.
5. **Whether the installed game can be launched directly by its game exe, or must be launched through a launcher bootstrap executable.**
6. **Required or optional game launch arguments** for normal startup.
7. **Whether a distinct Bilibili-native Windows launcher/client exists** and, if yes, whether its install identity differs from Hypergryph official CN.
8. **Any public launcher metadata contract** comparable to HoYoPlay package/branch APIs.

### Confidence summary

- Original Arknights CN has an official Windows launcher distribution: **High**
- Official evidence distinguishes native Windows vs mobile vs emulator channels: **High**
- Endfield is a separate PC/mobile title and should not share identity assumptions with original Arknights: **High**
- Safe MVP boundary = manual path-oriented support only, no auto-detect/update/repair: **High** from current code plus missing external evidence
- Exact installed binary / registry / launch-argument facts: **Low / Unknown**
