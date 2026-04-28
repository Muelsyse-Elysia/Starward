# Retired: JavaScript API Patterns

This file is intentionally retired.

Starward backend implementation uses C# services, Dapper/SQLite, Serilog/`ILogger<T>`, and named-pipe gRPC where cross-process behavior is required. It does not use TypeScript procedure handlers, Zod validation, Electron IPC handlers, Drizzle queries, or `net.fetch` guidance.

For current guidance, read:

- `./database.md`
- `./error-handling.md`
- `./logging.md`
- `./quality.md`
- `../guides/transaction-consistency-guide.md`

Historical JavaScript API content in this file should be treated only as obsolete template residue.
