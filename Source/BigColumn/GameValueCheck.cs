using BigColumn.Logic;
using Verse;

namespace BigColumn;

// Warns in the log, once at startup, when the radius that this mod copies from the game is no longer the game's.
[StaticConstructorOnStartup]
public static class GameValueCheck
{
    static GameValueCheck()
    {
        if (!IsVanillaRadiusUnchanged())
        {
            Log.Warning("[Big Column] RimWorld may have changed how far roof holders support the roof, expected " +
                        $"{Reach.VanillaRadius}. Some roof may stay up when a column is removed.");
        }
    }

    // Read by reflection: the compiler would copy the constant into this mod, and the check would never fail.
    internal static bool IsVanillaRadiusUnchanged() =>
        typeof(RoofCollapseUtility).GetField(nameof(RoofCollapseUtility.RoofMaxSupportDistance)) is { IsLiteral: true } field
        && field.GetRawConstantValue() is Reach.VanillaRadius;
}
