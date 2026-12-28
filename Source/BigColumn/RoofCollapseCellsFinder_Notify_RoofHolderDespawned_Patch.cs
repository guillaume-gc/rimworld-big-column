using System.Collections.Generic;
using BigColumn.Logic;
using HarmonyLib;
using Verse;

namespace BigColumn;

// When a column is removed, the game only checks the roof within the vanilla radius: check the rest of its reach too.
// Not done in ProcessRoofHolderDespawned, which the game also calls for each roofed cell of the map when a gravship leaves.
[HarmonyPatch(typeof(RoofCollapseCellsFinder), nameof(RoofCollapseCellsFinder.Notify_RoofHolderDespawned))]
public static class RoofCollapseCellsFinder_Notify_RoofHolderDespawned_Patch
{
    // After the game's own check, so that the cells it marked are skipped.
    public static void Postfix(Thing t, Map map)
    {
        int reachTiles = BigColumnMod.Settings.ReachTiles;
        if (reachTiles <= Reach.VanillaTiles || Current.ProgramState != ProgramState.Playing || !Columns.IsColumn(t.def))
        {
            return;
        }

        CellRect columnRect = t.OccupiedRect();
        var collapsingCells = new List<IntVec3>();
        foreach (IntVec3 cell in columnRect.ExpandedBy(reachTiles).ClipInsideMap(map))
        {
            IntVec3 offset = cell - t.Position;
            IntVec3 nearestOffset = cell - columnRect.ClosestCellTo(cell);
            if (ColumnSupport.IsMissedByTheGame(offset.x, offset.z, nearestOffset.x, nearestOffset.z, reachTiles)
                && CanCollapse(cell, map)
                && !RoofCollapseUtility.WithinRangeOfRoofHolder(cell, map))
            {
                map.roofCollapseBuffer.MarkToCollapse(cell);
                collapsingCells.Add(cell);
            }
        }

        // As the game does: also collapse the roof that these cells leave without any link to a roof holder.
        if (collapsingCells.Count > 0)
        {
            RoofCollapseCellsFinder.CheckCollapseFlyingRoofs(collapsingCells, map);
        }
    }

    private static bool CanCollapse(IntVec3 cell, Map map)
    {
        RoofDef roof = map.roofGrid.RoofAt(cell);
        return roof != null && roof.canCollapse && !map.roofCollapseBuffer.IsMarkedToCollapse(cell);
    }
}
