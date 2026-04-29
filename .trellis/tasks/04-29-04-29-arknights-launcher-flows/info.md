# Launcher flow design for Arknights MVP

## Goal

Enable only the safest launcher behavior for Arknights without invoking HoYoPlay package/update infrastructure.

## MVP behavior

### Supported

- manual installation path selection;
- local executable existence check;
- direct game launch from the selected install folder;
- running-process detection if executable/process name is verified;
- persisted start arguments if they are confirmed safe and optional.

### Explicitly unsupported

- game download;
- update;
- repair;
- predownload;
- package metadata refresh through HoYoPlay;
- launcher-side account/session features.

## Architecture fit with current code

Current reusable pieces:

- `AppConfig.Get/SetGameInstallPath(GameBiz)`
- `GameLauncherService.ChangeGameInstallPath(GameBiz, path)`
- removable-storage path handling
- generic process start and playtime logging

Current risky pieces that must remain gated:

- `GetLatestGameVersionAsync(GameId)`
- HoYoPlay config/branch/package APIs
- selector auto-search through HYP registry
- RPC uninstall/package flows that assume HoYoPlay metadata

## Recommended implementation shape

### Capability checks

Introduce explicit feature checks before UI or services call HoYoPlay-specific flows.

Example capability categories:

- `CanLaunch`
- `CanDetectInstallAutomatically`
- `CanCheckUpdates`
- `CanRepair`
- `CanPreDownload`

Arknights MVP should be:

- `CanLaunch = true`
- `CanDetectInstallAutomatically = false` until research confirms inputs
- `CanCheckUpdates = false`
- `CanRepair = false`
- `CanPreDownload = false`

### Exe resolution

Add one verified Arknights mapping in the launcher service only after research confirms the exe name.

Until then, implementation should not guess the filename in production code.

### User-facing failure behavior

If install path is missing or exe is absent:

- log a warning with context;
- show a clear UI message instructing the user to set the install path manually;
- do not fall through to HoYoPlay install/update actions.

## Files likely to change later

- `src/Starward/Features/GameLauncher/GameLauncherService.cs`
- `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs`
- `src/Starward/Features/GameLauncher/GameLauncherSettingDialog.xaml.cs`
- possibly `src/Starward/Features/GameInstall/*` for disable/hide logic

## Test expectations

- launch-state logic returns unsupported for update/repair/predownload on Arknights;
- missing install path yields controlled failure;
- existing HoYoverse launch paths remain unchanged.

## Non-goals

This subtask must not attempt to replicate an official Arknights launcher.
