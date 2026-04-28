# WinUI/XAML Styling Guidelines

> Starward frontend styling means WinUI 3 resources, XAML layout, controls, and code-behind conventions. It is not CSS, Tailwind, BEM, or browser DOM styling.

## Actual Scope

Use this guide when changing visual layout, XAML resources, reusable controls, or page-level UI styling under `src/Starward`.

## XAML Organization

- Keep page-specific layout in the page `.xaml` file.
- Keep reusable behavior in `UserControl`, `Control`, or existing helper classes when nearby code already follows that pattern.
- Prefer existing resource keys, styles, converters, and controls before adding new ones.
- Keep code-behind focused on lifecycle, events, and binding glue; avoid moving service/business logic into visual event handlers.

## Layout Rules

- Use WinUI layout panels intentionally: `Grid` for structured regions, `StackPanel` for simple flows, and `ItemsRepeater`/list controls where existing pages use them.
- Avoid hard-coded positioning unless the design explicitly needs it.
- Check resizing, localization, and text wrapping when changing row/column definitions.
- Keep alignment decisions in XAML rather than duplicating them in code-behind.

## Resources and Theme Values

- Prefer existing theme resources and app resources over ad-hoc colors.
- Add new resource keys only when the value is reused or represents a stable UI concept.
- Keep light/dark theme behavior in mind; do not hard-code colors that break one theme.
- Avoid introducing web-style design token systems unless the project already has an equivalent XAML resource pattern.

## Reusable Controls

When creating or modifying reusable controls:

- Use `DependencyProperty.Register` for bindable public properties.
- Keep dependency property names and default values explicit.
- Follow existing controls under `src/Starward/Controls`.
- Document non-obvious visual behavior in comments only when the reason is not clear from XAML.

## Interaction and Accessibility

- Use WinUI controls that already provide keyboard and accessibility behavior when possible.
- Preserve focus behavior when replacing controls or dialogs.
- Keep loading and disabled states visible to users.
- Do not block the UI thread with synchronous long-running work.

## Quick Reference

| Need | Starward Guidance |
| --- | --- |
| Page layout | XAML panels and resources |
| Reusable visual element | `UserControl`/control + dependency properties |
| Theme value | Existing WinUI/app resource first |
| State-driven UI | Bind to observable C# properties |
| Browser CSS pattern | Treat as obsolete template residue |

## Real Reference Files

- `src/Starward/Controls/ColorfulTextBlock.xaml.cs`
- `src/Starward/Features/ViewHost/MainWindow.xaml.cs`
- `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs`
- `src/Starward/Features/Setting/AdvancedSetting.xaml.cs`
