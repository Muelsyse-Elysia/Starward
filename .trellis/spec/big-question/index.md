# Starward Common Pitfalls

> Curated pitfalls for Starward's WinUI/.NET/SQLite/Dapper/Windows desktop codebase.

This index separates current Starward guidance from retired desktop-template residue. Only current entries should influence implementation decisions.

## Severity Levels

| Level | Description |
| --- | --- |
| P0 | App crashes or fails to start |
| P1 | Feature broken or data loss possible |
| P2 | Degraded experience, workaround exists |

## Current Starward Guidance

### Database and Data Semantics

| Document | Severity | Summary |
| --- | --- | --- |
| [timestamp-precision.md](./timestamp-precision.md) | P1 | Timestamp unit/format mismatches across APIs, C#, SQLite, and UI |
| [transaction-silent-failure.md](./transaction-silent-failure.md) | P1 | Multi-step writes must preserve transaction and error semantics |

### WinUI Layout and Windows Input

| Document | Severity | Summary |
| --- | --- | --- |
| [css-flex-centering.md](./css-flex-centering.md) | P2 | Retained only if translated as WinUI/XAML visual-centering guidance |
| [bluetooth-hid-device.md](./bluetooth-hid-device.md) | P2 | Hardware/input notes require Starward-specific validation before use |
| [global-keyboard-hooks.md](./global-keyboard-hooks.md) | P2 | Windows hotkey/input notes require Starward-specific validation before use |

## Retired Template Residue

The following files describe obsolete Electron/React/Vite/native-module pitfalls. They are not active Starward guidance and should not be injected for implementation unless a task is explicitly cleaning retired docs.

| Document | Status | Reason |
| --- | --- | --- |
| [native-module-packaging.md](./native-module-packaging.md) | Retired | Starward does not package JavaScript native modules or Electron apps |
| [native-module-complex-deps.md](./native-module-complex-deps.md) | Retired | Starward does not use Electron native module dependency packaging |
| [ipc-handler-registration.md](./ipc-handler-registration.md) | Retired | Starward uses C# services and named-pipe gRPC sidecar, not Electron IPC |
| [network-stack-differences.md](./network-stack-differences.md) | Retired | Starward networking is not split between Electron main and renderer stacks |
| [react-usestate-function.md](./react-usestate-function.md) | Retired | Starward does not use React state hooks |

## Quick Debugging Checklist

### App Startup or Configuration Problems

1. Check `AppConfig` configuration loading and fallback behavior.
2. Check portable/removable storage path assumptions.
3. Check WebView2 user data folder setup if WebView2 behavior changed.

### Data Not Persisting or Displaying Correctly

1. Check database migration order and `PRAGMA USER_VERSION`.
2. Check timestamp units and stored formats.
3. Check transaction scope and error handling.
4. Check UI refresh, observable state, and service return values.

### UI Layout or Interaction Problems

1. Check XAML layout containers, alignment, and resource usage.
2. Check page lifecycle (`Loaded`/`Unloaded`, `PageBase.OnLoaded()`/`OnUnloaded()`).
3. Check whether the issue is in binding state, service data, or visual layout.

## Technology Stack Coverage

Current Starward pitfalls apply to:

- C# / .NET
- WinUI 3 + XAML
- CommunityToolkit.Mvvm
- SQLite through `Microsoft.Data.Sqlite` and Dapper
- Serilog + `ILogger<T>`
- ASP.NET Core gRPC over Windows named pipes
- Windows desktop configuration, registry, WebView2, portable/removable storage
