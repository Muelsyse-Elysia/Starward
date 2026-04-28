# Windows Hardware/Input Integration Notes

> **Severity**: P2 - Hardware input assumptions can break normal keyboard or controller behavior.

This file is retained only as a Starward-specific caution. It is not browser, Electron, or web input guidance.

## When This Matters

Use this note only when a Starward task touches Windows hardware/input behavior such as:

- Global hotkeys.
- Keyboard-like HID devices.
- Controller/remote input.
- Windows message handling.
- Interaction with focused WinUI controls.

## Guidance

- Verify the exact Windows API or library used by existing Starward code before adding new input handling.
- Do not assume a Bluetooth/HID remote behaves like a normal keyboard in all contexts.
- Check focus, key repeat, key-up/key-down behavior, and conflicts with text input controls.
- Provide a user-facing fallback or configuration option when input devices vary.
- Log enough diagnostic information to distinguish device detection from action handling.

## Review Checklist

- [ ] Does this run only when the relevant feature/page is active?
- [ ] Does it avoid interfering with normal typing?
- [ ] Are subscriptions/hooks cleaned up on unload or shutdown?
- [ ] Is the behavior tested with the actual device class if available?
- [ ] Is failure non-fatal when the device is absent?

## Related Specs

- `../frontend/quality.md`
- `../guides/cross-layer-thinking-guide.md`
