# Implementation Plan

## Current Phase

User selected the Xel-like local server switching scope. Implementation may proceed after Trellis task activation and pre-development guideline review.

## Recommended Implementation Order

### Track A — Safe MVP: Google Play Games evidence + launch guidance

1. Re-read implementation guidelines before editing:
   - `.trellis/spec/guides/pre-implementation-checklist.md`
   - `.trellis/spec/guides/cross-layer-thinking-guide.md`
   - `.trellis/spec/guides/external-provider-research-guide.md`
   - `.trellis/spec/backend/external-package-providers.md`
   - relevant backend/frontend/shared quality docs.
2. Search current unsupported-message and custom-launch flows:
   - `GameLauncherService.GetUnsupportedGameFeatureMessage`
   - `GameLauncherService.ShouldConfigureCustomLaunch`
   - `GameLauncherPage.CheckGameVersion`
   - `GameLauncherSettingDialog` startup argument/custom executable page
   - `GameSelector` custom launch indicators.
3. Implement only minimal UX/logic needed to make unsupported GPG package behavior clear:
   - keep package capability gates unchanged;
   - do not execute Google installer;
   - optionally detect Google Play Games installation state if it can be done from stable public install locations/uninstall registry;
   - improve messages or setting affordance for custom launch.
4. Add/update contract checks proving:
   - `arknights_global` package install/update/repair/predownload remains disabled;
   - `endfield_global` package install/update/repair/predownload remains disabled;
   - Google Play Games installer/bootstrapper evidence does not create a package identity;
   - custom launch does not infer package support or process identity where no executable is known.
5. Run validation commands listed below.

### Track B — Selected higher-risk extension: user-provided local server switching

The user explicitly requested Xel-like server switching behavior. Implement this track with confirmation gates and without bundling third-party payload files.

1. Add a dedicated app-side service, not RPC package planning:
   - likely path: `src/Starward/Features/GameLauncher/HypergryphServerSwitchService.cs` or a new focused feature folder if UI grows.
2. Add a small descriptor/plan model:
   - supported pairs/variants;
   - expected executable;
   - payload path;
   - dry-run file list.
3. Add persisted payload path settings only if necessary:
   - prefer `AppConfig` keys scoped by `GameBiz`, e.g. `hypergryph_switch_payload_path_{biz}`;
   - no database migration unless a later design requires structured history/backups.
4. Implement validation first:
   - root exists;
   - expected executable exists;
   - payload exists and has files;
   - payload is not game root and not inside game root;
   - relative paths cannot traverse outside root;
   - target files require explicit overwrite confirmation.
5. Implement dry-run plan before actual overlay.
6. Add UI confirmation with warnings for:
   - overwriting game files;
   - closing/killing game processes;
   - user-provided payload responsibility;
   - copy fallback if hardlink fails.
7. Implement hardlink-or-copy only after confirmation.
8. Add tests or contract checks for validation and capability boundaries.
9. Run validation commands listed below.

## Files Likely In Scope

Safe MVP likely touches only a subset of:

- `src/Starward/Features/GameLauncher/GameLauncherService.cs`
- `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs`
- `src/Starward/Features/GameLauncher/GameLauncherSettingDialog.xaml.cs`
- `src/Starward/Features/GameSelector/GameSelector.xaml.cs`
- `src/Starward/AppConfig.Setting.cs`
- `src/Starward.ContractTests/Program.cs`
- Starward language resource files if user-facing strings are added.
- `.trellis/spec/backend/external-package-providers.md` only if durable GPG/server-switching lessons should be recorded.

Optional server switching may additionally touch:

- new `HypergryphServerSwitchService` / model files;
- game launcher page XAML/resources if adding a visible switch button/dialog;
- app service registration in `AppConfig.ServiceProvider.cs`;
- additional contract or unit-like checks.

## Files Out of Scope Unless New Evidence Appears

- `src/Starward.RPC/GameInstall/*` for Google Play Games global package support.
- `src/Starward.RPC/GameInstall/GamePackageService.cs` for global package planning.
- HoYoPlay package implementation paths, except for regression tests asserting they stay unchanged.
- Bundled payload/assets copied from Xel Launcher or game installs.

## Validation Commands

Run after implementation:

```powershell
dotnet run --project "D:/github/Starward/src/Starward.ContractTests/Starward.ContractTests.csproj" -c Debug
dotnet build "D:/github/Starward/src/Starward/Starward.csproj" -c Debug -p:Platform=x64 --no-restore
git -C "D:/github/Starward" diff --check
```

If only planning documents are changed, run at least:

```powershell
git -C "D:/github/Starward" diff --check -- .trellis/tasks/05-31-google-play-games-multiserver/prd.md .trellis/tasks/05-31-google-play-games-multiserver/design.md .trellis/tasks/05-31-google-play-games-multiserver/implement.md
```

## Review Gates Before `task.py start`

- [ ] User has chosen Safe MVP vs Safe MVP + local server switching.
- [ ] If local switching is chosen, user explicitly accepts that Starward will implement a feature that can overwrite files in a selected game directory after confirmation.
- [ ] PRD/design/implementation plan updated with the chosen scope.
- [ ] No package install capability is added for global GPG games without official package metadata.
- [ ] No automatic execution of `Install-Arknights-GooglePlayGames.exe` or other unknown installer.

## Rollback Points

- Safe MVP: revert message/detection/custom-launch UI changes and related contract test updates.
- Server switching: keep the service and UI behind a disabled capability until validations pass; if behavior is risky, remove the overlay command while leaving custom launch behavior intact.
