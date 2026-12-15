# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.20.3

### Changed

- Deferred `MarkdownDisplayEngine` Markdown parsing and fenced code block syntax highlighting for off-screen displays (`[hidden]`, `details:not([open])`, or unlaid-out `content-visibility` subtrees) until `observeSize` sees the root laid out.
- Built on the framework's 2.20.3 release.
