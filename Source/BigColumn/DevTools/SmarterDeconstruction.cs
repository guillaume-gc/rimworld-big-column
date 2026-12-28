using Verse;

namespace BigColumn.DevTools;

// Smarter Deconstruction and Mining makes colonists remove the roof that would collapse before they mine or deconstruct, or
// cancels the order. It has to know the distance of this mod for that.
public static class SmarterDeconstruction
{
    private const string PackageId = "Mlie.SmarterDeconstructionAndMining";

    // From the Steam Workshop or from a local folder. The active mods only change when the game restarts.
    public static readonly bool IsActive = ModLister.GetActiveModWithIdentifier(PackageId, ignorePostfix: true) != null;
}
