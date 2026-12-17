# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.22.1

### Fixed

- Fixed phantom vertical scrolling on `CodeInputComponent` by including top and bottom field border widths in `.ui-code-input`'s `height` calculation and pinning `.ui-code-input__carets-probe`, `.ui-code-input__completions-anchor`, and `.ui-code-input__format-anchor` to `top: 0; left: 0` so static placement below `<pre>` no longer inflates `scrollHeight`.

### Changed

- Built on the framework's 2.22.1 release.
