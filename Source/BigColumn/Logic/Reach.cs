namespace BigColumn.Logic;

// How far a column supports the roof, in whole tiles. The game gives a radius of 6.9 to every roof holder.
public static class Reach
{
    public const int VanillaTiles = 6;
    public const int MaxTiles = 12;

    public const float VanillaRadius = 6.9f;

    // Added to the tiles, as in the vanilla radius.
    private const float RadiusMargin = 0.9f;

    public static float Radius(int tiles) => tiles + RadiusMargin;

    public static bool IsWithin(int offsetX, int offsetZ, float radius) =>
        offsetX * offsetX + offsetZ * offsetZ <= radius * radius;
}
