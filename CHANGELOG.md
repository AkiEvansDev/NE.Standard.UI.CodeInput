# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.17.3

### Added

- **Adaptive search toggle visibility (`UICodeSearchButtonVisibility`):** adds `UICodeSearchButtonVisibility` (`Hidden`, `Touch`, `Always`) and `SetShowSearchButton(UICodeSearchButtonVisibility)` on `CodeInputComponent` and `UIExpandedCodeInputBuilder`, making `SetShowSearchButton()` / `SetShowSearchButton(true)` (`Touch`) show the caption-line find toggle only on touch and hoverless devices (`@media (hover: none), (pointer: coarse)`) while collapsing untitled search-only `.ui-input__header-row` headers on desktop.

### Fixed

- **Inline hidden toggle state and caption vs. modal toggle sizing:** hides `.ui-code-input__search-toggle[hidden]` when search toggle visibility is enabled only for the expanded modal dialog, sizes the inline caption-row toggle to `16 × 16 px` (`14 px` glyph) flush with the field's right edge and `2 px` above its top border, and restores `24 × 24 px` (`16 px` glyph) sizing inside `.ui-field-expand-dialog__actions`.
