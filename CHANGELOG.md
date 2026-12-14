# Changelog — CodeInput

Each section below becomes the GitHub release body for that tag (`v<version>` in `NE.Standard.UI.CodeInput`) and is removed from this file after the release is cut.

## 2.20.0

### Added

- Inline header title editing on `CodeInputComponent` (`IRenamableItemsComponent`, `IRenamableComponent`, `SetRenamable`, `BindRenamedTitle`, `OnRename*`, `.Editable(...)`, `RenameItemEffect`, and a right-aligned pencil button in `[Rename] [HeaderAction] | [Search] [Expand]` both inline and inside the `SetExpandable` modal dialog, independent of `IsReadOnly`), alongside `24 px` compact sizing, colored icon/title hover feedback, and a vertical hairline divider between edit/custom actions and system controls in `SetHeaderAction` / `SetHeaderActions`.

### Changed

- Built on the framework's 2.20.0 release.
