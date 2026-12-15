# MAZ Mass Assign Zone - RimWorld 1.7 Fix

Continued RimWorld 1.7 edition of [MAZ Mass Assign Zone](https://steamcommunity.com/sharedfiles/filedetails/?id=2853717952), originally by wazz/carp and based on Fluffy's Animal Tab mass-assignment design.

## Shortcut behavior

- The listed-pawns shortcut updates pawns in the current table. Defaults to `Shift + left-click`.
- The all-pawns shortcut updates player-controlled pawns on the current map. Defaults to `Alt + left-click`.
- Configure both shortcuts separately with one to three modifiers from Shift, Ctrl, and Alt. Left-click is fixed, duplicate modifiers are impossible, and the two combinations cannot be identical.
- If a hand-edited configuration creates a conflict, the safer listed-pawns action takes priority.

## Per-pawn area locks (local build 1.9.3)

Click the lock on the right of a pawn's allowed-area row to protect it from both shortcuts, the vanilla header action, and drag painting. Direct clicks still work. Locks persist in saved games. The playable files in this repository are version 1.9.1.

## RimWorld 1.7 changes

- Rebuilt for the RimWorld 1.7 .NET runtime.
- Replaced the old IL transpiler with explicit Harmony patches.
- Skips pawns that do not support allowed-area assignments.
- Adds English and Simplified Chinese settings and dynamic shortcut tooltips.

Requires Harmony. Enable only one MAZ Mass Assign Zone edition at a time.

## 中文说明

这是 MAZ Mass Assign Zone 的 RimWorld 1.7 续作修复版，原作者为 wazz/carp，批量分配设计基于 Fluffy 的 Animal Tab。

- 当前列表快捷键修改当前角色列表中的单位，默认为 `Shift + 左键`。
- 所有单位快捷键修改当前地图上由玩家控制的单位，默认为 `Alt + 左键`。
- 两个快捷键可以分别从 Shift、Ctrl、Alt 选择一至三个修饰键。左键固定，不会出现重复修饰键，并且两个组合不能完全相同。
- 若手动修改配置造成冲突，将优先执行更安全的当前列表操作。

### 逐单位活动区域锁（本地开发版 1.9.3）

点击单位活动区域右侧的锁，可让两种快捷键、原版表头批量操作和跨行拖动改区跳过该单位。仍可直接点击该单位的区域来修改，锁定状态会写入存档。本仓库随附的可玩文件为 1.9.1。

## RimWorld 1.7 更改

- 针对 RimWorld 1.7 的 .NET 运行时重新构建。
- 使用明确的 Harmony 补丁替代旧版 IL transpiler。
- 跳过不支持允许区域设置的单位。
- 新增英文、简体中文设置界面以及动态快捷键提示。

需要 Harmony。请勿同时启用多个 MAZ Mass Assign Zone 版本。
