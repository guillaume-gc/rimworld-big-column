using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BigColumn.DevTools;

// A square in the center of the map where a test runs, on bare soil: everything that was there is deleted. There is one at a
// time. It is not saved: after loading a save, what the test added stays on the map.
public sealed class TestSite
{
    // The roofed square goes this far from the center, in tiles: a little further than the longest distance of the tests.
    public const int RoofRadius = 12;

    // One free tile around the roof, where the colonists wait.
    private const int Radius = RoofRadius + 1;

    // Half of the height that the camera shows, in tiles: the site is then next to the window of the test tools, not under it.
    private const float CameraSize = 24f;

    // With the center, columns at this distance support the whole square at the vanilla distance.
    private const int TemporaryColumnDistance = 8;

    private static TestSite current;

    private readonly Map map;
    private readonly IntVec3 center;
    private readonly List<Thing> temporaryColumns = [];

    private TestSite(Map map, IntVec3 center)
    {
        this.map = map;
        this.center = center;
    }

    // The map can be gone, or belong to a game that is no longer played.
    public bool IsOnMap => Find.Maps.Contains(map);

    private CellRect Rect => CellRect.CenteredOn(center, Radius);

    // Removes the previous site, and prepares a new one.
    public static TestSite Create(Map map)
    {
        Remove();
        current = new TestSite(map, map.Center);
        current.Clear();
        current.MakeGroundSolid();
        current.BringColonists();
        Find.PlaySettings.showRoofOverlay = true;

        // Closes the world view if needed, then zooms so that the whole site is visible.
        CameraJumper.TryJump(map.Center, map);
        Find.CameraDriver.PanToMapLocAndSize(map.Center.ToVector3Shifted(), CameraSize);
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

    // Deletes everything on the site, except creatures, even those inside what is deleted. The roof goes first, so that it does not collapse.
    private void Clear()
    {
        HashSet<IntVec3> markedBefore = map.roofCollapseBuffer.CellsMarkedToCollapse.ToHashSet();
        CellRect rect = Rect;
        foreach (IntVec3 cell in rect)
        {
            map.roofGrid.SetRoof(cell, null);
            map.areaManager.BuildRoof[cell] = false;
            map.areaManager.NoRoof[cell] = false;
            map.designationManager.TryRemoveDesignation(cell, DesignationDefOf.Mine);
            cell.GetZone(map)?.RemoveCell(cell);
        }

        // Before deleting anything: the game destroys what a container holds with it.
        List<Pawn> occupants = TakeOutOccupants();

        // Some things of the map, such as steam geysers, cannot be destroyed otherwise.
        Thing.allowDestroyNonDestroyable = true;
        try
        {
            foreach (IntVec3 cell in rect)
            {
                foreach (Thing thing in cell.GetThingList(map).Where(IsDeleted).ToList())
                {
                    DestroyIfPresent(thing);
                }
            }
        }
        finally
        {
            Thing.allowDestroyNonDestroyable = false;
        }

        temporaryColumns.Clear();
        foreach (Pawn occupant in occupants)
        {
            GenSpawn.Spawn(occupant, Cell(Radius, 0), map);
        }

        // What a test marked to collapse stays marked until the game is unpaused: it must not fall in the next test. Nor must
        // the roof next to the site, if something that was deleted supported it.
        map.roofCollapseBuffer.CellsMarkedToCollapse.RemoveAll(
            cell => rect.Contains(cell) || !markedBefore.Contains(cell));
    }

    // The living creatures in drop pods, caskets and any other container of the site.
    private List<Pawn> TakeOutOccupants()
    {
        var occupants = new List<Pawn>();
        var contents = new List<Thing>();
        foreach (Thing thing in Rect.SelectMany(cell => cell.GetThingList(map)).Where(IsDeleted).Distinct())
        {
            // What a creature carries stays with it. The game empties the list first.
            if (thing is IThingHolder container and not Corpse)
            {
                ThingOwnerUtility.GetAllThingsRecursively(container, contents, passCheck: holder => holder is not (Pawn or Corpse));
                occupants.AddRange(contents.OfType<Pawn>().Where(pawn => !pawn.Dead));
            }
        }

        foreach (Pawn occupant in occupants)
        {
            occupant.holdingOwner?.Remove(occupant);
        }

        return occupants;
    }

    // A pod that is still falling would land on the test.
    private static bool IsDeleted(Thing thing) =>
        thing.def.IsBlueprint
        || thing is DropPodIncoming
        || thing.def.category is ThingCategory.Building or ThingCategory.Item or ThingCategory.Plant or ThingCategory.Filth;

    // Nothing can be built on water or mud, and fog would hide the test.
    private void MakeGroundSolid()
    {
        foreach (IntVec3 cell in Rect)
        {
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil);
            map.fogGrid.Unfog(cell);
        }
    }

    // To the right side of the site, next to the roof but not under it: they start to work at once, even when the site is
    // inside a mountain.
    private void BringColonists()
    {
        List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
        for (int i = 0; i < colonists.Count; i++)
        {
            colonists[i].Position = Cell(Radius, i % Rect.Height - Radius);
            colonists[i].Notify_Teleported();
        }
    }

    private static void DestroyIfPresent(Thing thing)
    {
        if (thing is { Destroyed: false })
        {
            thing.Destroy();
        }
    }
}
