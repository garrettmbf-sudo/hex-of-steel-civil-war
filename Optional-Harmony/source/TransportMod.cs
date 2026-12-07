using System;
using System.Reflection;
using HarmonyLib;

// Optional era guard. It can narrow the stock eligibility, never broaden it.
// Exact private faction codes prevent it from affecting the base game or other mods.
public sealed class TransportMod : GameModification
{
    private const string PatchId = "ana.hexofsteel.era-transport";
    private Harmony harmony;
    public TransportMod(Mod mod) : base(mod) {}
    public override void OnModInitialization(Mod mod)
    {
        if (harmony != null) return;
        var motor = FindGate("CanBeMotorized");
        var mech = FindGate("CanBeMechanized");
        if (motor == null || mech == null) {
            Log("ANA transport: unsupported game API; no changes applied.");
            return;
        }
        var limiter = new HarmonyMethod(typeof(TransportMod), nameof(RejectModernTransport));
        harmony = new Harmony(PatchId);
        try {
            harmony.Patch(motor, prefix:limiter);
            harmony.Patch(mech, prefix:limiter);
            Log("ANA transport: both period eligibility guards registered.");
        } catch (Exception ex) {
            OnModUnloaded();
            Log("ANA transport: disabled: " + ex.Message);
        }
    }
    public override void OnModUnloaded()
    {
        if (harmony == null) return;
        harmony.UnpatchAll(PatchId);
        harmony = null;
    }
    private static MethodInfo FindGate(string name)
    {
        var gate = typeof(Unit).GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
        return gate?.ReturnType == typeof(bool) ? gate : null;
    }
    public static bool RejectModernTransport(Unit __instance, ref bool __result)
    {
        var country = __instance?.Country;
        if (country != "ANA Union" && country != "ANA Confederacy") return true;
        __result = false;
        return false;
    }
}
