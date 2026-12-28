using System;
using System.Collections.Generic;
using BigColumn.Logic;
using RimWorld;
using Verse;

namespace BigColumn.DevTools;

// A test of Docs/manual-tests.md that runs with one button. The player checks the expected result. setUp adds what the
// test needs to a new site.
public sealed class RoofTest(string labelKey, string expectedKey, int reachTiles, Action<TestSite> setUp)
{
    public string LabelKey => labelKey;

    public string ExpectedKey => expectedKey;

    // The setting during the test, instead of the player's.
    public int ReachTiles => reachTiles;

    public Action<TestSite> SetUp => setUp;

    // The work that colonists do in this test, if any.
    public Func<WorkTypeDef> Work { get; init; }

    public bool NeedsSmarterDeconstruction { get; init; }
}

// The tests, in the order of Docs/manual-tests.md. They run one at a time, each on a new site.
public static class RoofTests
{
    private const int LongReach = 10;

    // Where the roof of the building test stops: colonists only have a few tiles to add.
    private const int BuiltRoofTiles = 8;

    // The rock to mine is a small part of the disc, so that the test is short.
    private const int FirstRockColumn = 9;

    private const int WallX = -TestSite.RoofRadius;

    public static readonly IReadOnlyList<RoofTest> All =
    [
        new("BigColumn.Test.Vanilla", "BigColumn.Test.Vanilla.Expected", Reach.VanillaTiles, SetUpColumnAlone),

        new("BigColumn.Test.Longer", "BigColumn.Test.Longer.Expected", LongReach, SetUpColumnAlone),

        new("BigColumn.Test.Building", "BigColumn.Test.Building.Expected", LongReach,
            site =>
            {
                site.SpawnSelectedColumn();
                site.SpawnRoof(RoofDefOf.RoofConstructed, (x, z) => Reach.IsWithin(x, z, Reach.Radius(BuiltRoofTiles)));
                site.PlanRoof();
            })
        {
            Work = () => WorkTypeDefOf.Construction,
        },

        new("BigColumn.Test.Removed", "BigColumn.Test.Removed.Expected", LongReach,
            // The wall keeps the roof linked to a roof holder once the column is gone. Otherwise, the game would make all of
            // it collapse, whatever the distance.
            site =>
            {
                Thing column = site.Spawn(ThingDefOf.Column, 0, 0);
                site.Spawn(ThingDefOf.Wall, WallX, 0);
                site.SpawnRoof(RoofDefOf.RoofConstructed,
                    (x, z) => IsWithinLongReach(x, z) || Reach.IsWithin(x - WallX, z, Reach.VanillaRadius));
                column.Destroy();
            }),

        new("BigColumn.Test.Wall", "BigColumn.Test.Wall.Expected", LongReach,
            site =>
            {
                site.Spawn(ThingDefOf.Wall, 0, 0);
                SpawnRoofToCheck(site);
            }),

        new("BigColumn.Test.Mountain", "BigColumn.Test.Mountain.Expected", LongReach, SetUpRockToMine)
        {
            Work = () => WorkTypeDefOf.Mining,
        },

        // Near the column, a wall supports the roof too. Only the end of the roof, further than the vanilla distance, needs
        // the column.
        new("BigColumn.Test.SmarterDeconstruction", "BigColumn.Test.SmarterDeconstruction.Expected", LongReach,
            site =>
            {
                Thing column = site.SpawnSelectedColumn();
                site.Spawn(ThingDefOf.Wall, 2, 2);
                site.SpawnRoof(RoofDefOf.RoofConstructed, (x, z) => x is >= 0 and <= LongReach && z is >= -1 and <= 1);
                column.Map.designationManager.AddDesignation(new Designation(column, DesignationDefOf.Deconstruct));
            })
        {
            Work = () => WorkTypeDefOf.Construction,
            NeedsSmarterDeconstruction = true,
        },

        // A strip of roof from the column to a rock. Only its end, outside the ring, needs the rock. With the vanilla
        // distance, the other mod would also remove roof inside the ring.
        new("BigColumn.Test.SmarterMining", "BigColumn.Test.SmarterMining.Expected", LongReach,
            site =>
            {
                site.SpawnSelectedColumn();
                site.SpawnRockToMine(TestSite.RoofRadius, 0);
                site.SpawnRoof(RoofDefOf.RoofRockThin, (x, z) => x >= 0 && z is >= -1 and <= 1);
            })
        {
            Work = () => WorkTypeDefOf.Mining,
            NeedsSmarterDeconstruction = true,
        },

        // Two rocks at the ends of a strip of roof. The column supports the left end without the rock, but not the right end.
        // With the vanilla distance, the other mod would prevent the mining of both.
        new("BigColumn.Test.SmarterPrevented", "BigColumn.Test.SmarterPrevented.Expected", LongReach,
            site =>
            {
                site.SpawnSelectedColumn();
                site.SpawnRockToMine(-LongReach, 0);
                site.SpawnRockToMine(TestSite.RoofRadius, 0);
                site.SpawnRoof(RoofDefOf.RoofRockThick, (x, z) => x >= -LongReach && z is >= -1 and <= 1);
            })
        {
            Work = () => WorkTypeDefOf.Mining,
            NeedsSmarterDeconstruction = true,
        },

        // What the game does to the map that a gravship leaves, without a gravship.
        new("BigColumn.Test.Gravship", "BigColumn.Test.Gravship.Expected", LongReach,
            site =>
            {
                Thing column = site.SpawnSelectedColumn();
                site.SpawnRoof(RoofDefOf.RoofConstructed, (_, _) => true);
                RoofCollapseCellsFinder.CheckAndRemoveCollpsingRoofs(column.Map);
            }),
    ];

    // Returns false when the test cannot start.
    public static bool Start(RoofTest test, Map map)
    {
        WorkTypeDef work = test.Work?.Invoke();
        if (work != null && !ColonistSetup.AnyCanDo(map, work))
        {
            Messages.Message("BigColumn.TestTools.NoWorker".Translate(work.labelShort),
                MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }

        // Before setting up the colonists, because some can come out of what the site deletes.
        TestSite site = TestSite.Create(map);
        ColonistSetup.Reset(map);
        BigColumnMod.UseTestSettings(test.ReachTiles);
        test.SetUp(site);
        if (work != null)
        {
            ColonistSetup.SendToWork(map);
        }

        // The roof only collapses, and colonists only work, once the player unpauses the game.
        Find.TickManager.Pause();
        return true;
    }

    private static bool IsWithinLongReach(int x, int z) => Reach.IsWithin(x, z, Reach.Radius(LongReach));

    private static void SetUpColumnAlone(TestSite site)
    {
        site.SpawnSelectedColumn();
        SpawnRoofToCheck(site);
    }

    // Covers the whole square. The game only checks a roof when something that supports it is removed: this is what the
    // temporary columns are for.
    private static void SpawnRoofToCheck(TestSite site)
    {
        site.SpawnTemporaryColumns();
        site.SpawnRoof(RoofDefOf.RoofConstructed, (_, _) => true);
        site.RemoveTemporaryColumns();
    }

    // The roof goes no further than the column supports it: without the mod, a part of it would collapse on the miners.
    private static void SetUpRockToMine(TestSite site)
    {
        site.SpawnSelectedColumn();
        foreach ((int x, int z) in TestSite.RoofOffsets())
        {
            if (x >= FirstRockColumn && IsWithinLongReach(x, z))
            {
                site.SpawnRockToMine(x, z);
            }
        }

        site.SpawnRoof(RoofDefOf.RoofRockThick, IsWithinLongReach);
    }
}
