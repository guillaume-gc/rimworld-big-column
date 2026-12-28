using BigColumn.Logic;
using UnityEngine;
using Verse;

namespace BigColumn;

public class BigColumnSettings : ModSettings
{
    public const int DefaultReachTiles = Reach.VanillaTiles;

    // How far columns support the roof. At the vanilla value, the mod changes nothing.
    public int ReachTiles = DefaultReachTiles;

    public void RestoreDefaults() => ReachTiles = DefaultReachTiles;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ReachTiles, "reachTiles", DefaultReachTiles);

        // The settings file can be edited by hand: keep the loaded value within the slider range.
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            ReachTiles = Mathf.Clamp(ReachTiles, Reach.VanillaTiles, Reach.MaxTiles);
        }
    }
}
