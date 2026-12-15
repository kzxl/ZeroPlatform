# Changelog

All notable changes to the `ZeroUI.*` package family are documented in this file.

`ZeroUI` is versioned independently from `ZeroPlatform`: the single source of truth is
`<VersionPrefix>` in `ZeroUI/Directory.Build.props`, and releases are published by pushing
a `ui-v<VersionPrefix>` tag. See `.project-rule.md` §Independent Versioning and
`../.project-rule.md` §2.

## Unreleased

- `ZeroUI.Core`, `ZeroUI.Core.Adapters`, `ZeroUI.Historian.Sqlite`, both metapackages and all
  16 framework cluster packages (8 per framework) now take their version from
  `ZeroUI/Directory.Build.props` instead of the root `PlatformVersion`. Override for ad-hoc packs
  with `-p:UiVersion=X.Y.Z`.
- Move the optional heavy adapters (`SignalProcessingAdapter`, `ChartGeometryAdapter`,
  `DurableAuditLogger`) out of `ZeroUI.Core` into the new `ZeroUI.Core.Adapters` package, so UI
  consumers no longer transitively pull `ZeroSignal.Core`, `ZeroAudio.Core`, `ZeroGeometry.Core`
  or `ZeroStorage.Core`. Namespaces stay `ZeroUI.Core.*`, so no call-site changes are required.
- Move `D3DNative`, `ZeroD3D11Bridge` and `ZD3DCanvas` (`ZeroUI.Wpf.Rendering`) from
  `ZeroUI.Wpf.Common` to `ZeroUI.Wpf.Industrial`.
- Remove the obsolete `Editors -> Media` forwarding shims from `ZeroUI.WinForms.Editors` and
  `ZeroUI.Wpf.Editors`; reference `ZeroUI.*.Media` directly.
- Prune unused `ZeroGraphics.*` and cross-subsystem project references from `ZeroUI.*.Media`,
  `Charts`, `Data`, `Documents`, `Editors` and `ZeroUI.WinForms.Common`.
- Modernize `ZAiChatBox`: rounded bubbles, table clipboard copy, revised composer button.
- Add `HoverRow` to `ZGridCard` and `GetItemIndexAt` to `ZDescriptions`.
- `ZOcrRoiDialog`: default to Standard English, add `ZOcrRoiDialogStrings` localization reload,
  flow-layout toolbar without overlap or text clipping, and keyboard shortcuts.
- Add a bindable data surface to both `ZGrid` controls: `ItemsSource` plus `AutoGenerateColumns`,
  and a public `RefreshData()`. Sources implementing `INotifyCollectionChanged` or `IBindingList`
  refresh rows in place; the active grouping, sort, viewport offset and selection survive the
  mutation, and a refresh requested during an in-flight async sort is replayed when that sort
  lands. Non-`IList` enumerables (LINQ projections) are mirrored into a typed `List<T>` and
  re-evaluated on refresh. `SetDataSource` overloads keep their previous behavior.
- `ZeroUI.WinForms.Data` `ZGrid` gained `BeginUpdate()`/`EndUpdate()`/`IsUpdating`. Inside a block the structure
  refresh from `ItemsSource` mutations, the scrollbar recalculation, the master-detail layout pass and every
  partial repaint are coalesced into one flush when the outermost `EndUpdate` exits; deferred repaint rectangles
  are unioned and promoted to a full repaint if the viewport moved meanwhile. Blocks nest, and surplus
  `EndUpdate()` calls are clamped instead of throwing.

### Deprecated
- No new deprecations. The existing `Z*` renaming shims keep their removal target of `4.0.0`
  (see `README.md` §Canonical `Z*` Control Naming Standard).

## 3.0.0 — 2026-10-27

- Aligned the Tier 5 package family with the `ZeroPlatform` 3.x line: `ZeroUI.Core`,
  `ZeroUI.WinForms` and `ZeroUI.Wpf` published at 3.0.0, on top of Tier 0/1 primitives 3.0.0.
- **Known defect:** the release published only `ZeroUI.Core` and the two metapackages. The 14
  cluster packages (`ZeroUI.{WinForms,Wpf}.{Common,Editors,Data,Charts,Industrial,Media,Documents}`)
  stayed at 1.16.2 while the 3.0.0 metapackage `.nuspec` files require 3.0.0, so
  `Install-Package ZeroUI.WinForms` / `ZeroUI.Wpf` at 3.0.0 cannot restore. The next `ui-v*`
  release publishes every `ZeroUI.*` package at one lockstep version, which repairs the chain.
- `ZeroUI.Core.Adapters` was not published (it exists only in this repository).

## 1.16.2 — 2026-10-05

- Markdown parser loop resilience in `ZAiChatBox`, `WaitOverlay` z-order and STA context safety,
  1:1 ROI screen-coordinate mapping in `ZOcrViewer`. Full history is in
  [`README.md`](README.md) §Release History.
