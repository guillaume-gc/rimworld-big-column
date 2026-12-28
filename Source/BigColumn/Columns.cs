using System.Collections.Generic;
using System.Linq;
using BigColumn.Logic;
using RimWorld;
using Verse;

namespace BigColumn;

// The buildings that get the longer reach, and the ring that shows it. The defs are loaded before this class is initialized.
[StaticConstructorOnStartup]
public static class Columns
{
    private static readonly HashSet<ThingDef> Defs;

    // The columns whose ring shows the vanilla radius. A mod can use the ring of its column for something else, or show none.
    private static readonly List<ThingDef> DefsWithRing;

    static Columns()
    {
        Defs = DefDatabase<ThingDef>.AllDefs.Where(IsColumnDef).ToHashSet();
        DefsWithRing = Defs.Where(def => def.specialDisplayRadius == Reach.VanillaRadius).ToList();
        UpdateRings();
    }

    public static bool IsColumn(ThingDef def) => Defs.Contains(def);

    // Quick check before the search, which is slow when it finds nothing. It ignores the roof, so it can only rule columns out.
    public static bool AnyWithinReach(IntVec3 cell, Map map, int reachTiles)
    {
        float radius = Reach.Radius(reachTiles);
        foreach (ThingDef def in Defs)
        {
            List<Thing> columns = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < columns.Count; i++)
            {
                IntVec3 offset = cell - columns[i].OccupiedRect().ClosestCellTo(cell);
                if (Reach.IsWithin(offset.x, offset.z, radius))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The game draws this ring when a column is selected or about to be placed.
    internal static void UpdateRings()
    {
        int reachTiles = BigColumnMod.Settings.ReachTiles;
        float radius = reachTiles == Reach.VanillaTiles ? Reach.VanillaRadius : Reach.Radius(reachTiles);
        foreach (ThingDef def in DefsWithRing)
        {
            def.specialDisplayRadius = radius;
        }
    }

    // Defined by what it does, so that the columns of other mods count. The ground spawners are the places where a pit or a
    // fleshmass heart is about to appear: they hold the roof without blocking the way, but they are not columns.
    private static bool IsColumnDef(ThingDef def) =>
        def.holdsRoof
        && def.IsEdifice()
        && def.passability != Traversability.Impassable
        && !def.IsDoor
        && !def.building.isNaturalRock
        && !typeof(GroundSpawner).IsAssignableFrom(def.thingClass);
}
