using BigColumn.DevTools;
using BigColumn.Logic;
using UnityEngine;
using Verse;

namespace BigColumn;

// The mod's settings: loads them at startup and draws the content of their window. HarmonyInit applies the patches.
// The game uses this class's name in the settings file's name: renaming it would reset the players' settings.
public class BigColumnMod : Mod
{
    // The player's settings, which the game saves.
    private static BigColumnSettings playerSettings;

    // The settings of the test tools, never saved. Null when they are not used.
    private static BigColumnSettings testSettings;

    // The settings that apply now: the only way to read them.
    public static BigColumnSettings Settings => testSettings ?? playerSettings;

    public BigColumnMod(ModContentPack content) : base(content)
    {
        playerSettings = GetSettings<BigColumnSettings>();
    }

    // Replaces the settings that apply, until DropTestSettings.
    internal static void UseTestSettings(int reachTiles)
    {
        testSettings = new BigColumnSettings { ReachTiles = reachTiles };
        Columns.UpdateRings();
    }

    internal static void DropTestSettings()
    {
        if (testSettings != null)
        {
            testSettings = null;
            Columns.UpdateRings();
        }
    }

    public override string SettingsCategory() => "BigColumn.SettingsCategory".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        // This window shows and changes the player's settings, not those of a test.
        TestToolsWindow.EndTest();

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

        if (Prefs.DevMode)
        {
            listing.GapLine();
            TestToolsWindow.DoOpenButton(listing);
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
