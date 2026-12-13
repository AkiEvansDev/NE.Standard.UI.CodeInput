# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.19.2

### Added

- **Opt-in scroll-edge ground shading (`CodeInputComponent.ScrollFade` / `SetScrollFade` / `ExpandedScrollFade`):** adds pure-CSS `scroll-timeline` edge fades (`data-ui-code-scroll-fade`) painted over `--ui-code-ground` inside `.ui-code-input__scroller` without `mask-image` compositing (preserving ClearType subpixel antialiasing), automatically suppressing the bottom fade when the status bar is visible and horizontal fades when lines wrap or fit without horizontal overflow, with independent modal dialog override via `SetExpandable(expand => expand.SetScrollFade(...))`.

### Changed

- Built on the framework's 2.19.2 release.
