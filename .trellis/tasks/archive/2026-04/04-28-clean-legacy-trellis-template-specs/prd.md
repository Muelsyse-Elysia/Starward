# Clean Legacy Trellis Template Specs

## Purpose

Finish the Trellis bootstrap cleanup by replacing or retiring optional spec files that still contain generic Electron, React, TypeScript, Drizzle, better-sqlite3, Tailwind, or pnpm template guidance.

The bootstrap task has already rewritten the core Starward specs and JSONL context files. This follow-up is intentionally P2 because the remaining files are lower-priority optional guides or legacy template leaves, but they can still mislead future agents if injected.

## Scope

Review and update the remaining `.trellis/spec/` files that still mention the old template stack.

Likely targets include:

- `.trellis/spec/shared/typescript.md`
- `.trellis/spec/shared/timestamp.md`
- `.trellis/spec/shared/pnpm-electron-setup.md`
- `.trellis/spec/frontend/hooks.md`
- `.trellis/spec/frontend/css-design.md`
- `.trellis/spec/frontend/electron-browser-api-restrictions.md`
- `.trellis/spec/frontend/quality.md`
- `.trellis/spec/backend/type-safety.md`
- `.trellis/spec/backend/environment.md`
- `.trellis/spec/backend/quality.md`
- `.trellis/spec/guides/*.md`
- `.trellis/spec/big-question/*.md`

## Requirements

1. Document Starward reality, not idealized patterns.
2. Do not introduce Electron, React, TypeScript, Vite, Tailwind, Drizzle, better-sqlite3, or pnpm guidance unless explicitly marking it as obsolete template residue.
3. Prefer rewriting misleading files into Starward-specific .NET/WinUI/C# guidance.
4. If a file has no Starward equivalent, replace it with a short deprecation note and update the relevant index to avoid injection.
5. Preserve useful thinking-guide structure, but translate examples to Starward concepts where practical.
6. Run `python3 ./.trellis/scripts/task.py validate 04-28-clean-legacy-trellis-template-specs` after JSONL updates.

## Completion Criteria

- Remaining stale-template references are either removed or clearly marked obsolete.
- Relevant index files no longer recommend obsolete template files as active Starward guidance.
- `implement.jsonl` and `check.jsonl` validate successfully.
