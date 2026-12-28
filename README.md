# RimWorld Big Column

Columns can support the roof further away. Their size does not change.

In the vanilla game, a column supports the roof up to 6 tiles away. This mod lets you raise this distance up to 64 tiles, for every roof, including overhead mountain and thin rock roof. Nothing changes until you raise it.

## Compatibility

Big Column targets RimWorld 1.7 and needs [Harmony](https://github.com/pardeike/HarmonyRimWorld).

| Mod | Problem |
|---|---|
| Roof Support Control | Not compatible: it replaces the same check of the game. Use only one of them. |
| [Smarter Deconstruction and Mining](https://steamcommunity.com/sharedfiles/filedetails/?id=3261302741), and other mods that only expect the vanilla distance | They can cancel mining orders that are safe thanks to a column further away. When a column is deconstructed, they can also miss that roof more than 6 tiles away will collapse. |

## Installation

1. Install [Harmony](https://github.com/pardeike/HarmonyRimWorld).
2. Download the zip from the [releases](https://github.com/guillaume-gc/rimworld-big-column/releases), and unzip it.
3. Copy the `BigColumn` folder into the game's `Mods` folder. To update the mod, delete the old folder first.
4. Enable Harmony, then Big Column, in the mod list.

If the game was running, restart it.

## Behaviour

The distance is in Options > Mod options > Big Column: from 6 tiles, the default, to 64. At 6 tiles, everything works as in the vanilla game.

Above 12 tiles, the settings show a warning: removing a column can freeze the game for a moment, a lot of roof can collapse at once, and mods that predict collapses may not look that far.

- Only columns support the roof further away. Walls, doors and rock keep their vanilla distance.
- The other rules do not change: the roof must be continuous between the column and the place it supports.
- Colonists can also build roof up to this distance.
- When a column is removed, the roof that only this column supported collapses, over the whole distance.
- The ring shown when a column is selected or placed follows the setting.

Columns of other mods count too, if they support the roof and do not block the way. Their ring only follows the setting if it showed the vanilla distance.

### Before lowering the distance or removing the mod

Add columns first, where the roof needs them. The settings show a warning while you lower the distance.

Roof that is now too far from a support stays up at first, but the game checks it again when a support near it is removed, for example when a wall is deconstructed or rock is mined. It can then collapse, and overhead mountain kills what is under it.

## Use of AI

This mod was written with an AI assistant. It has not been tested in game yet: see the [tests to run](Docs/test-results.md).

## License

[MIT](LICENSE)

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
