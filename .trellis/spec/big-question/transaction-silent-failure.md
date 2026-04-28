# Transaction Helper Silent Failure

> **Severity**: P1 - Partial writes can make UI, database, sync/config, or logs disagree.

## Problem

An operation appears to succeed, but one required part of the write path failed:

- UI shows success but data is stale after reload.
- Database row exists but related row/config value is missing.
- Logs show an error while the caller treats the operation as successful.
- Some pages show updated values while others show defaults.

## Root Cause

A helper used inside a required write path handled an error locally and allowed the caller to continue.

In Starward this can happen when:

- A database helper catches/logs and returns without aborting a required transaction.
- A service treats a required side effect as optional.
- A config write fails but in-memory state is updated as if it succeeded.
- UI refresh happens before the durable write is complete.

## Required Behavior

Functions participating in an atomic operation must do one of the following:

1. Throw on failure so the caller can roll back or surface the error.
2. Return an explicit result that the caller must check.
3. Be clearly documented as optional, with failure intentionally ignored.

Never silently return from a required transaction helper when the caller needs all steps to succeed.

## Dapper/SQLite Pattern

Use one connection and transaction for coupled database writes.

```csharp
using var con = DatabaseService.CreateConnection();
using var trans = con.BeginTransaction();

try
{
    // Execute all required writes with the same transaction.
    trans.Commit();
}
catch
{
    trans.Rollback();
    throw;
}
```

Follow the local file's existing Dapper style when adapting this pattern.

## Review Checklist

- [ ] Does every required helper either throw or return a checked result?
- [ ] Are caught exceptions rethrown when the transaction must abort?
- [ ] Are optional failures explicitly documented as optional?
- [ ] Does UI refresh only after durable success?
- [ ] Are logs sufficient to diagnose unexpected failures?
- [ ] Are config/cache updates consistent with persisted state?

## Anti-Patterns

- Logging an error and returning success to the caller.
- Catching and swallowing required write failures.
- Updating UI state before the write commits without rollback behavior.
- Treating sync/config/RPC side effects as optional when the feature requires them.

## Related Specs

- `../guides/transaction-consistency-guide.md`
- `../backend/error-handling.md`
- `../backend/database.md`
