using BigColumn.Logic;
using UnityEngine;
using Verse;

namespace BigColumn;

// The mod's settings: loads them at startup and draws the content of their window. HarmonyInit applies the patches.
// The game uses this class's name in the settings file's name: renaming it would reset the players' settings.
public class BigColumnMod : Mod
{
    public static BigColumnSettings Settings { get; private set; }

    public BigColumnMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<BigColumnSettings>();
    }

    public override string SettingsCategory() => "BigColumn.SettingsCategory".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);

        listing.Label("BigColumn.Reach".Translate(Settings.ReachTiles),
            tooltip: "BigColumn.Reach.Tooltip".Translate());
        float sliderTiles = listing.Slider(Settings.ReachTiles, Reach.VanillaTiles, Reach.MaxTiles);
        Settings.ReachTiles = Mathf.RoundToInt(sliderTiles);

        if (Settings.ReachTiles > Reach.MaxAdvisedTiles)
        {
            GUI.color = Color.yellow;
            listing.Label("BigColumn.LongReachWarning".Translate(Reach.MaxAdvisedTiles));
            GUI.color = Color.white;
        }

        listing.Label("BigColumn.LowerWarning".Translate());
        listing.GapLine();

        if (listing.ButtonText("BigColumn.RestoreDefaults".Translate()))
        {
            Settings.RestoreDefaults();
        }

        listing.End();
    }

    // The game calls this when the settings window closes.
    public override void WriteSettings()
    {
        base.WriteSettings();
        Columns.UpdateRings();
    }
}
