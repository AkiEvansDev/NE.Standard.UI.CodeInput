# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.22.2

### Added

- Implemented `ICopyableInputComponent` (`SetCopyable(copyable: true, showNotification: true)`) on `CodeInputComponent` with the localized `"Copied."` toast by default.

### Fixed

- Enabled Find (`Ctrl+F`) on read-only `CodeInputComponent` editors while keeping Replace disabled, kept inside headers single-line with ellipsis truncation, and reserved overlay scrollbar clearance in lockstep across field height, code layers, floating actions, and search.

### Changed

- Updated npm client toolchain and built on the framework's 2.22.2 release.
