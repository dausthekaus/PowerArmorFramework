using System.Runtime.CompilerServices;
using Meitou.Simulation.Items;
using HarmonyLib;
using Meitou.Data.Gameplay.Combat;

namespace PowerArmorFramework;

/// <summary>Meitou normally replaces the record weight of graded armor with one derived from coverage.</summary>
internal static class ArmorWeights
{
    private static IReadOnlyDictionary<string, float> _weights = new Dictionary<string, float>();

    // Keep the original item data intact. Only the equipped instance receives the temporary discount.
    private sealed record Reduction(Inventory Owner, string Torso, float Factor);
    private static readonly ConditionalWeakTable<ItemInstance, Reduction> Reductions = new();
    internal static bool Equipped(ItemInstance item) => item.Quantity > 0
        && !string.IsNullOrEmpty(item.EquipmentSection) && item.Section == item.EquipmentSection;
    internal static void Reduce(ItemInstance item, Inventory owner, string torso, float factor) =>
        Reductions.AddOrUpdate(item, new(owner, torso, factor));
    internal static void Reset(ItemInstance item) => Reductions.Remove(item);

    private static void ApplyReduction(ItemInstance __instance, ref float __result)
    {
        if (Reductions.TryGetValue(__instance, out var reduction) && Equipped(__instance)
            && reduction.Owner.Items.Contains(__instance)
            && reduction.Owner.Items.Any(i => i.Record == reduction.Torso && Equipped(i)))
            __result *= reduction.Factor;
    }

    internal static void Install(Harmony harmony, ArmorCatalog catalog)
    {
        _weights = catalog.PieceWeightsKg;
        if (catalog.Modules.Any(m => m.ReducesWeight))
            harmony.Patch(AccessTools.PropertyGetter(typeof(ItemInstance), nameof(ItemInstance.UnitWeight)),
                postfix: new HarmonyMethod(typeof(ArmorWeights), nameof(ApplyReduction)));
        if (_weights.Count == 0) return;
        harmony.Patch(AccessTools.Method(typeof(ArmourData), nameof(ArmourData.WeightAt), [typeof(int)]),
            postfix: new HarmonyMethod(typeof(ArmorWeights), nameof(Apply)));
    }

    private static void Apply(ArmourData __instance, ref float? __result)
    {
        if (_weights.TryGetValue(__instance.StringId, out float kg)) __result = kg;
    }
}
