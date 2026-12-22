using HarmonyLib;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Items;
using Meitou.Simulation.Weather;

namespace PowerArmorFramework;

internal static class ArmorProtection
{
    private static ArmorCatalog _catalog = null!;
    private static readonly ulong Salt = Rng.StableHash("power-armor-framework.stagger");

    internal static bool WaterEnabled { get; private set; }
    internal static bool StaggerEnabled { get; private set; }

    internal static void Install(Harmony harmony, ArmorCatalog catalog, Action<string> warn)
    {
        _catalog = catalog;
        // Meitou 0.44.1 batches weather events in an extra, trailing argument.
        Type[] water = [typeof(World), typeof(int), typeof(CharacterCold), typeof(MedicalState),
            typeof(RaceData), typeof(WeatherHere), typeof(bool), typeof(float)];
        WaterEnabled = Patch(typeof(WeatherSystem), "AcidUnderfoot", water, nameof(Seal), typeof(List<(int, int)>));
        StaggerEnabled = Patch(typeof(CombatSystem), "Stagger",
            [typeof(World), typeof(CombatSlot).MakeByRefType(), typeof(int), typeof(CharacterCold),
             typeof(bool), typeof(int), typeof(ulong), typeof(bool)], nameof(AllowStagger));

        bool Patch(Type type, string name, Type[] parameters, string prefix, Type? trailing = null)
        {
            var method = AccessTools.Method(type, name, parameters);
            if (method is null && trailing is not null)
                method = AccessTools.Method(type, name, [.. parameters, trailing]);
            if (method is null || method.ReturnType != typeof(void))
            {
                warn($"{type.Name}.{name} signature changed. PAF protection for {name} is disabled.");
                return false;
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(ArmorProtection), prefix));
            return true;
        }
    }

    internal static (int Percent, bool Sealed) Evaluate(Inventory inventory, TorsoDefinition torso)
    {
        bool helmet = false, legs = false, boots = false;
        foreach (var item in inventory.Items)
        {
            if (!ArmorWeights.Equipped(item) || !torso.SetPieces.Contains(item.Record)) continue;
            switch (item.Section)
            {
                case "head": helmet = true; break;
                case "legs": legs = true; break;
                case "boots": boots = true; break;
            }
        }
        return (20 + (helmet ? 10 : 0) + (legs ? 20 : 0) + (boots ? 10 : 0), helmet && legs && boots);
    }

    // Read live equipment at impact, even if the module panel has not refreshed yet.
    private static (int Percent, bool Sealed) Current(CharacterCold cold) =>
        cold is { IsPlayer: true, Inventory: { } inventory } && cold.Medical?.Dead != true
        && _catalog.EquippedTorso(inventory) is { } torso ? Evaluate(inventory, torso) : default;

    // Only change the water dose for this call. Meitou decides who is swimming or being carried.
    private static void Seal(CharacterCold __2, ref WeatherHere __5)
    {
        if (__5.AcidicWater > 0 && Current(__2).Sealed) __5 = __5 with { AcidicWater = 0 };
    }

    private static bool AllowStagger(World __0, ref CombatSlot __1, int __2, CharacterCold __3, int __5, ulong __6, bool __7)
    {
        int percent = Current(__3).Percent;
        if (percent == 0 || (__1.TargetSlot < 0 && !__3.InCombat && CharacterFacts.GettingUp(__3, __5))) return true;

        // Independent deterministic roll. Do not consume the game's stumble animation roll.
        ulong key = __0.Seed ^ Salt ^ Rng.Mix(Rng.Key(__0.Characters.IdOf(__2)));
        ulong hit = Rng.Mix(((ulong)(uint)__5 << 1) | (__7 ? 1UL : 0UL));
        return Rng.Float(Rng.Mix(key ^ hit ^ __6)) >= percent / 100f;
    }
}
