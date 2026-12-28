# Manual tests in game

The [unit tests](../Source/BigColumn.Tests) check the search for a column. These tests check that it reaches the game.

Run them before a release, and after an update of RimWorld. Write the results in [test-results.md](test-results.md).

## Setup

- Use a test colony: these tests collapse roof. Launching the game with the `-quicktest` argument starts one directly.
- Turn development mode on, and keep the debug log open (the bug icon): nothing may log an error.
- Use god mode to build at once, and the debug actions to make and remove roof.
- For tests 1 to 6, prepare a roof of 30 by 30 tiles on open ground, with a wall in one corner and a column in the middle. Add temporary columns while you build it.

## Tests

1. **Vanilla distance.** The setting is at 6. Remove the temporary columns: the roof more than 6 tiles from the column and from the wall collapses, as without the mod. The ring of the column shows 6 tiles.
2. **Longer distance.** Set 10 tiles, and select the column: its ring shows 10 tiles. Remove the temporary columns: the roof stays up to 10 tiles from the column, and collapses further away.
3. **Building roof.** With 10 tiles, plan a roof area next to the roof of test 2: colonists build it up to 10 tiles from the column, and no further.
4. **Column removed.** With 10 tiles, deconstruct the column: all the roof it supported collapses, also between 6 and 10 tiles.
5. **Wall instead of a column.** With 10 tiles, replace the column with a wall before removing the temporary columns: the roof more than 6 tiles from it collapses.
6. **Column damaged.** With 10 tiles, destroy the column with the debug tools: same result as test 4.
7. **Overhead mountain.** With 10 tiles, mine a large room under overhead mountain, around one column: nothing collapses up to 10 tiles from it.
8. **Lower distance.** After test 7, set 6 tiles: nothing collapses at once. Mine rock at the edge of the room: the overhead mountain near it that is too far from a support collapses.
9. **Setting kept.** Set 10 tiles and restart the game: the setting and the ring are still at 10 tiles.
10. **Gravship.** With Odyssey and 12 tiles, launch a gravship from a map with a large roofed room supported by columns: the game does not freeze noticeably longer than at 6 tiles, and the roof of the room stays.
11. **Very long distance.** The settings show a warning from 13 tiles, and not at 12. With 64 tiles, the ring of a column is drawn. In a room larger than that, with two columns, deconstruct one: the game does not freeze for more than a few seconds, and only the roof too far from the other column collapses.
