# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.19.0

- **Filled card-cornered container with integrated `TitlePlacement.Inside` header band by default:** switches `CodeInputComponent`'s default `Appearance` to `UIInputAppearance.Filled` (`1 px` border, `12 px` `--ui-radius-card` corners) and default `TitlePlacement` to `UIInputTitlePlacement.Inside` (rendering the title, badge, search/expand buttons and header actions inside an integrated top header band with `1 px` divider, while `SetTitlePlacement(UIInputTitlePlacement.Top)` moves the caption row above the box), built on the framework's 2.19.0 release.
