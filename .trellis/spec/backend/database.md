# Database Guidelines

> Starward uses SQLite through `Microsoft.Data.Sqlite` and Dapper. It does not use Drizzle, Prisma, Entity Framework, or `better-sqlite3`.

## Real Entry Point

The app database is managed in:

- `src/Starward/Features/Database/DatabaseService.cs`

This file is the primary reference for connection setup, type handlers, migrations, fallback behavior, and common app setting persistence.

## Connection Pattern

Use `DatabaseService.CreateConnection()` for app database access:

```csharp
public static SqliteConnection CreateConnection()
{
    var con = new SqliteConnection(_connectionString);
    con.Open();
    return con;
}
```

Expected usage pattern:

```csharp
using var con = DatabaseService.CreateConnection();
var rows = con.Query<T>(sql, args).ToList();
```

Do not introduce a parallel SQLite connection factory for the same app database unless there is a clear reason.

## Dapper Type Handlers

`DatabaseService` registers custom Dapper type handlers in its static constructor:

```csharp
SqlMapper.AddTypeHandler(new DapperSqlMapper.DateTimeOffsetHandler());
SqlMapper.AddTypeHandler(new DapperSqlMapper.StringListHandler());
SqlMapper.AddTypeHandler(new DapperSqlMapper.GameBizHandler());
```

When adding a persisted custom type:

1. Prefer an existing handler if one already maps the type.
2. Add a new `DapperSqlMapper` handler only when a type cannot be represented cleanly by primitive SQLite values.
3. Register the handler in the same static initialization path so it is available before queries run.

## Migration Pattern

Starward uses SQLite `PRAGMA USER_VERSION` and an ordered SQL list, not generated migration files.

Current pattern in `DatabaseService.cs`:

```csharp
int version = con.QueryFirstOrDefault<int>("PRAGMA USER_VERSION;");
if (version == 0)
{
    con.Execute("PRAGMA JOURNAL_MODE = WAL;");
}
foreach (var sql in DatabaseSqls.Skip(version))
{
    con.Execute(sql);
}
```

Guidelines for schema changes:

- Append migration SQL to the existing ordered migration list.
- Keep each migration idempotent where practical.
- Update `PRAGMA USER_VERSION` consistently with the existing migration sequence.
- Do not reorder old migrations.
- Do not replace this with a new migration framework as part of ordinary feature work.

## Query Style

Use Dapper extension methods already present in the codebase:

| Operation | Common API |
| --- | --- |
| Single scalar | `QueryFirstOrDefault<T>()` |
| Single row | `QueryFirstOrDefault<T>()`, `QuerySingleOrDefault<T>()` as appropriate |
| Multiple rows | `Query<T>()` |
| Write command | `Execute()` |

Keep SQL readable and close to the method that owns it unless the query is already part of the shared database SQL list.

## Settings and Fallback Reads

Some database reads intentionally return a fallback value on failure. `DatabaseService.cs` includes patterns equivalent to:

```csharp
catch
{
    return defaultValue;
}
```

This is accepted for non-critical settings/configuration reads where app startup resilience is more important than surfacing every storage error to the user.

Do not use silent fallback for:

- destructive writes;
- schema migration failures;
- data corruption that would cause incorrect user-visible state;
- failures that are already logged in nearby existing code.

## WAL Mode

The initial database setup enables WAL mode for new databases:

```sql
PRAGMA JOURNAL_MODE = WAL;
```

Do not disable WAL mode casually. If a change touches journaling, locking, or concurrency, verify it against Starward's startup and multi-process behavior.

## Anti-Patterns

Avoid these when modifying Starward database code:

- Adding Drizzle/Entity Framework migrations beside the current migration list.
- Creating a second app database path without updating `AppConfig`/environment logic.
- Replacing Dapper type handlers with ad-hoc serialization in each query.
- Treating all `catch { }` and fallback defaults in `DatabaseService` as bugs; first determine whether they are intentional resilience paths.
