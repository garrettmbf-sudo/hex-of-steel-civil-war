using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using HarmonyLib;
using UnityEngine;

// Cosmetic correction only. Native facing values, saves and other scenarios are untouched.
public sealed class CounterIdentityMod : GameModification
{
    const string PatchId = "ana.hexofsteel.counteridentity";
    static readonly HashSet<UnitGO> tracked = new HashSet<UnitGO>();
    static readonly HashSet<string> knownKeys = ReadKeys();
    Harmony harmony;
    public CounterIdentityMod(Mod mod) : base(mod) {}

    static HashSet<string> ReadKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        using (var input = typeof(CounterIdentityMod).Assembly.GetManifestResourceStream("CounterIdentity.Keys.txt")) {
            if (input == null) return keys;
            using (var reader = new StreamReader(input)) {
                string line;
                while ((line = reader.ReadLine()) != null) if (line.Length > 0) keys.Add(line);
            }
        }
        return keys;
    }

    public static bool InScope(string title, string country, string unitName, string spriteName)
    {
        return (title == "ANA - Chickamauga 1863 - Union" || title == "ANA - Chickamauga 1863 - Confederate")
            && (country == "ANA Union" || country == "ANA Confederacy")
            && !string.IsNullOrEmpty(unitName)
            && knownKeys.Contains(country + "\t" + unitName)
            && string.Equals(spriteName, country + " " + unitName, StringComparison.Ordinal);
    }

    public override void OnModInitialization(Mod mod)
    {
        if (harmony != null) return;
        var target = AccessTools.Method(typeof(UnitGO), "SetUnitRotation", Type.EmptyTypes);
        if (target == null || target.ReturnType != typeof(void)) {
            Debug.Log("ANA Counter Identity: SDK signature differs; stock facing retained.");return;
        }
        try {
            harmony = new Harmony(PatchId);
            harmony.Patch(target, postfix: new HarmonyMethod(typeof(CounterIdentityMod), "KeepReadable"));
            Debug.Log("ANA Counter Identity: readable counter facing registered for the two local Chickamauga scenarios.");
        } catch (Exception ex) {
            OnModUnloaded();Debug.Log("ANA Counter Identity: stock facing retained: " + ex.Message);
        }
    }

    static void KeepReadable(UnitGO __instance)
    {
        if (__instance == null || __instance.unit == null || __instance.unitSprite == null) return;
        var sprite = __instance.unitSprite.sprite;
        var game = GameData.Instance;
        if (game == null || game.map == null || game.isFromMapEditor || game.isPBEM
            || MultiplayerManager.IsRealtimeMultiplayer() || sprite == null
            || !InScope(game.map.ScenarioName,__instance.unit.Country,__instance.unit.Name,sprite.name)) return;
        var transform = __instance.unitSprite.transform;
        tracked.Add(__instance);
        transform.rotation = Quaternion.identity;
    }

    public override void OnModUnloaded()
    {
        if (harmony != null) harmony.UnpatchAll(PatchId);
        harmony = null;
        // Recompute from the CURRENT native facing after unpatching; never restore cached angles.
        var native = AccessTools.Method(typeof(UnitGO), "SetUnitRotation", Type.EmptyTypes);
        if (native != null) foreach (var owner in tracked) {
            if (owner == null || owner.unit == null || owner.unitSprite == null || owner.unitSprite.sprite == null) continue;
            string key = owner.unit.Country + "\t" + owner.unit.Name;
            if (!knownKeys.Contains(key) || owner.unitSprite.sprite.name != owner.unit.Country + " " + owner.unit.Name) continue;
            try { native.Invoke(owner, null); }
            catch (Exception ex) { Debug.Log("ANA Counter Identity: native facing refresh skipped: " + ex.Message); }
        }
        tracked.Clear();
    }
}
