# Game internals

How the parts of RimWorld that this mod relies on behave, in our own words; no game code is copied. Checked against RimWorld 1.7.5041, December 2026. Check it again after an update of the game: [CONTRIBUTING.md](../CONTRIBUTING.md#reading-the-games-code) says how.

## Roof holders

A building supports the roof when its def has `holdsRoof`. In the game and its DLCs, these are:

- walls, natural rock, gravship hulls and a few large objects, which are impassable;
- doors, including animal flaps, vac barriers and ancient blast doors, which all derive from `Building_Door`;
- the ground spawners, where a pit gate, a pit burrow or a fleshmass heart is about to appear. They are not impassable, so the mod excludes them by their class;
- the column, the only one left.

## Support of a cell

`RoofCollapseUtility.WithinRangeOfRoofHolder` decides whether a cell is supported. It walks from the cell through roofed cells, without diagonal steps, and stops when it is next to a roof holder. The path and the roof holder must be within 6.9 tiles of the cell. The cell itself does not need a roof.

With `assumeNonNoRoofCellsAreRoofed`, a cell without roof also counts as roofed, unless the player wants no roof there. The game uses it to plan the roof of a new room.

The game calls this method to collapse roof, to plan and build roof, and when it generates a map. With a longer distance, roof near the columns of ruins can therefore also stay up on a new map.

`FloodFiller` calls cannot be nested: the mod uses its own search.

## Removal of a roof holder

When a roof holder leaves the map, `Building.DeSpawn` calls `RoofCollapseCellsFinder.Notify_RoofHolderDespawned`, unless another building replaces it. While a game is being played, this checks the roofed cells within 6.9 tiles of its position, and marks to collapse those that are not supported and whose roof can collapse. Roof left without any link to a roof holder is then marked too, whatever the distance.

Beyond 6.9 tiles, only a column can have supported the roof, so the mod only checks further when a column is removed.

The same check, `ProcessRoofHolderDespawned`, also runs once for each roofed cell of the map without a roof holder, when a gravship leaves and on some generated maps. Each cell is then checked up to 145 times. The mod does not check further there: every roofed cell is already covered.

## Ring

The game draws a ring around a selected building, or one about to be placed, from `specialDisplayRadius` in its def: 6.9 for the column. The mod changes this value to match the setting. The game cannot draw a ring of 80 tiles or more: it logs an error instead.
