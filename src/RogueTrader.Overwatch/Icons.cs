using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Modding;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using RogueTrader.Shared;
using UnityEngine;

namespace RogueTraderOverwatch;

// Loads Icons/<name>.png from the mod folder onto our blueprints, so icons need no Unity asset bundle.
[HarmonyPatch(typeof(OwlcatModification), nameof(OwlcatModification.ApplyContent))]
internal static class Icons
{
    // Blueprint guid -> icon file name; one icon may serve several blueprints.
    private static readonly Dictionary<string, string> Files = new()
    {
        ["27f7f769d0b94ab18fee0cde8a577a4d"] = "ReflexShot",
        ["b5855687981e4ba9a7dfc8c4af03229f"] = "Overwatch",
        ["e5ce47452a6d47d78e88178f4ee7bba5"] = "OverwatchShots",
        ["5db3949e7bf544bcb10cc3a2d51eb9ea"] = "Suppression",
        ["c6af42a8c37040a49f86559e80959c5f"] = "Suppressed",
        ["fb73730b0fdb4689939fed3edd2af32a"] = "Hustle",
        ["daa402237ef34ecbbe67ef1d6f518d97"] = "HunkerDown",
        // HunkerDown_Buff (+10 Deflection) shows the ability's icon (RTO-T176).
        ["40db50c287f94e919f4c4c4e05776624"] = "HunkerDown",
    };

    private static readonly AccessTools.FieldRef<BlueprintMechanicEntityFact, Sprite> IconField =
        AccessTools.FieldRefAccess<BlueprintMechanicEntityFact, Sprite>("m_Icon");

    // ApplyContent loads the mod's blueprints, after the entry point has run.
    private static void Postfix(OwlcatModification __instance)
    {
        if (__instance.Manifest?.UniqueName != "RogueTrader.Overwatch")
            return;
        var loaded = new Dictionary<string, Sprite>();
        foreach (var pair in Files)
        {
            string name = pair.Value;
            try
            {
                var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintMechanicEntityFact>(pair.Key);
                if (!loaded.TryGetValue(name, out var sprite))
                    loaded[name] = sprite = Sprites.FromPng(Path.Combine(__instance.Path, "Icons", name + ".png"));
                if (blueprint != null && sprite != null)
                    IconField(blueprint) = sprite;
            }
            catch (Exception ex)
            {
                ModLog.Exception(ex, "loading icon " + name);
            }
        }
    }
}
