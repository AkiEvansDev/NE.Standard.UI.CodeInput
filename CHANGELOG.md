# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.20.1

### Fixed

- **Editor top padding beneath the integrated inside header band (`.ui-code-input.ui-input--title-inside`):** removes the redundant editor top padding (`--ui-code-padding-top: 0px`) across `.ui-code-input__highlight`, `.ui-code-input__text`, and row-based `.ui-code-input__field` height when the integrated in-box header band is shown, keeping only the header band's natural bottom clearance (`8 px` below the title, `4 px` below the `24 px` action buttons) while preserving `8 px` top padding on untitled, `TitlePlacement.Top`, and expanded modal editors.

### Changed

- Built on the framework's 2.20.1 release.
