# Retired: Electron IPC Handler Registration

This file is intentionally retired.

Starward does not use Electron IPC, preload scripts, renderer APIs, or JavaScript handler registration. Starward uses C# services, WinUI UI code, and an ASP.NET Core gRPC sidecar over Windows named pipes where cross-process behavior is needed.

For current guidance, read:

- `../backend/directory-structure.md`
- `../backend/logging.md`
- `../backend/quality.md`
- `../guides/cross-layer-thinking-guide.md`

Historical Electron IPC content should be treated only as obsolete template residue.
