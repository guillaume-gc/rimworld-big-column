namespace BigColumn.Logic;

// How far a column supports the roof, in whole tiles. The game gives a radius of 6.9 to every roof holder.
public static class Reach
{
    public const int VanillaTiles = 6;

    // Beyond this, the settings show a warning.
    public const int MaxAdvisedTiles = 12;

    // The game cannot draw a ring of 80 tiles or more.
    public const int MaxTiles = 64;

    public const float VanillaRadius = 6.9f;

    // Added to the tiles, as in the vanilla radius.
    private const float RadiusMargin = 0.9f;

    public static float Radius(int tiles) => tiles + RadiusMargin;

    public static bool IsWithin(int offsetX, int offsetZ, float radius) =>
        offsetX * offsetX + offsetZ * offsetZ <= radius * radius;
}
