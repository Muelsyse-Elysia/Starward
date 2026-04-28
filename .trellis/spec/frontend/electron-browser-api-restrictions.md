# Retired: Electron Browser API Restrictions

This file is intentionally retired.

Starward is not an Electron renderer application. It does not use Electron browser APIs, preload scripts, context isolation, `window.api`, or renderer-process browser API restrictions as implementation guidance.

For current WinUI user interaction guidance, read:

- `./components.md`
- `./state-management.md`
- `./quality.md`

Use WinUI dialogs, controls, commands, services, and existing page patterns instead of Electron/browser API alternatives.
