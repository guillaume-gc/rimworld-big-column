using BigColumn.Logic;
using Verse;

namespace BigColumn;

// Connects the search for a column in BigColumn.Logic to the grids of a map.
internal readonly struct GameRoofMap(Map map, bool assumeNonNoRoofCellsAreRoofed) : IRoofMap
{
    public bool IsInBounds(int x, int z) => new IntVec3(x, 0, z).InBounds(map);

    // The game sets the second condition when it plans a roof: every cell counts, except those where the player wants none.
    public bool HasRoof(int x, int z) =>
        map.roofGrid.Roofed(x, z)
        || (assumeNonNoRoofCellsAreRoofed && !map.areaManager.NoRoof[new IntVec3(x, 0, z)]);

    public bool HasColumn(int x, int z)
    {
        ThingDef def = new IntVec3(x, 0, z).GetEdifice(map)?.def;
        return def != null && def.holdsRoof && Columns.IsColumn(def);
    }
}
