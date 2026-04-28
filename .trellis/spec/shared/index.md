# Shared Development Guidelines

> Repository-wide guidelines for Starward's C#/.NET/WinUI codebase.

These guidelines apply across `src/Starward`, `src/Starward.Core`, `src/Starward.RPC`, setup projects, and supporting libraries. They intentionally document current repository practice rather than an external template.

## Documentation Files

| File | Description | When to Read |
| --- | --- | --- |
| [code-quality.md](./code-quality.md) | C# code quality and reality-based exceptions | Always |
| [typescript.md](./typescript.md) | C#/.NET type conventions despite legacy filename | Type-related decisions |
| [timestamp.md](./timestamp.md) | Date/time handling across C#, SQLite, and APIs | Date/time handling |
| [git-conventions.md](./git-conventions.md) | Git commit and branch conventions | Before committing |

## Quick Navigation

| Task | File |
| --- | --- |
| Understand accepted nullability exceptions | [code-quality.md](./code-quality.md) |
| Work with generated MVVM code | [typescript.md](./typescript.md) |
| Decide whether to log or silently fallback | [code-quality.md](./code-quality.md) |
| Handle timestamps | [timestamp.md](./timestamp.md) |

## Core Rules

| Rule | Notes |
| --- | --- |
| Follow existing C# naming and file organization | Do not introduce JS/TS naming conventions |
| Treat `.editorconfig` suppressions as project reality | Examples include relaxed diagnostics around MVVM/source-generated patterns |
| Do not blanket-ban `!` | `GetService<T>()!`, `GetLogger<T>()!`, and XAML lifecycle `null!` patterns are present |
| Do not blanket-ban empty `catch` | Some compatibility/fallback paths intentionally ignore non-critical failures |
| Prefer real examples over generic best practices | Reference source files in `src/Starward` when changing conventions |

## Before Finishing Work

- Build or run the closest available .NET validation command when practical.
- For documentation-only changes, validate links/paths and Trellis JSONL context files.
- Do not add Electron, React, TypeScript, Vite, Drizzle, or npm-specific rules unless working on a real file that uses those tools.
