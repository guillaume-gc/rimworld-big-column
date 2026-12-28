using System.Collections.Generic;
using System.Linq;
using BigColumn.Logic;
using Xunit;

namespace BigColumn.Tests;

public class ColumnSupportTests
{
    private const int MapSize = 140;
    private const int Centre = MapSize / 2;

    // A map that is entirely roofed, with nothing to hold the roof.
    private sealed class FakeMap : IRoofMap
    {
        public HashSet<(int X, int Z)> Columns { get; } = [];
        public HashSet<(int X, int Z)> Unroofed { get; } = [];
        public int Reads { get; private set; }

        public bool IsInBounds(int x, int z) => x is >= 0 and < MapSize && z is >= 0 and < MapSize;

        public bool HasRoof(int x, int z)
        {
            Assert.True(IsInBounds(x, z));
            Reads++;
            return !Unroofed.Contains((x, z));
        }

        public bool HasColumn(int x, int z)
        {
            Assert.True(IsInBounds(x, z));
            return Columns.Contains((x, z));
        }
    }

    private static FakeMap MapWithColumn() => new() { Columns = { (Centre, Centre) } };

    private static IEnumerable<(int X, int Z)> AllCells() =>
        from x in Enumerable.Range(0, MapSize) from z in Enumerable.Range(0, MapSize) select (x, z);

    [Theory]
    [InlineData(6, 6, true)]
    [InlineData(7, 6, false)]
    [InlineData(7, 7, true)]
    [InlineData(8, 7, false)]
    [InlineData(12, 11, false)]
    [InlineData(12, 12, true)]
    [InlineData(13, 12, false)]
    [InlineData(64, 64, true)]
    [InlineData(65, 64, false)]
    public void CellInLineWithAColumn_IsSupportedWithinReach(int distance, int reachTiles, bool expected)
    {
        FakeMap map = MapWithColumn();
        Assert.Equal(expected, ColumnSupport.IsSupported(map, Centre + distance, Centre, reachTiles));
        Assert.Equal(expected, ColumnSupport.IsSupported(map, Centre, Centre - distance, reachTiles));
    }

    [Fact]
    public void ReachIsACircle()
    {
        FakeMap map = MapWithColumn();
        // 9.9 and 11.3 tiles away.
        Assert.True(ColumnSupport.IsSupported(map, Centre + 7, Centre + 7, 9));
        Assert.False(ColumnSupport.IsSupported(map, Centre + 8, Centre + 8, 9));
    }

    [Fact]
    public void VanillaReach_HasTheVanillaRadius()
    {
        FakeMap map = MapWithColumn();
        Assert.All(AllCells(), cell => Assert.Equal(
            Reach.IsWithin(cell.X - Centre, cell.Z - Centre, Reach.VanillaRadius),
            ColumnSupport.IsSupported(map, cell.X, cell.Z, Reach.VanillaTiles)));
    }

    // The map only reports columns: for the search, a wall is a cell like any other.
    [Fact]
    public void WithoutAColumn_NothingIsSupported()
    {
        Assert.False(ColumnSupport.IsSupported(new FakeMap(), Centre, Centre, Reach.MaxTiles));
    }

    [Fact]
    public void GapInTheRoof_BreaksTheSupport()
    {
        FakeMap map = MapWithColumn();
        for (int z = 0; z < MapSize; z++)
        {
            map.Unroofed.Add((Centre + 3, z));
        }

        Assert.False(ColumnSupport.IsSupported(map, Centre + 7, Centre, Reach.MaxTiles));
        Assert.True(ColumnSupport.IsSupported(map, Centre - 7, Centre, Reach.MaxTiles));
    }

    [Fact]
    public void RoofAroundAGap_KeepsTheSupport()
    {
        FakeMap map = MapWithColumn();
        map.Unroofed.Add((Centre + 3, Centre));
        Assert.True(ColumnSupport.IsSupported(map, Centre + 7, Centre, 7));
    }

    [Fact]
    public void RoofLinkedByACornerOnly_IsNotSupported()
    {
        FakeMap map = MapWithColumn();
        map.Unroofed.UnionWith(AllCells());
        map.Unroofed.Remove((Centre + 1, Centre + 1));
        Assert.False(ColumnSupport.IsSupported(map, Centre + 1, Centre + 1, Reach.MaxTiles));
    }

    [Fact]
    public void ColumnWithoutRoofAboveIt_SupportsTheRoofNextToIt()
    {
        FakeMap map = MapWithColumn();
        map.Unroofed.Add((Centre, Centre));
        Assert.True(ColumnSupport.IsSupported(map, Centre + 7, Centre, 7));
    }

    [Fact]
    public void CellWithoutRoofYet_CanBeSupported()
    {
        FakeMap map = MapWithColumn();
        map.Unroofed.Add((Centre + 7, Centre));
        Assert.True(ColumnSupport.IsSupported(map, Centre + 7, Centre, 7));
    }

    [Fact]
    public void CellInTheCornerOfTheMap_IsSearchedWithinTheMap()
    {
        var map = new FakeMap { Columns = { (0, 9) } };
        Assert.True(ColumnSupport.IsSupported(map, 0, 0, 9));
        Assert.False(ColumnSupport.IsSupported(map, MapSize - 1, MapSize - 1, 9));
    }

    [Fact]
    public void EachCellIsReadOnce()
    {
        var map = new FakeMap();
        ColumnSupport.IsSupported(map, Centre, Centre, Reach.MaxTiles);
        int cellsWithinReach = AllCells().Count(cell =>
            Reach.IsWithin(cell.X - Centre, cell.Z - Centre, Reach.Radius(Reach.MaxTiles)));
        Assert.Equal(cellsWithinReach - 1, map.Reads);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(12)]
    public void RemovedColumn_LeavesRoofThatTheGameMisses(int reachTiles)
    {
        FakeMap map = MapWithColumn();
        (int X, int Z)[] supported = AllCells()
            .Where(cell => ColumnSupport.IsSupported(map, cell.X, cell.Z, reachTiles)).ToArray();

        map.Columns.Clear();
        (int X, int Z)[] missed = AllCells().Where(cell => IsMissedAroundCentre(cell, reachTiles)).ToArray();

        Assert.Contains((Centre + reachTiles, Centre), missed);
        Assert.All(missed, cell => Assert.False(ColumnSupport.IsSupported(map, cell.X, cell.Z, reachTiles)));
        // With the cells that the game checks, that is everything the column supported.
        Assert.Equal(
            supported.Where(cell => !Reach.IsWithin(cell.X - Centre, cell.Z - Centre, Reach.VanillaRadius)).Order(),
            missed.Order());
    }

    [Fact]
    public void RemovedColumn_RoofNearAnotherColumnStaysSupported()
    {
        FakeMap map = MapWithColumn();
        map.Columns.Add((Centre + 14, Centre));
        map.Columns.Remove((Centre, Centre));

        Assert.True(IsMissedAroundCentre((Centre + 8, Centre), 8));
        Assert.True(ColumnSupport.IsSupported(map, Centre + 8, Centre, 8));
        Assert.False(ColumnSupport.IsSupported(map, Centre - 8, Centre, 8));
    }

    [Fact]
    public void RemovedColumnWithVanillaReach_MissesNothing()
    {
        Assert.DoesNotContain(AllCells(), cell => IsMissedAroundCentre(cell, Reach.VanillaTiles));
    }

    [Fact]
    public void RemovedLargeColumn_IsMeasuredFromItsNearestCell()
    {
        // The column covers 3 cells, starting at its position: this cell is 10 tiles from the position, 8 from the column.
        Assert.True(ColumnSupport.IsMissedByTheGame(10, 0, 8, 0, reachTiles: 8));
        Assert.False(ColumnSupport.IsMissedByTheGame(10, 0, 8, 0, reachTiles: 7));
    }

    private static bool IsMissedAroundCentre((int X, int Z) cell, int reachTiles)
    {
        int offsetX = cell.X - Centre;
        int offsetZ = cell.Z - Centre;
        return ColumnSupport.IsMissedByTheGame(offsetX, offsetZ, offsetX, offsetZ, reachTiles);
    }
}
