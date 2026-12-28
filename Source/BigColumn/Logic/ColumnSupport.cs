using System;

namespace BigColumn.Logic;

// What the search for a column needs to know about a map. The game implements it on top of its grids; tests implement it
// with plain values. Nothing else is read about a cell that is out of bounds.
public interface IRoofMap
{
    bool IsInBounds(int x, int z);

    // Whether the roof of this cell can link another cell to a column.
    bool HasRoof(int x, int z);

    bool HasColumn(int x, int z);
}

public static class ColumnSupport
{
    // True when a column supports the roof of this cell. The rules are those of the game for any roof holder, with a longer
    // reach: a path of roofed cells, without diagonal steps, leads from the cell to one next to the column, and both the
    // path and the column are within reach of the cell. The cell itself does not need a roof yet.
    // Generic so that a struct map is not boxed. It does not use the game's flood filler, which cannot be nested, and it
    // looks for a column once per cell: the game can call this thousands of times in a row.
    public static bool IsSupported<TMap>(TMap map, int x, int z, int reachTiles)
        where TMap : IRoofMap
    {
        if (map.HasColumn(x, z))
        {
            return true;
        }

        float radius = Reach.Radius(reachTiles);
        int side = 2 * reachTiles + 1;
        int centre = reachTiles * side + reachTiles;

        // Cells are numbered row by row in the square around the cell.
        Span<bool> seen = stackalloc bool[side * side];
        Span<int> toVisit = stackalloc int[side * side];
        ReadOnlySpan<(int X, int Z)> directions = [(0, 1), (1, 0), (0, -1), (-1, 0)];

        seen[centre] = true;
        toVisit[0] = centre;
        int visited = 0;
        int found = 1;
        while (visited < found)
        {
            int current = toVisit[visited++];
            int currentOffsetX = current % side - reachTiles;
            int currentOffsetZ = current / side - reachTiles;
            foreach ((int directionX, int directionZ) in directions)
            {
                int offsetX = currentOffsetX + directionX;
                int offsetZ = currentOffsetZ + directionZ;

                // Checked first: a cell within reach is always inside the square.
                if (!Reach.IsWithin(offsetX, offsetZ, radius))
                {
                    continue;
                }

                int next = (offsetZ + reachTiles) * side + offsetX + reachTiles;
                if (seen[next])
                {
                    continue;
                }

                seen[next] = true;
                int nextX = x + offsetX;
                int nextZ = z + offsetZ;
                if (!map.IsInBounds(nextX, nextZ))
                {
                    continue;
                }

                if (map.HasColumn(nextX, nextZ))
                {
                    return true;
                }

                if (map.HasRoof(nextX, nextZ))
                {
                    toVisit[found++] = next;
                }
            }
        }

        return false;
    }

    // True for a cell that a removed column may have supported, but that the game does not check again: it only checks the
    // cells within the vanilla radius of the column's position. The second offset is to the nearest cell of the column,
    // which is not its position when it covers several cells.
    public static bool IsMissedByTheGame(
        int offsetX, int offsetZ, int nearestOffsetX, int nearestOffsetZ, int reachTiles) =>
        reachTiles > Reach.VanillaTiles
        && !Reach.IsWithin(offsetX, offsetZ, Reach.VanillaRadius)
        && Reach.IsWithin(nearestOffsetX, nearestOffsetZ, Reach.Radius(reachTiles));
}
