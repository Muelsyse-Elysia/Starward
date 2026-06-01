# Implementation Plan

1. Model official patch metadata
   - Replace raw `JsonElement? Patch` with typed Hypergryph patch package model.
   - Reuse package pack validation rules for URL, size, and MD5.

2. Plan incremental update
   - In Hypergryph RPC update planning, read local version and pass it to `GetLatestGameAsync`.
   - Prefer validated `patch.patches[]` for update when present.
   - Use full `pkg.packs[]` for install/no-patch fallback.

3. Contract tests and spec
   - Add/adjust contract tests for version-specific patch planning.
   - Update external package provider spec with the incremental patch contract.

4. Verification
   - Run contract tests.
   - Run final `build.ps1` build per project rule.
