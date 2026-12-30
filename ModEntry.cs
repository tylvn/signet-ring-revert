using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;

namespace SignetRingRevert;

/// <summary>
/// Reverts the v0.110.0 nerf to Nonupeipe's Ancient relic "Signet Ring" (SIGNET_RING):
/// upon pickup it grants 999 Gold again instead of 888.
///
/// The vanilla description in every language uses the {Gold} dynamic-variable placeholder,
/// so restoring the GoldVar to 999 automatically updates both the granted gold and the
/// displayed description without shipping any localization/pck assets.
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string ModId = "SignetRingRevert";
    public const int RevertedGold = 999;
    public const string GoldVarName = "Gold";

    private const string SignetRingTypeName = "MegaCrit.Sts2.Core.Models.Relics.SignetRing";
    private const int LayerCount = 3;

    public static Type? SignetRingType { get; private set; }

    public static void Initialize()
    {
        var harmony = new Harmony(ModId);
        var active = new List<string>();
        var failed = new List<string>();

        // Layer 1: restore the canonical GoldVar created by SignetRing.CanonicalVars.
        Apply("CanonicalVars", () =>
        {
            SignetRingType = FindSignetRingType()
                ?? throw new TypeLoadException("SignetRing (RelicModel) was not found in sts2.dll");

            MethodInfo getter = SignetRingType
                .GetProperty("CanonicalVars", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetGetMethod(nonPublic: true)
                ?? throw new MissingMethodException("SignetRing.CanonicalVars getter was not found");

            harmony.Patch(getter, postfix: new HarmonyMethod(typeof(RelicValuePatches), nameof(RelicValuePatches.CanonicalVarsPostfix)));
        }, active, failed);

        // Layer 2: guard the constructed DynamicVarSet (self-heals if another mod mutates it).
        Apply("DynamicVarsGuard", () =>
        {
            MethodInfo getter = typeof(RelicModel)
                .GetProperty("DynamicVars", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetGetMethod(nonPublic: true)
                ?? throw new MissingMethodException("RelicModel.DynamicVars getter was not found");

            harmony.Patch(getter, postfix: new HarmonyMethod(typeof(RelicValuePatches), nameof(RelicValuePatches.DynamicVarsPostfix)));
        }, active, failed);

        // Layer 3: last-chance check right before SignetRing.AfterObtained grants the gold.
        Apply("AfterObtainedGuard", () =>
        {
            MethodInfo? method = SignetRingType?.GetMethod(
                "AfterObtained",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);

            if (method == null)
                throw new MissingMethodException("SignetRing.AfterObtained was not found");

            harmony.Patch(method, prefix: new HarmonyMethod(typeof(RelicValuePatches), nameof(RelicValuePatches.AfterObtainedPrefix)));
        }, active, failed);

        if (failed.Count == 0)
        {
            Log.Info($"[SignetRingRevert] Active: {active.Count}/{LayerCount} protection layers ({string.Join(", ", active)}). Signet Ring gold = {RevertedGold}.", 2);
        }
        else
        {
            Log.Error($"[SignetRingRevert] Partially active: {active.Count}/{LayerCount} layers ({string.Join(", ", active)}); failed: {string.Join(", ", failed)}.", 2);
        }
    }

    private static void Apply(string name, Action install, List<string> active, List<string> failed)
    {
        try
        {
            install();
            active.Add(name);
        }
        catch (Exception ex)
        {
            failed.Add(name);
            Log.Error($"[SignetRingRevert] Could not install protection layer '{name}': {ex.GetType().Name}: {ex.Message}", 2);
        }
    }

    private static Type? FindSignetRingType()
    {
        Assembly assembly = typeof(RelicModel).Assembly;

        Type? direct = assembly.GetType(SignetRingTypeName, throwOnError: false);
        if (direct != null && typeof(RelicModel).IsAssignableFrom(direct))
            return direct;

        try
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (type.Name == "SignetRing" && typeof(RelicModel).IsAssignableFrom(type))
                    return type;
            }
        }
        catch (ReflectionTypeLoadException ex)
        {
            foreach (Type? type in ex.Types)
            {
                if (type != null && type.Name == "SignetRing" && typeof(RelicModel).IsAssignableFrom(type))
                    return type;
            }
        }

        return null;
    }
}

internal static class RelicValuePatches
{
    private static bool _canonicalVarMissingLogged;
    private static bool _runtimeVerifiedLogged;
    private static bool _selfHealLogged;

    public static void CanonicalVarsPostfix(IEnumerable<DynamicVar>? __result)
    {
        if (__result == null)
            return;

        bool foundGoldVar = false;
        foreach (DynamicVar variable in __result)
        {
            if (variable == null || variable.Name != ModEntry.GoldVarName)
                continue;

            foundGoldVar = true;
            if (variable.BaseValue != ModEntry.RevertedGold)
                variable.BaseValue = ModEntry.RevertedGold;
        }

        if (!foundGoldVar && !_canonicalVarMissingLogged)
        {
            _canonicalVarMissingLogged = true;
            Log.Warn($"[SignetRingRevert] CanonicalVars has no '{ModEntry.GoldVarName}' var (game changed?); relying on the DynamicVars guard.", 2);
        }
    }

    public static void DynamicVarsPostfix(RelicModel? __instance, DynamicVarSet? __result)
    {
        if (__instance == null || __result == null || !IsSignetRing(__instance))
            return;

        if (EnforceGoldVar(__result, out decimal previous) && !_selfHealLogged)
        {
            _selfHealLogged = true;
            Log.Warn($"[SignetRingRevert] Self-heal: SignetRing's Gold var was {previous}, restored to {ModEntry.RevertedGold}.", 2);
        }

        if (!_runtimeVerifiedLogged
            && __result.TryGetValue(ModEntry.GoldVarName, out DynamicVar? variable)
            && variable != null
            && variable.BaseValue == ModEntry.RevertedGold)
        {
            _runtimeVerifiedLogged = true;
            Log.Info($"[SignetRingRevert] Runtime check passed: SignetRing.DynamicVars.Gold = {variable.IntValue} ({ModEntry.RevertedGold} gold active).", 2);
        }
    }

    public static void AfterObtainedPrefix(RelicModel? __instance)
    {
        if (__instance == null)
            return;

        EnforceGoldVar(__instance.DynamicVars, out _);
    }

    private static bool EnforceGoldVar(DynamicVarSet vars, out decimal previous)
    {
        previous = 0m;

        if (!vars.TryGetValue(ModEntry.GoldVarName, out DynamicVar? variable) || variable == null)
            return false;

        if (variable.BaseValue == ModEntry.RevertedGold)
            return false;

        previous = variable.BaseValue;
        variable.BaseValue = ModEntry.RevertedGold;
        return true;
    }

    private static bool IsSignetRing(RelicModel relic)
    {
        Type? signetRingType = ModEntry.SignetRingType;
        return signetRingType != null
            ? relic.GetType() == signetRingType
            : relic.GetType().Name == "SignetRing";
    }
}
