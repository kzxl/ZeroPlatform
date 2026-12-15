# Changelog

All notable changes to the `ZeroUI.*` package family are documented in this file.

`ZeroUI` is versioned independently from `ZeroPlatform`: the single source of truth is
`<VersionPrefix>` in `ZeroUI/Directory.Build.props`, and releases are published by pushing
a `ui-v<VersionPrefix>` tag. See `.project-rule.md` §Independent Versioning and
`../.project-rule.md` §2.

## Unreleased

### Added
- WinForms `ZTreeList`: `BeginUpdate`/`EndUpdate`, `FindNode`, clipboard TSV copy, CSV export, print preview, layout JSON round-trip.
- WinForms `ZPivotGrid`: `BeginUpdate`/`EndUpdate`, CSV export, field layout JSON.
- WinForms editors: `ZImageComboBoxEdit`, `ZMruEdit`, `ZPopupContainerEdit`, `ZMemoExEdit`, `ZCheckedListBox`.
- WinForms shell: `IUICommand`/`UICommand`, `ZBarManager`, `ZDocumentHost`, `ZRibbon.AddCommand`, `ZLayoutControl` layout JSON export/import.
- WinForms `ZPropertyGrid`: `ResetSelectedProperty`, expand/collapse all categories, `SetSearchFilter`.
- `ZSearchLookUpEdit` debounced async suggest helper.
- WinForms `ZScheduler.SaveLayoutToJson` for view/date snapshot.

### Changed
- Added `net10.0` / `net10.0-windows` target frameworks across Core, WinForms, WPF, tests, and demos; suppress WinForms `WFO1000` analyzer noise on .NET 10.
- Normalized WinForms control naming to canonical `Z*` prefix; `Zero*` / unprefixed aliases are obsolete shims that inherit `Z*` directly (`ZTreeNode`, `ZPivotGrid`, `ZPropertyGrid`, `ZListView`, `ZGridLookupEdit`, `ZWizard`/`ZWizardPage`, dock/nav shims, etc.).

- Add `ExportToPdfAsync` for WinForms `ZGrid` / `GridExporter` (headers + row text via Core `PdfSimpleWriter`).
- WinForms grid repository matrix: `RepositoryItemProgressBar`, `ButtonEdit`, `MemoEdit`, `ImageComboBox`, `Sparkline`, `HyperLinkEdit`, `TokenEdit`, `ColorEdit`.

- Expand the WinForms `ZGrid` `RepositoryItem*` matrix with ProgressBar, ButtonEdit, MemoEdit,
  ImageComboBox, Sparkline, HyperLinkEdit, TokenEdit, and ColorEdit repository items.
- WinForms `ZGrid`: attach `AsyncVirtualGridSource` / `ChunkLoaded` with coalesced row-range
  invalidation (Core `"..."` shimmer until chunks load).
- WinForms `ZGrid` AdvBanded incremental layout: `BandRowCount` multiplies logical record height
  (`GetRecordHeight`), table paint places cell text by `ZeroColumn.BandRow`/`BandRowSpan`, and
  hit-test uses record height with `GetBandRowAt` / `GetBandRowAtClientY`. Limitations: sequential
  column X (no per-band-row horizontal reflow), selection fill covers the full record, header/band
  chrome and Card/Tile views are unchanged.
- WinForms `ZGrid.ShowNewItemRow` with `NewItemRowAdding`/`NewItemRowAdded` events.
- WinForms `ZGrid` row preview via `PreviewFieldName` / `RowPreviewContent`.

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
- `ZeroUI.WinForms.Data` `ZGrid` now publishes an accessibility tree: the control reports as a
  table (a list in card/tile views) with a column-header strip and one row object per visual row,
  each row exposing named, bounded, selectable cells. Read-only and selected states are reported,
  and a writable cell accepts `Value` assignments through the bound source. Adds
  `VisibleColumnCount`, `IsGroupRow`, `GetCellText` and `GetRowText` for that purpose. `ZeroColumn` gained
  `AccessibleName` and `AccessibleDescription`, which the header, cell and group-row names honour, and the static
  `ZGrid.AccessibilityEnabled` switch falls back to the default control object for the whole process. MSAA change
  notifications are not pushed: .NET's WinForms does not expose the notification API publicly, so assistive
  technologies re-query the tree.
- `ZeroUI.WinForms.Data` `ZGrid` gained a two-level owner-draw layer: `RowStyle` and `CellStyle` recolour a row or
  a single cell and still let the grid paint it, while `CustomDrawCell`, `CustomDrawColumnHeader`,
  `CustomDrawGroupRow`, `CustomDrawFooterCell`, `CustomDrawCard` and `CustomDrawEmptySpace` take over a region's
  interior through `IZGridDrawTarget` and report `Handled`. Gridlines and borders stay with the grid, the event
  arguments are recycled per frame, and a grid with no handlers pays one null check per region.
- WinForms `ZGrid` applies `ConditionalRules` / `FormatRules` during paint via `FormatRuleEngine`
  and `CellStyleToken` (highlight, color-scale, data-bar) for visible cells only.
- `ZeroUI.WinForms.Data` `ZGrid` gained `BeginUpdate()`/`EndUpdate()`/`IsUpdating`. Inside a block the structure
  refresh from `ItemsSource` mutations, the scrollbar recalculation, the master-detail layout pass and every
  partial repaint are coalesced into one flush when the outermost `EndUpdate` exits; deferred repaint rectangles
  are unioned and promoted to a full repaint if the viewport moved meanwhile. Blocks nest, and surplus
  `EndUpdate()` calls are clamped instead of throwing.
- `ZeroUI.WinForms.Data` `ZGrid` separates targeted refresh from full rebuild: `RefreshCell`, `RefreshRow`,
  `RefreshHeader`, `RefreshColumnHeaders` and `RefreshCard` take data-source or view indices and repaint only the
  affected geometry, `GetVisualRowForModelRow` exposes the inverse of `GetModelRowIndex` for the current viewport,
  and new `RowCountChanged` / `DataSourceChanged` events report structural change without polling.
- WinForms `ZGrid` unbound columns: `ZeroColumn.IsUnbound` / `UnboundExpression` (`{FieldName}` placeholders)
  plus `CustomUnboundColumnData` and `GetModelCellDisplayText`.
- WinForms `ZGrid` overlay find panel: `ShowFindPanel`/`HideFindPanel`, `FindNext`/`FindPrevious`
  over visible cell text, and Ctrl+F to open the panel.
- WinForms `ZGrid` filter summary bar: `ShowFilterPanel` lists active auto-filter / column-filter
  criteria as chips with a `ClearFilters` action.
- `ZeroUI.WinForms.Data` `ZGrid.ShowEditForm(modelRow)` opens a modal form with text editors for each
  visible column (laid out with `ZLayoutControl`). OK writes through `IZeroEditableSource.SetCellValue`
  when available; otherwise raises `EditFormCommitted`. `CreateEditForm` / `CommitEditFormValues` support
  hosts and smoke tests that must not show the dialog.
- `ZeroUI.WinForms.Data` `ZGrid.ShowNewItemRow` reserves a top or bottom insert band, paints a
  clear add-row cue via `PaintNewItemRowIfEnabled`, and raises `NewItemRowAdding` /
  `NewItemRowCommitted` on click or Enter when no data row is focused.
- `ZeroUI.WinForms.Data` `ZGrid` row preview: set `PreviewFieldName` and/or handle
  `PreviewRowContent` to draw extra text under the focused/selected row (`PreviewRowExtraHeight`
  overlay band via `PaintRowPreviewIfEnabled`).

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
