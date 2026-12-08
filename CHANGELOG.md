# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.17.2

### Added

- **Opt-in caption-line search toggle (`ShowSearchButton`):** adds `SetShowSearchButton(bool = true)` on `CodeInputComponent` and `UIExpandedCodeInputBuilder` (`default: false`), rendering a compact `20 px` `.ui-code-input__search-toggle` button on the `16 px` header action line before the `⤢` expand trigger in place of the removed floating mobile corner search button.

### Fixed

- **Pre-mount WebSocket value patches and phone Markdown heading sheet:** attaches the editor immediately in `addValueChangeHandler` when a live value patch arrives before `MutationObserver` mount, reports `WebClipReach.Glyph` when header actions or triggers are present, and opens the Markdown format-bar heading levels list as a bottom sheet on phones.
