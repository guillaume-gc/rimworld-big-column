using HarmonyLib;
using Verse;

namespace BigColumn.DevTools;

// Loading a save removes the test tools without closing them: apply the player's settings again, or the colony would keep
// the distance of the last test.
[HarmonyPatch(typeof(Game), nameof(Game.FinalizeInit))]
public static class Game_FinalizeInit_Patch
{
    public static void Prefix() => TestToolsWindow.EndTest();
}
