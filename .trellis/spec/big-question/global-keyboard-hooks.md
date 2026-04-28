# Windows Global Keyboard Hook Notes

> **Severity**: P2 - Global input handling can conflict with focused UI, system shortcuts, or security restrictions.

This file is retained only as Starward-specific Windows input guidance. It is not Electron or browser hotkey guidance.

## When This Matters

Use this note when changing code that handles process-wide or system-wide keyboard input, hotkeys, or push-to-talk style behavior.

## Guidance

- Prefer scoped WinUI input handling when page-local behavior is enough.
- Use global hooks/hotkeys only when the feature truly needs input outside the focused control/window.
- Check conflicts with text boxes, game launch flows, and existing app shortcuts.
- Clean up registrations on unload/shutdown.
- Treat permission/API failure as non-fatal unless the feature cannot operate without it.
- Log registration failures and active shortcut configuration.

## Review Checklist

- [ ] Is global input required, or would page/window-level handling work?
- [ ] Are registrations paired with cleanup?
- [ ] Are key-down/key-up/repeat semantics understood?
- [ ] Does the feature avoid breaking normal text input?
- [ ] Is there a user-configurable fallback if a key is unavailable?

## Related Specs

- `../frontend/components.md`
- `../frontend/quality.md`
- `../guides/cross-layer-thinking-guide.md`
