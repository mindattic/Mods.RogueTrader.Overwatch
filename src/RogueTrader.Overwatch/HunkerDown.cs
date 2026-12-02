using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Combat;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View.Covers;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using RogueTrader.Shared;

namespace RogueTraderOverwatch;

// Hunker Down: 1 AP, ends the caster's turn, once per battle (RTO-T110, registered here by RTO-T171). Skipping
// the next turn (RTO-T172), the Deflection buff (RTO-T121) and the HP regen by cover (RTO-T120) build on this.
// Kept out of Abilities.All/IsOurs like Hustle: that set also scopes Abilities_ActionPointCostByWeaponSize,
// which would otherwise tax Hunker Down a Heavy-weapon AP surcharge it was never meant to have.
internal static class HunkerDown
{
    public const string AbilityGuid = "daa402237ef34ecbbe67ef1d6f518d97";

    public static bool IsOurs(BlueprintAbility blueprint) => blueprint?.AssetGuid == AbilityGuid;

    public static bool IsOurs(AbilityData ability) => IsOurs(ability?.Blueprint);

    // Units that have used Hunker Down in this battle. Keyed by UniqueId, cleared on (re)joining or leaving
    // combat so a unit who leaves and returns - or a reinforcement who joins mid-fight - gets it again.
    public static readonly HashSet<string> UsedThisBattle = new();

    public static bool IsEligible(MechanicEntity caster) =>
        caster is BaseUnitEntity unit && !UsedThisBattle.Contains(unit.UniqueId);

    // Units whose next own turn is skipped (RTO-T172): set on cast, consumed at that unit's next turn start,
    // cleared with UsedThisBattle on joining or leaving combat so a stale mark never eats a later battle's turn.
    public static readonly HashSet<string> SkipNextTurn = new();

    // Units still hunkered (RTO-T120): set on cast, broken by any real damage (no heal), and ended with the
    // cover heal at the start of the first own turn after the skipped one.
    public static readonly HashSet<string> Hunkered = new();

    // Operative is the engine's "Adept" career path (AdeptCareerPath, display name "Operative").
    public const string OperativeCareerPathGuid = "1529e5a0e7844bf3bb8d0cc0501264d4";

    // +10 Deflection while hunkered (RTO-T121): HunkerDown_Buff's WarhammerArmorBonus, added on cast and removed
    // whenever the hunker ends (return with the heal, damage, joining or leaving combat).
    public const string BuffGuid = "40db50c287f94e919f4c4c4e05776624";

    public static BlueprintBuff Buff => ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(BuffGuid);

    public static void AddBuff(BaseUnitEntity unit)
    {
        var blueprint = Buff;
        if (blueprint != null && unit.Buffs.GetBuff(blueprint) == null)
            unit.Buffs.Add(blueprint, unit);
    }

    public static void RemoveBuff(BaseUnitEntity unit)
    {
        var blueprint = Buff;
        if (blueprint != null)
            unit.Buffs.GetBuff(blueprint)?.Remove();
    }

    // Ends the hunkered state without a heal (damage taken, or the battle reset).
    public static void Break(BaseUnitEntity unit)
    {
        Hunkered.Remove(unit.UniqueId);
        RemoveBuff(unit);
    }

    public static void MarkUsed(BaseUnitEntity unit)
    {
        UsedThisBattle.Add(unit.UniqueId);
        SkipNextTurn.Add(unit.UniqueId);
        Hunkered.Add(unit.UniqueId);
        AddBuff(unit);
    }

    public static void Reset(BaseUnitEntity unit)
    {
        UsedThisBattle.Remove(unit.UniqueId);
        SkipNextTurn.Remove(unit.UniqueId);
        Break(unit);
    }

    // The best cover on any of the unit's four sides (non-directional: the hunkering unit braces against the
    // whole field). LosCalculations.GetCoverType ranks Half above Full, so this walks the sides itself.
    public static LosCalculations.CoverType CoverAt(BaseUnitEntity unit)
    {
        var node = (CustomGridNodeBase)unit.CurrentUnwalkableNode;
        if (node == null)
            return LosCalculations.CoverType.None;
        var best = LosCalculations.CoverType.None;
        for (int direction = 0; direction < 4; direction++)
        {
            var cover = (LosCalculations.CoverType)LosCalculations.GetCellCoverStatus(node, direction);
            if (cover == LosCalculations.CoverType.Full)
                return cover;
            if (cover == LosCalculations.CoverType.Half)
                best = cover;
        }
        return best;
    }

    public static bool IsOperative(BaseUnitEntity unit) =>
        unit.GetProgressionOptional()?.AllCareerPaths
            .Any(p => p.Rank > 0 && p.Blueprint?.AssetGuid == OperativeCareerPathGuid) == true;

    // Percent of max HP regained by cover: none 0, half 15, full 30; an Operative 25 and 45.
    public static int HealPercent(LosCalculations.CoverType cover, bool operative) => cover switch
    {
        LosCalculations.CoverType.Half => operative ? 25 : 15,
        LosCalculations.CoverType.Full => operative ? 45 : 30,
        _ => 0,
    };

    // Ends the hunker on the unit's return and regenerates HP by its current cover, through the game's own heal
    // rule so the combat log and floating text show it.
    public static void EndWithHeal(BaseUnitEntity unit)
    {
        RemoveBuff(unit);
        if (!Hunkered.Remove(unit.UniqueId) || unit.LifeState.IsDead)
            return;
        var health = unit.GetHealthOptional();
        if (health == null)
            return;
        int percent = HealPercent(CoverAt(unit), IsOperative(unit));
        int amount = health.MaxHitPoints * percent / 100;
        if (amount > 0 && health.Damage > 0)
            Rulebook.Trigger(new RuleHealDamage(unit, unit, amount));
    }
}

// Any real damage taken while hunkered breaks the state at once: the cover heal never resolves (RTO-T120).
[HarmonyPatch(typeof(RuleDealDamage), nameof(RuleDealDamage.OnTrigger))]
internal static class HunkerDown_BreakOnDamage
{
    private static void Postfix(RuleDealDamage __instance)
    {
        try
        {
            if (__instance.IsFake || __instance.Result <= 0 || __instance.Target is not BaseUnitEntity victim)
                return;
            if (HunkerDown.Hunkered.Contains(victim.UniqueId))
                HunkerDown.Break(victim);
        }
        catch (Exception ex)
        {
            ModLog.Exception(ex, "breaking Hunker Down on damage");
        }
    }
}

// The blueprint's AbilityEffectRunAction carries no actions of its own; casting it is what spends the once-per-battle
// use and marks the caster's next turn to be skipped.
[HarmonyPatch(typeof(AbilityEffectRunAction), nameof(AbilityEffectRunAction.Apply))]
internal static class HunkerDown_MarkUsedOnCast
{
    private static void Postfix(AbilityExecutionContext context)
    {
        try
        {
            if (HunkerDown.IsOurs(context?.Ability) && context.MaybeCaster is BaseUnitEntity caster)
                HunkerDown.MarkUsed(caster);
        }
        catch (Exception ex)
        {
            ModLog.Exception(ex, "marking Hunker Down used");
        }
    }
}

// Skips the caster's next turn (RTO-T172). TurnController.StartUnitTurnInternal -> PrepareUnitForNewTurn calls
// PrepareForNewTurn once at the start of a unit's own turn (not for interrupt turns, and the join-combat calls
// happen while another unit holds the turn, so the CurrentUnit check filters those out). RequestEndTurn only
// sets TurnDataPart.EndTurnRequested; TurnController.Tick sees it and runs EndUnitTurn with the end requested,
// which interrupts any command the unit started meanwhile - the same path AutoEndTurnController and a
// helpless unit's missed turn take, so the turn ends cleanly without re-entering the turn controller here.
[HarmonyPatch(typeof(PartUnitCombatState), nameof(PartUnitCombatState.PrepareForNewTurn))]
internal static class HunkerDown_SkipNextTurn
{
    private static void Postfix(PartUnitCombatState __instance, bool isTurnBased, bool isInterruptTurn)
    {
        try
        {
            if (!isTurnBased || isInterruptTurn || __instance.Owner is not BaseUnitEntity unit)
                return;
            if (!HunkerDown.SkipNextTurn.Contains(unit.UniqueId) && !HunkerDown.Hunkered.Contains(unit.UniqueId))
            {
                // A Deflection buff with no hunker behind it (the sets are in memory, the buff is saved) is stale.
                HunkerDown.RemoveBuff(unit);
                return;
            }
            var turnController = Game.Instance?.TurnController;
            if (turnController == null || !turnController.TurnBasedModeActive || turnController.CurrentUnit != unit)
                return;
            // The skipped turn first; the turn after it is the return, where the cover heal resolves (RTO-T120).
            if (HunkerDown.SkipNextTurn.Remove(unit.UniqueId))
                turnController.RequestEndTurn();
            else
                HunkerDown.EndWithHeal(unit);
        }
        catch (Exception ex)
        {
            ModLog.Exception(ex, "skipping the turn after Hunker Down");
        }
    }
}

[HarmonyPatch(typeof(PartUnitCombatState), nameof(PartUnitCombatState.JoinCombat))]
internal static class HunkerDown_ResetOnJoinCombat
{
    private static void Prefix(PartUnitCombatState __instance)
    {
        try
        {
            if (__instance.Owner is BaseUnitEntity unit)
                HunkerDown.Reset(unit);
        }
        catch (Exception ex)
        {
            ModLog.Exception(ex, "resetting Hunker Down on join combat");
        }
    }
}

[HarmonyPatch(typeof(PartUnitCombatState), nameof(PartUnitCombatState.LeaveCombat))]
internal static class HunkerDown_ResetOnLeaveCombat
{
    private static void Postfix(PartUnitCombatState __instance)
    {
        try
        {
            if (__instance.Owner is BaseUnitEntity unit)
                HunkerDown.Reset(unit);
        }
        catch (Exception ex)
        {
            ModLog.Exception(ex, "resetting Hunker Down on leave combat");
        }
    }
}

// The blueprint's AbilityCasterHasNoFacts carries an empty fact list (so the stock check would always pass);
// scoped to Hunker Down's own ability only, this replaces it with the once-per-battle gate, the same pattern
// Hustle_FirstTurnOnly uses.
[HarmonyPatch(typeof(AbilityCasterHasNoFacts), nameof(AbilityCasterHasNoFacts.IsCasterRestrictionPassed))]
internal static class HunkerDown_OncePerBattle
{
    private static bool Prefix(AbilityCasterHasNoFacts __instance, MechanicEntity caster, ref bool __result)
    {
        if (!HunkerDown.IsOurs(__instance.OwnerBlueprint as BlueprintAbility))
            return true;
        try
        {
            __result = HunkerDown.IsEligible(caster);
            return false;
        }
        catch (Exception ex)
        {
            ModLog.Exception(ex, "Hunker Down once-per-battle check");
            return true;
        }
    }
}
