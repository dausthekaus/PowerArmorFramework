using HarmonyLib;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Locks;

namespace PowerArmorFramework;

internal static class LockpickSpeed
{
    internal const int PercentPerPoint = 2;

    internal static void Install(Harmony harmony, Action<string> warn)
    {
        // Skill affects success odds. The shared pick timer advances independently.
        var roll = AccessTools.Method(typeof(Lockpicking), "Roll",
            [typeof(World), typeof(CharacterCold), typeof(LockState), typeof(ulong), typeof(float)]);
        if (roll is null)
        {
            warn("Lockpicking.Roll signature changed. Lockpicking skill bonuses still apply, but picking speed is unchanged.");
            return;
        }
        harmony.Patch(roll, prefix: new HarmonyMethod(typeof(LockpickSpeed), nameof(Advance)));
    }

    // Scale only this picker's time contribution, never the lock's shared retry deadline.
    private static void Advance(CharacterCold __1, ref float __4)
    {
        if (__1.Stats is not { } stats) return;
        foreach (var effect in stats.Modifiers.All)
            if (effect.Key == ArmorSystem.ModifierKey && effect.Stat == StatsEnumerated.Lockpicking)
            {
                __4 *= 1 + effect.Amount * PercentPerPoint / 100f;
                return;
            }
    }
}
