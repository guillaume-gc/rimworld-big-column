using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace BigColumn.DevTools;

// Makes every colonist of the map ready to mine and to build, so that the tests show their result quickly.
public static class ColonistSetup
{
    // The hour at which a new game starts.
    private const int StartHour = 6;

    public static void Reset(Map map, bool showResult = false)
    {
        SetClockToMorning(map);

        List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
        foreach (Pawn colonist in colonists)
        {
            SetUp(colonist);
        }

        if (showResult)
        {
            int unableToMine = colonists.Count(colonist => !CanDo(colonist, WorkTypeDefOf.Mining));
            int unableToBuild = colonists.Count(colonist => !CanDo(colonist, WorkTypeDefOf.Construction));
            Messages.Message(
                "BigColumn.TestTools.ResetDone".Translate(colonists.Count, unableToMine, unableToBuild),
                MessageTypeDefOf.TaskCompletion, historical: false);
        }
    }

    public static bool AnyCanDo(Map map, WorkTypeDef workType) =>
        map.mapPawns.FreeColonistsSpawned.Any(colonist => CanDo(colonist, workType));

    // Interrupts what the colonists are doing, so that they look for work at once.
    public static void SendToWork(Map map)
    {
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned.ToList())
        {
            if (colonist.CurJob != null)
            {
                colonist.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }
    }

    private static bool CanDo(Pawn colonist, WorkTypeDef workType) =>
        colonist.workSettings != null && !colonist.WorkTypeIsDisabled(workType);

    private static void SetUp(Pawn colonist)
    {
        MakeAble(colonist);
        FillNeeds(colonist);

        if (colonist.Drafted)
        {
            colonist.drafter.Drafted = false;
        }

        if (colonist.timetable != null)
        {
            // The game's default schedule.
            colonist.timetable = new Pawn_TimetableTracker(colonist);
        }

        // The test site can be outside their allowed area.
        if (colonist.playerSettings != null)
        {
            colonist.playerSettings.AreaRestrictionInPawnCurrentMap = null;
        }

        MaximizeWork(colonist, WorkTypeDefOf.Mining, SkillDefOf.Mining);
        MaximizeWork(colonist, WorkTypeDefOf.Construction, SkillDefOf.Construction);
    }

    private static void MaximizeWork(Pawn colonist, WorkTypeDef workType, SkillDef skillDef)
    {
        if (CanDo(colonist, workType))
        {
            colonist.workSettings.SetPriority(workType, 1);
        }

        SkillRecord skill = colonist.skills?.GetSkill(skillDef);
        if (skill != null)
        {
            skill.Level = SkillRecord.MaxLevel;
        }
    }

    // Heals the colonist, and ends their mental state and stun.
    private static void MakeAble(Pawn colonist)
    {
        // Does not return the parts replaced by an artificial one.
        foreach (Hediff_MissingPart missingPart in colonist.health.hediffSet.GetMissingPartsCommonAncestors().ToList())
        {
            colonist.health.RestorePart(missingPart.Part);
        }

        // Wounds, illnesses, blood loss, addictions. The game marks what cannot be cured, such as the effects of genes.
        foreach (Hediff hediff in colonist.health.hediffSet.hediffs.ToList())
        {
            bool isCurable = hediff.def.isBad && hediff.def.everCurableByItem;
            bool isBodyPart = hediff.def.countsAsAddedPartOrImplant || hediff is Hediff_AddedPart or Hediff_MissingPart;

            // Removing one can remove others.
            if (isCurable && !isBodyPart && colonist.health.hediffSet.hediffs.Contains(hediff))
            {
                colonist.health.RemoveHediff(hediff);
            }
        }

        colonist.MentalState?.RecoverFromState();
        colonist.stances?.stunner?.StopStun();
    }

    // Fills every need: food, rest, recreation, and those that DLCs or other mods add.
    private static void FillNeeds(Pawn colonist)
    {
        if (colonist.needs == null)
        {
            return;
        }

        foreach (Need need in colonist.needs.AllNeeds)
        {
            need.CurLevelPercentage = 1f;
        }
    }

    // Sets the clock to 6 in the morning of the same day, so that colonists work instead of sleeping. It moves the date of
    // the game's start, not the ticks counted since: going back on these would leave cooldowns and cached values in the
    // future, and block them for hours.
    private static void SetClockToMorning(Map map)
    {
        TickManager tickManager = Find.TickManager;
        int ticksSinceMorning = GenLocalDate.DayTick(map) - StartHour * GenDate.TicksPerHour;
        int gameStartTick = tickManager.gameStartAbsTick - ticksSinceMorning;

        // The game takes 0 for "not set".
        tickManager.gameStartAbsTick = gameStartTick == 0 ? 1 : gameStartTick;
    }
}
