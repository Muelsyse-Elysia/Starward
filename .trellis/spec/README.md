# Starward Development Guidelines

Project-specific guidelines for Starward. These files document the codebase as it exists today, not an idealized template.

## Actual Tech Stack

- **Language**: C# / .NET
- **Desktop UI**: WinUI 3 + XAML
- **MVVM helpers**: CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`, `[INotifyPropertyChanged]`)
- **Services**: `Microsoft.Extensions.DependencyInjection` via the static `AppConfig` service locator
- **Logging**: Serilog + `ILogger<T>`
- **Database**: SQLite through `Microsoft.Data.Sqlite` and Dapper
- **RPC sidecar**: ASP.NET Core `WebApplication` + gRPC over Windows named pipes
- **Platform**: Windows desktop, including registry, app instance activation, WebView2 data folder, portable/removable storage modes

## Structure

### [Frontend](./frontend/index.md)

WinUI 3 UI and XAML code-behind patterns:

- [Directory Structure](./frontend/directory-structure.md)
- [Components](./frontend/components.md)
- [State Management](./frontend/state-management.md)
- [Type Safety](./frontend/type-safety.md)
- [Quality](./frontend/quality.md)

Retired frontend template leaves such as React hooks, browser API restrictions, or web CSS guidance are not active Starward guidance.

### [Backend](./backend/index.md)

Application services, persistence, environment, logging, and RPC patterns:

- [Directory Structure](./backend/directory-structure.md)
- [Database](./backend/database.md)
- [Error Handling](./backend/error-handling.md)
- [Logging](./backend/logging.md)
- [Environment](./backend/environment.md)
- [Type Safety](./backend/type-safety.md)
- [Quality](./backend/quality.md)

### [Shared](./shared/index.md)

Repository-wide C#/.NET guidance:

- [Code Quality](./shared/code-quality.md)
- [C# Type Conventions](./shared/typescript.md)
- [Timestamp Handling](./shared/timestamp.md)
- [Git Conventions](./shared/git-conventions.md)

Retired setup documents for JavaScript package managers or Electron packaging are not active Starward guidance.

### [Guides](./guides/index.md)

General Trellis thinking guides translated to Starward's WinUI/.NET/services/database reality.

### [Big Questions](./big-question/index.md)

Curated Starward pitfalls and retired template notes. Only entries marked as current Starward guidance should be used for implementation decisions.

## Ground Rules for Agents

1. **Document reality, not ideals.** Follow the patterns already present in `src/Starward`, `src/Starward.Core`, and `src/Starward.RPC`.
2. **Do not introduce Electron, React, TypeScript, Vite, Tailwind, Drizzle, better-sqlite3, pnpm, or npm patterns.** They are obsolete template leftovers and not Starward's stack.
3. **Reference real files when making architectural decisions.** Useful examples include:
   - `src/Starward/AppConfig.ServiceProvider.cs`
   - `src/Starward/AppConfig.Configuration.cs`
   - `src/Starward/Frameworks/PageBase.cs`
   - `src/Starward/Features/Database/DatabaseService.cs`
   - `src/Starward.RPC/Program.cs`
   - `src/Starward/App.xaml.cs`
4. **Preserve established exception patterns.** `GetService<T>()!`, `GetLogger<T>()!`, selected `catch { }`, fallback defaults, and unload-time `null!` assignments exist in this codebase and must not be treated as blanket violations.
