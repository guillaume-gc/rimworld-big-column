# Manual tests in game

The [unit tests](../Source/BigColumn.Tests) check the search for a column. These tests check that it reaches the game, and that the game behaves as [game-internals.md](game-internals.md) says.

Run them before a release, and after an update of RimWorld. Write the results in [test-results.md](test-results.md).

## Setup

- Use a test colony: the test tools change the colonists, and delete everything in the center of the map, including the buildings and items of the colony. Launching the game with the `-quicktest` argument starts one directly.
- Turn development mode on, and keep the debug log open (the bug icon): nothing may log an error.
- No other mod than Harmony is needed. Smarter Deconstruction and Mining is optional: it only adds tests 7 to 9, and the others give the same result with it. Use a version that takes the distance of the game into account, such as [this fork](https://github.com/guillaume-gc/SmarterDeconstructionAndMining/tree/use-game-roof-support-check), with its default settings. With another version, tests 6 to 9 fail.
- Open the test tools with the button in Options > Mod options > Big Column. The button is only shown in development mode.

## Tests

Each test runs with one button of the test tools. It resets everything, deletes everything in a square of 27 by 27 tiles in the center of the map, sets up its situation there, moves the colonists next to it, moves and zooms the camera to see all of it, shows the roof, and shows the expected result in the window. It then pauses the game: look at the roof, then unpause. Roof that has lost its support is already marked, but the game only makes it collapse once time runs.

The tests run one at a time, and use their own distance, which is never saved. It applies to the whole map: the roof of the colony can collapse if it needs a longer one. The player's distance applies again once the test tools are closed, the mod's settings are opened or a save is loaded. This also ends the running test.

1. **Vanilla distance.** At 6 tiles, the roof outside the ring collapses, and the roof inside it stays.
2. **Longer distance.** At 10 tiles, the ring is larger. Only the roof outside the ring, in the corners and along the edges, collapses.
3. **Building roof.** At 10 tiles, colonists build roof up to the ring, and never outside it, although it is planned there too.
4. **Column removed.** At 10 tiles, the column in the middle has just been removed: all the roof collapses, except within 6 tiles of the wall on the left.
5. **Wall instead of a column.** At 10 tiles, with a wall in the middle, only the roof within 6 tiles of the wall stays, as in the vanilla game.
6. **Overhead mountain.** At 10 tiles, colonists mine the rock on the right, under overhead mountain: nothing collapses, even once all of it is mined. They do not remove any roof first.
7. **Smarter Deconstruction: column.** Optional. At 10 tiles, the column is marked to be deconstructed. A colonist first removes the end of the roof on the right, which only the column supports, then deconstructs the column. Nothing collapses.
8. **Smarter Deconstruction: mining.** Optional. At 10 tiles, a colonist removes the end of the roof on the right, only outside the ring, then mines the rock. The roof inside the ring stays, and nothing collapses.
9. **Smarter Deconstruction: prevented.** Optional. At 10 tiles, under overhead mountain, colonists mine the rock on the left, inside the ring. A message says that they cannot mine the one on the right, outside the ring, and its order is canceled. Nothing collapses. Do not order a colonist to mine it from the right-click menu: that mod then lets the roof collapse.

Tests 7 to 9 are greyed out without Smarter Deconstruction and Mining, and their tooltip says why.

These two need too much room, or a gravship, to have a button:

10. **Gravship.** With Odyssey and 12 tiles, launch a gravship from a map with a large roofed room supported by columns: the game does not freeze noticeably longer than at 6 tiles, and the roof of the room stays.
11. **Very long distance.** With 64 tiles, the ring of a column is drawn. In a room larger than that, with two columns, deconstruct one: the game does not freeze for more than a few seconds, and only the roof too far from the other column collapses.

After a change to the texts, also look at the mod's settings and at the test tools in French: every text has to fit. A unit test already checks that no text is missing.

## Options

### Mod settings

- **"Columns support the roof up to … tiles away"**: from 6 to 64 tiles, 6 by default. A warning is shown from 13 tiles, and not at 12. Set 10 tiles and restart the game: the setting and the ring of the columns are still at 10 tiles. Then move the slider below 10: a warning about roofs that may collapse later is shown, and disappears at 10 tiles or more. Once the settings are closed, the new distance is the one to compare with.
- **"Restore default settings"**: sets the distance back to 6 tiles, at once and without asking.
- **"Open the test tools"**: opens the window below, after a warning that is only shown once until a save is loaded. It is only shown in development mode, and greyed out outside a game with a map.

### Test tools

Only the close button closes the window, not Escape or Enter, because closing it ends the running test. What the test added stays on the map until the next test or a reset. After loading a save, it is no longer known, and stays in the game.

- **"Reset everything"**: removes what the last test added, and applies the default distance while the test tools are open, without changing the player's. It sets the time to 6 in the morning of the same day. It sets up every colonist of the map, selected or not: it heals them (their implants stay), ends their mental breaks, fills their needs, undrafts them, gives them the default schedule and no allowed area, sets mining and construction to the highest priority, and raises these two skills to 20. A message says how many colonists are ready, and how many can never mine or build. The skills, priorities, schedules and allowed areas are never set back.
- **"Back to the settings"**: closes the test tools and opens the mod's settings, which pause the game.
- **The buttons of the tests**: see [Tests](#tests). Each one first does what "Reset everything" does. A test that needs work done needs at least one colonist who can do it. Otherwise, a message says so.
