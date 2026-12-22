using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.PatternAttack;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using UnityEngine;

namespace RogueTraderOverwatch;

// The Overwatch ability: a cone sized by the cursor, one shot per AP left at cast (at most 2): the enemy caught moving,
// then at once the next-closest one in the cone.
internal static class OverwatchCone
{
    public const string AbilityGuid = "b5855687981e4ba9a7dfc8c4af03229f";

    public const int MinRadius = 3;
    public const int NearAngle = 90;
    public const int FarAngle = 20;
    public const int MinReshotDistance = 2;

    public static bool IsOurs(AbilityData ability) => ability?.Blueprint?.AssetGuid == AbilityGuid;

    // A direct shot stays the better choice (RTO-T91): the shots are what the AP left after paying Overwatch's own
    // cost would have bought (that AP / its weapon's attack cost): fewer than shooting directly with the AP it held
    // (the same single shot at 1 AP, but conditional and with the snap-shot penalty), and never more than MaxShots: late-game AP would otherwise turn one cone into a wave-clearer, on both
    // sides. At least 1.
    public const int MaxShots = 2;

    public static int ShotsFor(BaseUnitEntity unit, int actionPoints, int castCost)
    {
        int cost = Math.Max(1, Abilities.RangedAttack(unit)?.CalculateActionPointCost() ?? 1);
        return Mathf.Clamp((actionPoints - Math.Max(0, castCost)) / cost, 1, MaxShots);
    }

    public static int RadiusFor(int distance, int range) => Mathf.Clamp(distance, MinRadius, Math.Max(MinRadius, range));

    public static AoEPattern ConeFor(int distance, int range)
    {
        int radius = RadiusFor(distance, range);
        int max = Math.Max(MinRadius, range);
        float t = max == MinRadius ? 1f : (radius - MinRadius) / (float)(max - MinRadius);
        int angle = Mathf.RoundToInt(Mathf.Lerp(NearAngle, FarAngle, t));
        return AoEPattern.Cone(angle, radius);
    }

    // The active overwatch is this buff: it carries the engine's AbilityEffectOverwatch, which spawns the zone and
    // ends it with the buff. Its rank is the shots left: the engine spends one per shot, drops the buff at zero and
    // saves it with the unit.
    public const string ShotsBuffGuid = "e5ce47452a6d47d78e88178f4ee7bba5";

    // The area effect that zone is (Overwatch_Area).
    public const string AreaGuid = "c4d1f0a27b0e4c5f9a3e6d18b2f7509c";

    public static Buff ShotsBuff(BaseUnitEntity unit) =>
        unit.Buffs.GetBuff(ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(ShotsBuffGuid));

    // Whether this is a live overwatch of ours, told by its zone, which also survives a reload.
    public static bool IsActive(PartOverwatch part) =>
        part?.Zone is { IsDisposed: false, IsEnded: false } zone && zone.Blueprint?.AssetGuid == AreaGuid;

    public static bool IsOurs(AbilityEffectOverwatch settings) => settings?.OwnerBlueprint?.AssetGuid == ShotsBuffGuid;

    // The Overwatch ability an active zone was cast with.
    public static AbilityData AbilityOf(PartOverwatch part) => part?.Zone?.Context?.SourceAbilityContext?.Ability;

    public static void Stop(BaseUnitEntity unit) => ShotsBuff(unit)?.Remove();

    internal sealed class Watch
    {
        public readonly Dictionary<string, CustomGridNodeBase> LastShotAt = new();
    }

    // Keyed by the overwatcher's UniqueId. Only the re-shot positions live here (not saved): after a
    // reload each enemy in the cone counts as not yet shot.
    public static readonly Dictionary<string, Watch> Watches = new();
    public static readonly Dictionary<string, int> PendingShots = new();

    public static void Log(Exception ex, string where) => PFLog.Mods.Exception(ex, "RogueTrader.Overwatch: " + where);
}

[HarmonyPatch(typeof(AbilityAoEPatternSettings), nameof(AbilityAoEPatternSettings.GetOrientedPattern))]
internal static class OverwatchCone_ResizeByCursor
{
    // One seam for both the targeting preview and the cast's own pattern (AbilityExecutionContext.Pattern), so the locked zone matches the preview.
    private static bool Prefix(AbilityAoEPatternSettings __instance, IAbilityDataProviderForPattern ability, CustomGridNodeBase casterNode, CustomGridNodeBase targetNode, bool coveredTargetsOnly, ref OrientedPatternData __result)
    {
        try
        {
            if (!OverwatchCone.IsOurs(ability?.Data) || casterNode == null || targetNode == null)
                return true;
            int distance = casterNode.CellDistanceTo(targetNode);
            var pattern = OverwatchCone.ConeFor(distance, ability.RangeCells);
            __result = AoEPatternHelper.GetOrientedPattern(ability, ability.Caster, pattern, __instance, casterNode, targetNode, __instance.CastOnSameLevel, true, coveredTargetsOnly, out _);
            if (ability.Caster is BaseUnitEntity previewUnit)
                AbilityOutline.ShowPreview(previewUnit, __result, AbilityOutline.OverwatchColor);
            return false;
        }
        catch (Exception ex)
        {
            OverwatchCone.Log(ex, "resizing the cone");
            return true;
        }
    }
}

[HarmonyPatch(typeof(UnitUseAbility), "OnStart")]
internal static class OverwatchCone_CaptureActionPoints
{
    // AP is read when the command starts, before UnitUseAbility spends the cost.
    private static void Prefix(UnitUseAbility __instance)
    {
        try
        {
            if (OverwatchCone.IsOurs(__instance.Ability) && __instance.Executor is BaseUnitEntity unit)
                OverwatchCone.PendingShots[unit.UniqueId] = unit.CombatState.ActionPointsYellow;
        }
        catch (Exception ex)
        {
            OverwatchCone.Log(ex, "reading action points");
        }
    }
}

// Overwatch_Ability's AbilityEffectRunAction carries no actions on purpose: this starts the overwatch, by giving the
// caster the shots buff ranked to its shot budget.
[HarmonyPatch(typeof(AbilityEffectRunAction), nameof(AbilityEffectRunAction.Apply))]
internal static class OverwatchCone_Start
{
    private static void Postfix(AbilityExecutionContext context)
    {
        try
        {
            if (!OverwatchCone.IsOurs(context?.Ability) || context.MaybeCaster is not BaseUnitEntity unit)
                return;
            // RTO-T177 diagnostic: whether a click on Overwatch even reaches its effect at all.
            PFLog.Mods.Log($"RogueTrader.Overwatch: diagnostic: Overwatch's effect reached for {unit.CharacterName}");
            if (!OverwatchCone.PendingShots.TryGetValue(unit.UniqueId, out int ap))
                ap = unit.CombatState.ActionPointsYellow;
            OverwatchCone.PendingShots.Remove(unit.UniqueId);
            OverwatchCone.Stop(unit);
            OverwatchCone.Watches[unit.UniqueId] = new OverwatchCone.Watch();
            int shots = OverwatchCone.ShotsFor(unit, ap, context.Ability.CalculateActionPointCost());
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(OverwatchCone.ShotsBuffGuid);
            var buff = unit.Buffs.Add(blueprint, context, new BuffDuration(null, BuffEndCondition.CombatEnd));
            if (buff != null && buff.Rank < shots)
                buff.AddRank(shots - buff.Rank);
        }
        catch (Exception ex)
        {
            OverwatchCone.Log(ex, "starting overwatch");
        }
    }
}

// UseFirstWeaponAbility fires GetFirstWeapon's attack, which is the melee weapon when a sword is in the main hand and
// a pistol in the off hand: fire the ranged weapon's attack, and while a shot is being taken the clone made for it.
[HarmonyPatch(typeof(AbilityEffectOverwatch), nameof(AbilityEffectOverwatch.GetAbilityOnTrigger))]
internal static class OverwatchCone_ShootWithRangedWeapon
{
    private static void Postfix(AbilityEffectOverwatch __instance, BaseUnitEntity owner, ref AbilityData __result)
    {
        try
        {
            if (OverwatchCone.IsOurs(__instance))
                __result = OverwatchCone_ChooseShots.Shot ?? Abilities.RangedAttack(owner) ?? __result;
        }
        catch (Exception ex)
        {
            OverwatchCone.Log(ex, "choosing the ranged weapon");
        }
    }
}

// Which enemies draw a shot. A triggered Overwatch shot is also an attack of opportunity: taking a shot in the spur of
// the moment because the chance presented itself, the same as a melee threat's free swing when something leaves its
// reach (Suppression's real shot is one too, flagged in Suppression.cs since it doesn't run through PartOverwatch).
// Flagging it (IsAttackOfOpportunity) lets talents and traits that key off that flag (CheckIfAttackOfOpportunityGetter)
// apply; and it spends from the same per-round reaction budget those melee threats draw from, so a unit that already
// reacted its allotment away this round can't also loose an Overwatch volley on top of it (RTO-T94).
[HarmonyPatch(typeof(PartOverwatch), nameof(PartOverwatch.TryTriggerAttack))]
internal static class OverwatchCone_ChooseShots
{
    private static readonly AccessTools.FieldRef<PartOverwatch, List<EntityRef<BaseUnitEntity>>> AttackedUnits =
        AccessTools.FieldRefAccess<PartOverwatch, List<EntityRef<BaseUnitEntity>>>("m_AttackedUnits");

    // The ability the shot being taken fires: a clone of the weapon's attack, flagged as an attack of opportunity.
    internal static AbilityData Shot;

    // What the postfix needs from before the shot: the last one removes the buff, the zone and the part.
    internal sealed class Attempt
    {
        public BaseUnitEntity Owner;
        public OverwatchCone.Watch Watch;
        public int Rank;
    }

    private static bool Prefix(PartOverwatch __instance, BaseUnitEntity target, out Attempt __state)
    {
        __state = null;
        try
        {
            if (!OverwatchCone.IsActive(__instance))
                return true;
            var owner = __instance.Owner;
            // RTO-T177 diagnostic: whether a queued Overwatch shot even reaches TryTriggerAttack at all.
            bool canReact = Abilities.CanMakeAttackOfOpportunity(owner);
            PFLog.Mods.Log($"RogueTrader.Overwatch: diagnostic: PartOverwatch.TryTriggerAttack reached for {owner.CharacterName}, CanMakeAttackOfOpportunity={canReact}");
            if (!canReact || OverwatchCone.ShotsBuff(owner) is not { Rank: > 0 } buff)
            {
                OverwatchCone.Stop(owner);
                return false;
            }
            if (!OverwatchCone.Watches.TryGetValue(owner.UniqueId, out var watch))
                OverwatchCone.Watches[owner.UniqueId] = watch = new OverwatchCone.Watch();

            if (watch.LastShotAt.TryGetValue(target.UniqueId, out var lastNode))
            {
                // Standing still (acting in place) or creeping under the minimum never draws a repeat shot.
                var here = (CustomGridNodeBase)target.CurrentUnwalkableNode;
                if (here == null || lastNode == null || here.CellDistanceTo(lastNode) < OverwatchCone.MinReshotDistance)
                    return false;
                if (AnyUnshotEnemyInZone(__instance, owner, watch))
                    return false;
            }
            // The engine never shoots the same unit twice; the rules above decide that here.
            AttackedUnits(__instance).Clear();

            var attack = Abilities.RangedAttack(owner);
            if (attack == null)
                return false;
            Shot = attack.Clone(isPreview: false);
            Shot.IsAttackOfOpportunity = true;
            // The reach penalty, worked out now: the last shot ends the zone before its attack rolls.
            int penalty = OverwatchDebuff.PenaltyOf(owner, __instance);
            EntityFact source = (EntityFact)OverwatchCone.AbilityOf(__instance)?.Fact ?? buff;
            if (penalty > 0)
                OverwatchDebuff.Pending[(owner.UniqueId, target.UniqueId)] = (-penalty, source, Time.time, Shot);
            __state = new Attempt { Owner = owner, Watch = watch, Rank = buff.Rank };
            return true;
        }
        catch (Exception ex)
        {
            Shot = null;
            OverwatchCone.Log(ex, "choosing an overwatch shot");
            return false;
        }
    }

    // True while the follow-up shot is being fired, so it doesn't chain a follow-up of its own.
    private static bool s_FollowingUp;

    private static void Postfix(PartOverwatch __instance, BaseUnitEntity target, Attempt __state)
    {
        if (__state == null)
            return;
        try
        {
            Shot = null;
            var owner = __state.Owner;
            var watch = __state.Watch;
            // The engine spends a rank only for a shot it really queued, and drops the buff with the last one.
            int left = OverwatchCone.ShotsBuff(owner)?.Rank ?? 0;
            bool fired = left < __state.Rank;
            PFLog.Mods.Log($"RogueTrader.Overwatch: diagnostic: PartOverwatch.TryTriggerAttack finished, fired={fired}, shots left={left}");
            if (!fired)
            {
                OverwatchDebuff.Pending.Remove((owner.UniqueId, target.UniqueId));
                return;
            }
            watch.LastShotAt[target.UniqueId] = (CustomGridNodeBase)target.CurrentUnwalkableNode;
            Abilities.SpentAttackOfOpportunity(owner);
            // A shot left: fire it at once at the next-closest enemy marked Overwatched (in this cone), not yet shot
            // at. With no such enemy it waits for the next trigger.
            if (left == 0 || s_FollowingUp)
                return;
            s_FollowingUp = true;
            try
            {
                foreach (var next in UnshotByDistance(__instance, owner, watch))
                {
                    __instance.TryTriggerAttack(next);
                    // Fired, or the overwatch ended (no reaction left); an enemy it can't target is passed over.
                    if (watch.LastShotAt.ContainsKey(next.UniqueId) || !OverwatchCone.IsActive(__instance))
                        break;
                }
            }
            finally
            {
                s_FollowingUp = false;
            }
        }
        catch (Exception ex)
        {
            OverwatchCone.Log(ex, "following up an overwatch shot");
        }
    }

    private static List<BaseUnitEntity> UnshotByDistance(PartOverwatch part, BaseUnitEntity owner, OverwatchCone.Watch watch)
    {
        var units = new List<BaseUnitEntity>();
        foreach (var unit in Game.Instance.State.AllBaseAwakeUnits)
            if (IsUnshotEnemyInZone(part, owner, watch, unit))
                units.Add(unit);
        return units.OrderBy(u => (u.Position - owner.Position).sqrMagnitude).ToList();
    }

    private static bool AnyUnshotEnemyInZone(PartOverwatch part, BaseUnitEntity owner, OverwatchCone.Watch watch)
    {
        foreach (var unit in Game.Instance.State.AllBaseAwakeUnits)
            if (IsUnshotEnemyInZone(part, owner, watch, unit))
                return true;
        return false;
    }

    private static bool IsUnshotEnemyInZone(PartOverwatch part, BaseUnitEntity owner, OverwatchCone.Watch watch, BaseUnitEntity unit) =>
        !unit.LifeState.IsDeadOrUnconscious && owner.IsEnemy(unit) && !watch.LastShotAt.ContainsKey(unit.UniqueId) && part.Contains(unit);
}
