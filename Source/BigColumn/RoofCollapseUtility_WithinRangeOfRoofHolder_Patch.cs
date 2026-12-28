using BigColumn.Logic;
using HarmonyLib;
using Verse;

namespace BigColumn;

// Makes columns support the roof further away. The game calls this method for each cell that it checks, whether to collapse
// a roof or to build one.
[HarmonyPatch(typeof(RoofCollapseUtility), nameof(RoofCollapseUtility.WithinRangeOfRoofHolder))]
public static class RoofCollapseUtility_WithinRangeOfRoofHolder_Patch
{
    // Only adds support: a cell that the game finds supported stays supported.
    public static void Postfix(IntVec3 c, Map map, bool assumeNonNoRoofCellsAreRoofed, ref bool __result)
    {
        if (__result)
        {
            return;
        }

        int reachTiles = BigColumnMod.Settings.ReachTiles;
        if (reachTiles > Reach.VanillaTiles && Columns.AnyWithinReach(c, map, reachTiles))
        {
            var roofMap = new GameRoofMap(map, assumeNonNoRoofCellsAreRoofed);
            __result = ColumnSupport.IsSupported(roofMap, c.x, c.z, reachTiles);
        }
    }
}
