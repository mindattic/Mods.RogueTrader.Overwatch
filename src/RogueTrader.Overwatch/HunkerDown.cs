using System;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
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

    public static void MarkUsed(BaseUnitEntity unit) => UsedThisBattle.Add(unit.UniqueId);

    public static void Reset(BaseUnitEntity unit) => UsedThisBattle.Remove(unit.UniqueId);
}

// The blueprint's AbilityEffectRunAction carries no actions of its own; casting it is what spends the once-per-battle use.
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
