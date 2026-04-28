# C#/.NET Type Conventions

> Legacy filename note: this file used to contain TypeScript guidance. In Starward it documents C#/.NET type conventions for the current WinUI codebase.

## Actual Scope

Starward uses C# and .NET across the desktop app, shared libraries, setup projects, and RPC sidecar. Do not apply JavaScript or TypeScript type rules to this repository.

## Public API Shape

- Use explicit return types for public methods and properties.
- Prefer domain models and DTOs already defined under `src/Starward.Core` and feature folders.
- Keep service contracts readable: avoid returning loosely shaped objects when a named type already exists.
- Preserve existing async naming and `Task`/`Task<T>` patterns.

## Nullability Reality

Starward uses nullable reference type annotations, but it also has established framework patterns where `null!` or `!` is intentional.

Acceptable existing patterns include:

- `AppConfig.GetService<T>()!` and `AppConfig.GetLogger<T>()!` after service provider construction.
- XAML lifecycle fields that are assigned during `InitializeComponent`, `Loaded`, or page setup.
- Unload-time assignments to `null!` where the existing code intentionally releases references.

Do not introduce blanket rules such as "never use `!`". Prefer a local null check when ownership is uncertain, but preserve project conventions when the lifecycle is controlled by WinUI, DI, or generated code.

## MVVM Source Generators

CommunityToolkit.Mvvm is part of the actual stack.

- Follow existing `[ObservableProperty]`, `[RelayCommand]`, and `[INotifyPropertyChanged]` usage.
- Do not hand-write boilerplate property changed code when nearby code uses generators.
- Keep generated partial members in the same partial class pattern used by the feature.
- Remember that generated members may not be visible as explicit source in the same file.

## Data and Database Types

- Use `Microsoft.Data.Sqlite` and Dapper conventions already present in database services.
- Keep SQLite storage types explicit in SQL migrations.
- Map persisted data to named C# records/classes instead of untyped dictionaries unless the existing API requires dictionary-shaped data.
- Add Dapper type handlers only when there is a real conversion need and an existing pattern to follow.

## Validation Boundaries

Runtime validation in Starward is usually implemented with C# checks, service-level guards, SQLite constraints, and API-specific models. Do not add schema libraries from other ecosystems.

When accepting external data:

- Validate required fields at the boundary.
- Normalize values before writing to SQLite.
- Log or surface errors according to `backend/error-handling.md`.
- Keep fallback behavior if existing callers rely on defaults.

## Quick Reference

| Decision | Starward Guidance |
| --- | --- |
| Type system | C#/.NET, not TypeScript |
| UI generated code | CommunityToolkit.Mvvm source generators |
| Null suppression | Allowed only when lifecycle/DI pattern is established |
| Runtime validation | C# guards, service checks, SQLite constraints, API models |
| Database mapping | Dapper + named C# models |

## Real Reference Files

- `src/Starward/AppConfig.ServiceProvider.cs`
- `src/Starward/Frameworks/PageBase.cs`
- `src/Starward/Features/Database/DatabaseService.cs`
