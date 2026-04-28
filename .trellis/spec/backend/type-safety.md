# Backend Type Safety Guidelines

> Starward backend type safety means C#/.NET nullability, explicit service contracts, Dapper models, and source-generator-aware code. It is not TypeScript or schema-library guidance.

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
