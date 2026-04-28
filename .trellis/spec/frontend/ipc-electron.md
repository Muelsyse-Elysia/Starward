# Retired: Electron IPC Guidelines

This file is intentionally retired.

Starward does not use Electron IPC, preload scripts, renderer APIs, `window.api`, or browser context isolation as implementation guidance. Starward UI is WinUI/XAML/C#, and cross-process behavior is implemented through C# services and the ASP.NET Core gRPC sidecar over Windows named pipes where needed.

For current guidance, read:

- `./components.md`
- `./state-management.md`
- `../backend/directory-structure.md`
- `../guides/cross-layer-thinking-guide.md`

Historical Electron IPC content in this file should be treated only as obsolete template residue.
