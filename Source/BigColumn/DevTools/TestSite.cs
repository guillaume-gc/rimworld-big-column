using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BigColumn.DevTools;

// A square of open ground where a test runs. There is one at a time. It is not saved: after loading a save, what the test
// added stays on the map.
public sealed class TestSite
{
    // The roofed square goes this far from the center, in tiles: a little further than the longest distance of the tests.
    public const int RoofRadius = 12;

    // One free tile around the roof.
    private const int Radius = RoofRadius + 1;

    // The game does not let anyone build near the edge of the map.
    private const int MinDistanceToMapEdge = Radius + 10;

    // Half of the height that the camera shows, in tiles: the site is then next to the window of the test tools, not under it.
    private const float CameraSize = 24f;

    // Looking at one cell out of this many, in each direction, is enough to find a center.
    private const int SearchStep = 3;

    // With the center, columns at this distance support the whole square at the vanilla distance.
    private const int TemporaryColumnDistance = 8;

    private static TestSite current;

    private readonly Map map;
    private readonly IntVec3 center;
    private readonly List<Thing> buildings = [];
    private readonly List<Thing> temporaryColumns = [];

    private TestSite(Map map, IntVec3 center)
    {
        this.map = map;
        this.center = center;
    }

    // The map can be gone, or belong to a game that is no longer played.
    public bool IsOnMap => Find.Maps.Contains(map);

    private CellRect Rect => CellRect.CenteredOn(center, Radius);

    // Removes the previous site, and prepares a new one. Returns null, after telling the player why, when there is no room.
    public static TestSite Create(Map map)
    {
        Remove();
        if (!TryFindCenter(map, out IntVec3 center))
        {
            Messages.Message("BigColumn.TestTools.NoRoom".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }

        current = new TestSite(map, center);
        current.Clear();
        Find.PlaySettings.showRoofOverlay = true;
        // Closes the world view if needed, then zooms so that the whole site is visible.
        CameraJumper.TryJump(center, map);
        Find.CameraDriver.PanToMapLocAndSize(center.ToVector3Shifted(), CameraSize);
        return current;
    }

    // Removes everything that the running or last test added to its map.
    public static void Remove()
    {
        if (current is { IsOnMap: true })
        {
            current.Clear();
        }

        current = null;
    }

    // As for everything below, x and z are counted from the center of the site.
    public Thing Spawn(ThingDef def, int x, int z)
    {
        Thing building = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
        if (!def.building.isNaturalRock)
        {
            building.SetFactionDirect(Faction.OfPlayer);
        }

        buildings.Add(building);
        return GenSpawn.Spawn(building, Cell(x, z), map);
    }

    // Selected, so that the game draws its ring.
    public Thing SpawnSelectedColumn()
    {
        Thing column = Spawn(ThingDefOf.Column, 0, 0);
        Find.Selector.ClearSelection();
        Find.Selector.Select(column, playSound: false);
        return column;
    }

    public void SpawnTemporaryColumns()
    {
        for (int x = -TemporaryColumnDistance; x <= TemporaryColumnDistance; x += TemporaryColumnDistance)
        {
            for (int z = -TemporaryColumnDistance; z <= TemporaryColumnDistance; z += TemporaryColumnDistance)
            {
                if (x != 0 || z != 0)
                {
                    temporaryColumns.Add(Spawn(ThingDefOf.Column, x, z));
                }
            }
        }
    }

    // The game then checks all the roof that they supported.
    public void RemoveTemporaryColumns()
    {
        foreach (Thing column in temporaryColumns)
        {
            DestroyIfPresent(column);
        }

        temporaryColumns.Clear();
    }

    // Covers the cells of the square that are accepted.
    public void SpawnRoof(RoofDef roof, Func<int, int, bool> accepts)
    {
        foreach ((int x, int z) in RoofOffsets().Where(offset => accepts(offset.X, offset.Z)))
        {
            map.roofGrid.SetRoof(Cell(x, z), roof);
        }
    }

    // Asks the colonists to roof the whole square.
    public void PlanRoof()
    {
        foreach ((int x, int z) in RoofOffsets())
        {
            map.areaManager.BuildRoof[Cell(x, z)] = true;
        }
    }

    public void SpawnRockToMine(int x, int z)
    {
        Spawn(ThingDefOf.Sandstone, x, z);
        map.designationManager.AddDesignation(new Designation(Cell(x, z), DesignationDefOf.Mine));
    }

    public static IEnumerable<(int X, int Z)> RoofOffsets() =>
        from x in Enumerable.Range(-RoofRadius, 2 * RoofRadius + 1)
        from z in Enumerable.Range(-RoofRadius, 2 * RoofRadius + 1)
        select (x, z);

    private IntVec3 Cell(int x, int z) => center + new IntVec3(x, 0, z);

    // Empties the site. The roof goes first, so that it does not collapse.
    private void Clear()
    {
        foreach (IntVec3 cell in Rect)
        {
            map.roofGrid.SetRoof(cell, null);
            map.areaManager.BuildRoof[cell] = false;
            map.areaManager.NoRoof[cell] = false;
            map.designationManager.TryRemoveDesignation(cell, DesignationDefOf.Mine);
        }

        foreach (Thing building in buildings)
        {
            DestroyIfPresent(building);
        }

        buildings.Clear();
        temporaryColumns.Clear();

        // What a test marked to collapse stays marked until the game is unpaused: it must not fall in the next test.
        CellRect rect = Rect;
        map.roofCollapseBuffer.CellsMarkedToCollapse.RemoveAll(cell => rect.Contains(cell));

        // Also what the tests leave: the chunks of the mined rock, and the rubble of the collapsed roof.
        foreach (IntVec3 cell in Rect)
        {
            foreach (Thing thing in cell.GetThingList(map).Where(IsNatural).ToList())
            {
                DestroyIfPresent(thing);
            }
        }
    }

    private static bool IsNatural(Thing thing) => thing.def.category switch
    {
        ThingCategory.Plant or ThingCategory.Filth => true,
        ThingCategory.Building => thing.Faction == null,
        _ => IsChunk(thing),
    };

    private static bool IsChunk(Thing thing) => thing.def.IsWithinCategory(ThingCategoryDefOf.Chunks);

    // The nearest free ground to the colony.
    private static bool TryFindCenter(Map map, out IntVec3 center)
    {
        IntVec3 colony = map.mapPawns.FreeColonistsSpawned.FirstOrDefault()?.Position ?? map.Center;
        foreach (IntVec3 cell in map.AllCells
                     .Where(cell => cell.x % SearchStep == 0 && cell.z % SearchStep == 0
                                    && cell.DistanceToEdge(map) >= MinDistanceToMapEdge)
                     .OrderBy(cell => cell.DistanceToSquared(colony)))
        {
            if (CellRect.CenteredOn(cell, Radius).Cells.All(siteCell => IsFree(siteCell, map)))
            {
                center = cell;
                return true;
            }
        }

        center = IntVec3.Invalid;
        return false;
    }

    // Plants and stone chunks are allowed, since the site removes them.
    private static bool IsFree(IntVec3 cell, Map map)
    {
        TerrainDef terrain = cell.GetTerrain(map);
        return !cell.Fogged(map)
               && !cell.Roofed(map)
               && !terrain.IsWater
               && !terrain.dangerous
               && terrain.passability != Traversability.Impassable
               && terrain.affordances.Contains(TerrainAffordanceDefOf.Heavy)
               && !map.areaManager.Home[cell]
               && cell.GetZone(map) == null
               && cell.GetThingList(map).All(thing => thing.def.category switch
               {
                   ThingCategory.Building or ThingCategory.Pawn => false,
                   ThingCategory.Item => IsChunk(thing),
                   _ => true,
               });
    }

    private static void DestroyIfPresent(Thing thing)
    {
        if (thing is { Destroyed: false })
        {
            thing.Destroy();
        }
    }
}
