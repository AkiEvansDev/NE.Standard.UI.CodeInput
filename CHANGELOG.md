# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.22.4

### Fixed

- Deferred initial syntax-token DOM construction in `CodeEditorSurface` and code-fence highlighting in `MarkdownDisplayEngine` past running ancestor height transitions to reduce expander layout churn while keeping plain text and target height visible.
- Aligned icon-only header action sizing in `CodeInputComponent` with the framework's square sizing and description checks.

### Changed

- Built on the framework's 2.22.4 release.
