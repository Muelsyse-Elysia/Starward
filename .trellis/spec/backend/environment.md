# Environment and App Configuration

> Starward environment guidance covers Windows desktop startup, portable/removable storage behavior, registry/config-file loading, cache paths, and WebView2 data folders.

## Actual Scope

Starward is a Windows WinUI/.NET application. Environment behavior is implemented through `AppConfig` and related startup code, not through Electron app paths or JavaScript process setup.

Use this guide when changing:

- Application data or cache folders.
- Portable/removable storage behavior.
- `config.ini` or registry loading.
- WebView2 user data folder setup.
- Startup-time environment variables.

## Configuration Sources

Starward supports multiple configuration sources. Preserve the existing precedence and fallback behavior unless the task explicitly changes it.

Important concepts include:

- Install type detection.
- Portable mode.
- Removable storage mode.
- Local config file loading.
- Registry loading.
- Cache folder resolution.

## Portable and Removable Storage

When changing path logic:

- Check both installed and portable scenarios.
- Check removable storage behavior.
- Keep paths deterministic and writable.
- Avoid assuming the executable directory is always writable.
- Preserve compatibility with existing `config.ini` behavior.

## WebView2 Data Folder

Starward sets the `WEBVIEW2_USER_DATA_FOLDER` process environment variable for WebView2 data isolation.

When touching this behavior:

- Set it early enough for WebView2 initialization.
- Keep the folder under the resolved app/cache data location.
- Avoid sharing unintended state between portable and installed modes.

## Fallback Behavior

Some configuration paths intentionally catch non-critical failures and fall back to defaults. Do not replace these with hard failures unless the existing behavior is clearly wrong for the task.

If changing fallback logic:

- Identify the user-visible effect.
- Add logging when diagnostics are valuable.
- Preserve app startup resilience for optional configuration sources.

## Quick Reference

| Concern | Starward Reality |
| --- | --- |
| App config entry point | `AppConfig` |
| Portable config | `config.ini` near portable installation paths |
| Windows integration | Registry and app instance behavior |
| Web runtime data | WebView2 user data folder |
| JavaScript/Electron userData | Obsolete template residue |

## Real Reference Files

- `src/Starward/AppConfig.Configuration.cs`
- `src/Starward/App.xaml.cs`
