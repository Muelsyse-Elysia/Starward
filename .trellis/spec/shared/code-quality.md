# Shared Code Quality Guidelines

> These rules describe Starward's current C#/.NET practices. They intentionally avoid generic Electron/TypeScript rules.

## Follow Existing Patterns First

Before changing a pattern, inspect nearby real files. Good starting points:

- `src/Starward/AppConfig.ServiceProvider.cs`
- `src/Starward/AppConfig.Configuration.cs`
- `src/Starward/Frameworks/PageBase.cs`
- `src/Starward/Features/Database/DatabaseService.cs`
- `src/Starward.RPC/Program.cs`
- `src/Starward/App.xaml.cs`

Do not introduce a new architectural style just because it is a general best practice.

## C# Naming and Layout

Use normal C# conventions already visible in the repository:

| Item | Convention |
| --- | --- |
| Types, pages, controls, services | PascalCase |
| Methods and public properties | PascalCase |
| Local variables and parameters | camelCase |
| Private fields | Follow nearby file style; do not mass-rename unrelated fields |
| XAML pages/controls/windows | `Name.xaml` + `Name.xaml.cs` partial class |

## Nullability Reality

Starward uses nullable reference types, but also uses null-forgiving operators in established patterns.

Accepted examples:

- `AppConfig.GetService<T>()` and `AppConfig.GetLogger<T>()` return service provider values with `!`.
- XAML lifecycle code may use `null!` during unload cleanup.
- Generated MVVM/XAML members may not fit strict constructor initialization.

Prefer explicit null checks for values that can be absent in normal runtime flow. Do not mechanically remove every `!` from existing-style code.

## Error Handling Reality

Do not blanket-ban empty catches or fallback defaults.

Accepted patterns include:

- database/config reads returning caller-provided defaults;
- best-effort cleanup;
- optional environment probes;
- lifecycle cleanup where failures are non-critical.

Require logging or failure propagation for:

- schema migrations;
- destructive writes;
- RPC/process startup failures;
- user-visible operations where silent failure would confuse the user;
- unexpected exceptions in core services.

## Logging

Use the existing logging stack:

- Serilog setup in `AppConfig.ServiceProvider.cs`;
- `ILogger<T>` from `Microsoft.Extensions.Logging`;
- direct `Log.Warning` / `Log.Error` in early process startup such as `src/Starward.RPC/Program.cs`.

Avoid `Console.WriteLine` for app diagnostics unless it is clearly test/build tooling code.

## Source Generators

CommunityToolkit.Mvvm source generators are part of the codebase. Allow attributes such as:

- `[INotifyPropertyChanged]`
- `[ObservableProperty]`
- `[RelayCommand]`

Do not expand generated boilerplate manually.

## Platform-Specific Code

Starward is a Windows desktop app. Windows-specific APIs are expected in appropriate locations:

- registry access in configuration paths;
- WebView2 data folder environment setup;
- Windows principal/admin checks;
- AppInstance activation forwarding;
- named pipes for RPC.

Do not replace these with cross-platform abstractions unless the feature is actually being made cross-platform.

## Review Checklist

- Does the change match the folder and naming style of nearby files?
- Does it reuse existing services and logging setup?
- Does database code go through the existing Dapper/SQLite path?
- Does UI code respect WinUI lifecycle and cleanup patterns?
- Are fallback/silent-catch behaviors intentional and narrow?
- Are new docs/spec changes based on real Starward files rather than templates?
