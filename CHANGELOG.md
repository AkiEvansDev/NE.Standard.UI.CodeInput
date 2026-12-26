# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 4.0.0

### Breaking Changes

- Replaced `CodeInputComponent.ShowSearchButton` and `ExpandedShowSearchButton` with `SearchButtonVisibility` and `UIExpandedCodeInputBuilder.SetSearchButtonVisibility(...)` (rebased onto `UIExpandedFieldBuilderBase<UIExpandedCodeInputBuilder>`).
- Extracted shared Markdown styling (`SetMarkStyle`, `AddSpanStyle`, `AddTokenStyle`) into `IMarkdownStyledComponent` and `MarkdownStyledComponentExtensions`, and moved inline rename extensions (`OnRename*`, `Editable`) onto the framework's shared `RenamableComponentExtensions`.
- Updated `InsertImageEffect` to `[UIClientEffect]` and migrated the browser client plugin to framework `ContractVersion = 5` and aligned Less tokens.

### Added

- Added `OnImageUploadLiteral` on `CodeInputComponentExtensions` and `ITooltipComponent` / `IAccessibleNameComponent` support on `MarkdownDisplayComponent`.

### Changed

- Built on the framework's 4.0.0 release.

### Fixed

- Fixed pre-attach property patch handling in the code editor client and hardened observer and stylesheet guards.
