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

    // What the test does by itself, once, after a short time, if anything.
    public Action<TestSite> Next { get; init; }

    // The work that colonists do in this test, if any.
    public Func<WorkTypeDef> Work { get; init; }

    public bool NeedsSmarterDeconstruction { get; init; }
}

// The tests, in the order of Docs/manual-tests.md. They run one at a time, each on a new site.
public static class RoofTests
{
    private const int LongReach = 10;

    // Long enough to see the roof before it collapses: 3 seconds at normal speed.
    private const int TicksBeforeNext = 180;

    // Where the roof of the building test stops: colonists only have a few tiles to add.
    private const int BuiltRoofTiles = 8;

    // The rock to mine is a small part of the disc, so that the test is short.
    private const int FirstRockColumn = 9;

    private const int WallX = -TestSite.RoofRadius;
    private const int NearWallX = LongReach;

    // Kept between SetUp and Next, for the tests that remove something.
    private static Thing toRemove;

    public static readonly IReadOnlyList<RoofTest> All =
    [
        new("BigColumn.Test.Vanilla", "BigColumn.Test.Vanilla.Expected", Reach.VanillaTiles, SetUpColumnAndTemporaryOnes)
        {
            Next = site => site.RemoveTemporaryColumns(),
        },

        new("BigColumn.Test.Longer", "BigColumn.Test.Longer.Expected", LongReach, SetUpColumnAndTemporaryOnes)
        {
            Next = site => site.RemoveTemporaryColumns(),
        },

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

        new("BigColumn.Test.Removed", "BigColumn.Test.Removed.Expected", LongReach, SetUpColumnAndWall)
        {
            Next = _ => Remove(),
        },

        new("BigColumn.Test.Wall", "BigColumn.Test.Wall.Expected", LongReach,
            site =>
            {
                site.Spawn(ThingDefOf.Wall, 0, 0);
                site.SpawnTemporaryColumns();
                site.SpawnRoof(RoofDefOf.RoofConstructed, (_, _) => true);
            })
        {
            Next = site => site.RemoveTemporaryColumns(),
        },

        new("BigColumn.Test.Mountain", "BigColumn.Test.Mountain.Expected", LongReach, SetUpRockToMine)
        {
            Work = () => WorkTypeDefOf.Mining,
        },

        // Constructed roof, because it falls without killing anyone.
        new("BigColumn.Test.Lower", "BigColumn.Test.Lower.Expected", LongReach,
            site =>
            {
                site.SpawnSelectedColumn();
                toRemove = site.Spawn(ThingDefOf.Wall, NearWallX, 0);
                site.SpawnRoof(RoofDefOf.RoofConstructed, IsWithinLongReach);
                BigColumnMod.UseTestSettings(Reach.VanillaTiles);
            })
        {
            Next = _ => Remove(),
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

        new("BigColumn.Test.SmarterThinRoof", "BigColumn.Test.SmarterThinRoof.Expected", LongReach,
            site => SetUpRockThatHoldsTheRoof(site, RoofDefOf.RoofRockThin))
        {
            Work = () => WorkTypeDefOf.Mining,
            NeedsSmarterDeconstruction = true,
        },

        new("BigColumn.Test.SmarterMountain", "BigColumn.Test.SmarterMountain.Expected", LongReach,
            site => SetUpRockThatHoldsTheRoof(site, RoofDefOf.RoofRockThick))
        {
            Work = () => WorkTypeDefOf.Mining,
            NeedsSmarterDeconstruction = true,
        },
    ];

    private static RoofTest pendingTest;
    private static TestSite pendingSite;
    private static Game pendingGame;
    private static int startTick;

    // Returns false when the test cannot start.
    public static bool Start(RoofTest test, Map map)
    {
        Cancel();
        WorkTypeDef work = test.Work?.Invoke();
        if (work != null && !ColonistSetup.AnyCanDo(map, work))
        {
            Messages.Message("BigColumn.TestTools.NoWorker".Translate(work.labelShort),
                MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }

        ColonistSetup.Reset(map);
        TestSite site = TestSite.Create(map);
        if (site == null)
        {
            return false;
        }

        BigColumnMod.UseTestSettings(test.ReachTiles);
        test.SetUp(site);
        if (work != null)
        {
            ColonistSetup.SendToWork(map);
        }

        if (test.Next != null)
        {
            pendingTest = test;
            pendingSite = site;
            pendingGame = Current.Game;
            startTick = Find.TickManager.TicksGame;
        }

        return true;
    }

    // Forgets what the running test still had to do.
    public static void Cancel()
    {
        pendingTest = null;
        pendingSite = null;
        pendingGame = null;
    }

    // Called every frame while the test tools are open.
    public static void Update()
    {
        if (pendingTest == null || Find.TickManager.TicksGame - startTick < TicksBeforeNext)
        {
            return;
        }

        (RoofTest test, TestSite site, Game game) = (pendingTest, pendingSite, pendingGame);
        Cancel();
        if (game == Current.Game)
        {
            test.Next(site);
        }
    }

    private static bool IsWithinLongReach(int x, int z) => Reach.IsWithin(x, z, Reach.Radius(LongReach));

    private static void SetUpColumnAndTemporaryOnes(TestSite site)
    {
        site.SpawnSelectedColumn();
        site.SpawnTemporaryColumns();
        site.SpawnRoof(RoofDefOf.RoofConstructed, (_, _) => true);
    }

    // The wall keeps the roof linked to a roof holder once the column is gone. Otherwise, the game would make all of it
    // collapse, whatever the distance.
    private static void SetUpColumnAndWall(TestSite site)
    {
        toRemove = site.SpawnSelectedColumn();
        site.Spawn(ThingDefOf.Wall, WallX, 0);
        site.SpawnRoof(RoofDefOf.RoofConstructed,
            (x, z) => IsWithinLongReach(x, z) || Reach.IsWithin(x - WallX, z, Reach.VanillaRadius));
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

    // A strip of roof from the column to a rock. Its end is too far from the column: only the rock supports it.
    private static void SetUpRockThatHoldsTheRoof(TestSite site, RoofDef roof)
    {
        site.SpawnSelectedColumn();
        site.SpawnRockToMine(TestSite.RoofRadius, 0);
        site.SpawnRoof(roof, (x, z) => x >= 0 && z is >= -1 and <= 1);
    }

    private static void Remove()
    {
        if (toRemove is { Destroyed: false })
        {
            toRemove.Destroy();
        }

        toRemove = null;
    }
}
