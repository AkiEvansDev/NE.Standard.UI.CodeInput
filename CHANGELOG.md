# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.17.1

### Fixed

- **Completion and heading popup list scroll shades:** switches `.ui-code-input__completions` and `.ui-code-input__heading-menu` to `.ui-popup-list-scroll` so scrollbars are hidden and scrolled top and bottom edges shade flush to the popup borders (including under `prefers-reduced-motion: reduce`).
