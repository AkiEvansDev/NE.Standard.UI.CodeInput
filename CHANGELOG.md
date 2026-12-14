# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.20.2

### Changed

- **Deferred off-screen syntax highlighting (`CodeEditorSurface`, `CodeEditorCarets`):** skips initial tokenization and highlighted line DOM construction for `CodeInputComponent` instances mounted inside hidden tab panels (`[hidden]`), closed `<details>` sections (`details:not([open])`), or `display: none` containers, flushing automatically via `ResizeObserver` when revealed (or synchronously on demand when lines or tokens are queried).
- Built on the framework's 2.20.2 release.
