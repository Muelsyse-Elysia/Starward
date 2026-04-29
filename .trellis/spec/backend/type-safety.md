# Backend Type Safety Guidelines

> Starward backend type safety means C#/.NET nullability, explicit service contracts, Dapper models, and source-generator-aware code. It is not TypeScript or schema-library guidance.

## Game Identity and HoYoPlay Boundaries

### 1. Scope / Trigger
- Trigger: backend/core code maps `GameBiz` into HoYoPlay identifiers, launcher IDs, install paths, or feature metadata.
- `GameBiz.IsKnown()` means Starward recognizes the business identity; it does not imply HoYoPlay support.

### 2. Signatures
```csharp
public static GameId? GameId.FromGameBiz(GameBiz gameBiz);
public static string? LauncherId.FromGameBiz(GameBiz biz);
public bool GameBiz.IsKnown();
```

### 3. Contracts
- `GameId.FromGameBiz(...)` returns a non-null value only for HoYoPlay-backed games.
- `LauncherId.FromGameBiz(...)` must not infer non-HoYoPlay games from suffixes such as `_cn` or `_global`.
- Supported non-HoYoPlay games may be known `GameBiz` values while both HoYoPlay `GameId` and `LauncherId` are `null`.

### 4. Validation & Error Matrix
| Condition | Behavior |
| --- | --- |
| HoYoPlay-backed `GameBiz` | Return existing `GameId` / launcher ID mapping |
| Known non-HoYoPlay `GameBiz` | Return `null` for HoYoPlay IDs; keep `IsKnown()` true |
| Unknown `GameBiz` | Return `null` and keep unsupported/default behavior |
| Caller needs HoYoPlay metadata | Require non-null `GameId` before service call |

### 5. Good/Base/Bad Cases
- Good: `arknights_cn` is known but `GameId.FromGameBiz(arknights_cn)` and `LauncherId.FromGameBiz(arknights_cn)` return `null`.
- Base: existing HoYoverse values keep their persisted strings and mappings.
- Bad: `value.EndsWith("_cn") => ChinaOfficial` catching a known non-HoYoPlay game.

### 6. Tests Required
- Assert all existing HoYoverse `GameBiz` values map to the same `GameId` and launcher IDs as before.
- Assert known non-HoYoPlay `GameBiz` values return `null` for HoYoPlay IDs.
- Assert callers skip HoYoPlay metadata paths when `GameId` is `null`.

### 7. Wrong vs Correct
#### Wrong
```csharp
string value when value.EndsWith("_cn") => LauncherId.ChinaOfficial,
```

#### Correct
```csharp
GameBiz.arknights_cn => null,
string value when value.EndsWith("_cn") => LauncherId.ChinaOfficial,
```

## Launcher Capability Gating for Non-HoYoPlay Games

### 1. Scope / Trigger
- Trigger: launcher services or UI add support for a known game whose install/update metadata is not provided by HoYoPlay.
- Capability checks are required before code calls HoYoPlay package, branch, repair, install, update, or predownload services.

### 2. Signatures
```csharp
public static bool GameLauncherService.IsHoYoPlayGame(GameBiz gameBiz);
public static bool GameLauncherService.CanCheckGamePackage(GameBiz gameBiz);
public static bool GameLauncherService.CanRepairGame(GameBiz gameBiz);
public static bool GameLauncherService.CanPreDownloadGame(GameBiz gameBiz);
public static bool GameLauncherService.CanDirectLaunchGame(GameBiz gameBiz);
public Task<Process?> GameLauncherService.StartGameAsync(GameBiz gameBiz);
```

### 3. Contracts
- `IsHoYoPlayGame(...)` is the gate for HoYoPlay-only metadata operations.
- `CanCheckGamePackage`, `CanRepairGame`, and `CanPreDownloadGame` must return `false` for known non-HoYoPlay games until a verified metadata contract exists.
- `CanDirectLaunchGame(...)` may be `true` for a non-HoYoPlay game only when a user-configured executable path exists, such as the existing third-party tool path.
- `StartGameAsync(GameBiz)` must not infer or hard-code an unverified game executable name.

### 4. Validation & Error Matrix
| Condition | Behavior |
| --- | --- |
| HoYoPlay game | Existing install/update/repair/predownload behavior remains available |
| Known non-HoYoPlay game with no custom executable | Preserve manual path setting; show unsupported/fallback state for launch/update-like actions |
| Known non-HoYoPlay game with custom executable | Launch only that user-configured executable and optional start arguments |
| Missing verified package/update contract | Do not call HoYoPlay package, branch, repair, update, predownload, or install services |

### 5. Good/Base/Bad Cases
- Good: Arknights stores install path by `GameBiz`, disables package/repair/predownload, and launches only the configured custom executable.
- Base: Genshin/Star Rail/BH3/ZZZ still use `GameId` and existing HoYoPlay services.
- Bad: adding `GetGameExeName(GameBiz.arknights_cn) => "Arknights.exe"` without verified local install evidence.

### 6. Tests Required
- Assert non-HoYoPlay launcher state does not call `GetLatestGameVersionAsync`, `StartUpdateAsync`, `StartRepairAsync`, `StartPredownloadAsync`, or package metadata APIs.
- Assert manual path persistence uses `GameBiz` APIs and survives without `GameId`.
- Assert custom executable launch uses the persisted executable path and does not infer an executable name.
- Assert existing HoYoPlay game launch/update decisions are unchanged.

### 7. Wrong vs Correct
#### Wrong
```csharp
var latest = await _gameLauncherService.GetLatestGameVersionAsync(CurrentGameId);
```

#### Correct
```csharp
if (GameLauncherService.CanCheckGamePackage(CurrentGameBiz))
{
    var latest = await _gameLauncherService.GetLatestGameVersionAsync(CurrentGameId);
}
```


## C# Nullability

- Respect nullable annotations on models, services, and API contracts.
- Use local null checks when data can genuinely be absent.
- Preserve established null-suppression patterns where lifecycle or DI guarantees assignment.
- Do not add blanket rules that ban all `!`; Starward uses intentional suppression in controlled places.

Common accepted patterns include:

- `AppConfig.GetService<T>()!` after service provider construction.
- `AppConfig.GetLogger<T>()!` for registered loggers.
- XAML/MVVM lifecycle fields initialized by generated or framework code.

## Service Contracts

- Prefer named request/response/model types already used by the feature.
- Keep return values explicit: nullable return, default return, thrown exception, and logged fallback should each mean different things.
- Follow nearby service conventions before introducing a new result wrapper.
- Do not model C# service contracts after JavaScript discriminated unions unless the project already has an equivalent type.

## Database Model Safety

- Keep SQL column names, Dapper model properties, and migration statements aligned.
- Use `DatabaseService.CreateConnection()` for app database access.
- Verify nullable database columns map to nullable C# properties.
- Avoid changing persisted type meaning without reviewing all reads, writes, and migrations.

## External Data Boundaries

At external boundaries such as APIs, files, registry values, process input, or RPC:

- Validate required fields before use.
- Normalize values once at the boundary where possible.
- Log unexpected invalid data when it helps diagnosis.
- Preserve intentional fallback/default behavior for compatibility paths.

## Source Generators and Partial Types

Starward uses source-generated code in MVVM and related patterns.

- Check generated member conventions before renaming source fields.
- Keep partial classes and attributes consistent with nearby code.
- Do not assume a property is unused just because it is referenced only by XAML or generated code.

## Quick Reference

| Concern | Guidance |
| --- | --- |
| Nullability | Check when uncertain; preserve controlled suppressions |
| Validation | C# guards and boundary normalization |
| Persistence | Dapper models match SQLite schema |
| Service types | Named C# models/contracts |
| Generated code | Respect CommunityToolkit.Mvvm and partial patterns |

## Real Reference Files

- `src/Starward/AppConfig.ServiceProvider.cs`
- `src/Starward/Features/Database/DatabaseService.cs`
- `src/Starward/Frameworks/PageBase.cs`
