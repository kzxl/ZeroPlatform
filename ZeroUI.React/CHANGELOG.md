# Changelog

All notable changes to `@zeroui/react` (`ZeroUI.React`) are documented in this file.

`@zeroui/react` is versioned independently via `version` in `package.json` and released
by pushing a `ui-react-v<version>` tag.

## Unreleased

- Added 21 Wave 2 semantic theme tokens to `ZeroThemePalette`, `darkTheme`, and `lightTheme`
  (`bgInput`, `bgActive`, `bgDisabled`, `borderSubtle`, `borderFocus`, `secondaryAccent`, `info`,
  `onPrimary`, `onSuccess`, `onWarning`, `onDanger`, `onInfo`, `surfaceElevated`, `focusRing`,
  `divider`, `overlayBackdrop`, `selectionBackground`, `selectionForeground`, `scrollThumb`,
  `scrollThumbHover`, `scrollTrack`) matching `ZeroUI.Core.Theme.ZeroTokens`. The new interface
  members are optional, so existing custom palettes remain source-compatible.
- Added matching `--zero-*` CSS custom properties to both dark and light blocks in `theme.css`.
  ARGB overlay colors from `ZeroUI.Core` are expressed in CSS `#RRGGBBAA` order.
- Pointed `repository` metadata at the `ZeroPlatform` monorepo (`directory: ZeroUI.React`).
- Added `typecheck` (`tsc --noEmit`) and `pack:check` (`npm pack --dry-run`) scripts.

## 1.0.1 — 2026-12-14

- Baseline npm package version tracked under `ZeroPlatform` scoped release governance.
