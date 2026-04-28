# Git Conventions

> Git commit message format and branch naming conventions for Starward.

## Commit Message Format

```text
type(scope): description

[optional body]

[optional footer]
```

## Types

| Type | Description |
| --- | --- |
| `feat` | New feature |
| `fix` | Bug fix |
| `docs` | Documentation only |
| `refactor` | Code change that neither fixes a bug nor adds a feature |
| `test` | Adding or updating tests |
| `chore` | Build process, dependencies, or tooling |
| `style` | Formatting only |
| `perf` | Performance improvement |

## Scopes

Use scopes that match Starward domains and projects.

| Scope | Description |
| --- | --- |
| `ui` | WinUI/XAML UI |
| `launcher` | Game launcher features |
| `settings` | Settings and configuration UI/services |
| `db` | SQLite/Dapper schema or persistence |
| `rpc` | gRPC sidecar and named-pipe behavior |
| `config` | AppConfig, registry, portable/removable storage |
| `logging` | Serilog or diagnostics |
| `setup` | Installer/setup projects |
| `spec` | Trellis/spec documentation |

## Examples

```text
feat(launcher): add launch option validation
fix(db): preserve migration order for settings table
docs(spec): retire obsolete template guidance
refactor(config): clarify portable path resolution
test(rpc): cover named pipe startup failure
```

## Branch Naming

```text
type/short-description
```

Examples:

```text
feat/launcher-validation
fix/db-migration-order
docs/spec-cleanup
refactor/config-paths
```

## Commit Best Practices

- Keep commits atomic: one logical change per commit.
- Use the body to explain why, not just what changed.
- Avoid mixing unrelated UI, database, and documentation changes.
- Do not commit generated build output.

## Pre-Commit Checklist

Before committing when applicable:

- [ ] Affected .NET project or solution builds.
- [ ] Relevant tests pass when present.
- [ ] Trellis validation passes for spec/context changes.
- [ ] Documentation matches the implemented behavior.
- [ ] Commit message follows the format above.
- [ ] Changes are atomic.

## Pull Request Guidelines

### Title Format

Use the same style as commit messages:

```text
type(scope): description
```

### Description Template

```markdown
## Summary

Brief description of changes.

## Changes

- Added X
- Fixed Y
- Refactored Z

## Testing

- [ ] Build/test command run
- [ ] Manual testing done if UI or runtime behavior changed
```

## Summary

| Convention | Format | Example |
| --- | --- | --- |
| Commit message | `type(scope): description` | `fix(config): preserve portable cache path` |
| Branch name | `type/description` | `docs/spec-cleanup` |
| PR title | Same as commit | `docs(spec): retire obsolete template guidance` |
