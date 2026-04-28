# WinUI Visual vs Mathematical Centering

> **Severity**: P2 - UI appears visually misaligned even when layout math is correct.

## Problem

Content that is mathematically centered inside the remaining layout area can appear too low or off-center when the page has a header, command area, navigation region, or other visual weight above it.

This is common for:

- Empty states.
- Loading indicators.
- First-run prompts.
- Dialog-like content inside a page.

## Starward Context

Starward uses WinUI/XAML layout containers, not web flexbox. The same visual issue can still occur with `Grid`, `StackPanel`, alignment properties, and nested page layouts.

## Root Cause

Users perceive balance relative to the visible page, not only the child container. If the top of the page has a title/header/actions area, centering inside the remaining content area may feel too low.

## Guidance

- Prefer clear XAML layout first: `Grid` rows for header/content, alignment in the content region.
- If a centered empty/loading state feels low, apply a small visual offset in the local layout.
- Avoid fragile height calculations tied to one window size.
- Check multiple window sizes and text scaling if the layout is user-facing.
- Keep offsets local to the visual scenario; do not turn subjective tuning into global layout rules.

## XAML-Oriented Approaches

Possible approaches, depending on existing page style:

- Add top/bottom padding to visually balance the content region.
- Use a `Grid` with a spacer row when the page already uses structured rows.
- Apply a local `Margin` to the centered element.
- Split header and content into clearer containers when the current layout is hard to reason about.

## Review Checklist

- [ ] Does the content look balanced with the real page header/actions present?
- [ ] Does it still look acceptable after window resize?
- [ ] Does text wrapping/localization change the perceived center?
- [ ] Does the change preserve keyboard/focus behavior?
- [ ] Is the offset local and understandable from the XAML?

## Related Specs

- `../frontend/css-design.md`
- `../frontend/components.md`
- `../frontend/quality.md`
