using HarmonyLib;
using Verse;

namespace BigColumn;

// Applies the mod's Harmony patches once, when the game starts.
[StaticConstructorOnStartup]
public static class HarmonyInit
{
    // The mod's package id, as in About.xml. Harmony records it as the owner of the patches.
    public const string ModId = "gc.bigcolumn";

    static HarmonyInit()
    {
        var harmony = new Harmony(ModId);
        try
        {
            harmony.PatchAll(typeof(HarmonyInit).Assembly);
        }
        catch
        {
            // With only the first patch, roof could stay up without any support. Remove them all to fall back to the vanilla
            // behaviour, and let the game log the error.
            harmony.UnpatchAll(ModId);
            throw;
        }
    }
}
