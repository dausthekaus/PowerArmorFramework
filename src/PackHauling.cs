using HarmonyLib;
using Meitou.Data.Fcs;
using Meitou.Simulation.Items;
using Meitou.Simulation.Production;

namespace PowerArmorFramework;

// Meitou normally excludes every container from the loose goods a hauler can carry.
// Keep that rule for personal gear, loaded bags and unrelated machines.
internal static class PackHauling
{
    internal static void Install(Harmony harmony, Action<string> warn)
    {
        var type = typeof(ProductionSystem);
        var accepted = AccessTools.Method(type, "Accepted", [typeof(Machine), typeof(ItemInstance)]);
        var made = AccessTools.Method(type, "IsCarriedMade", [typeof(ItemInstance), typeof(Machine)]);
        var carried = AccessTools.Method(type, "CarriedMade", [typeof(Inventory), typeof(Machine)]);
        if (accepted?.ReturnType != typeof(bool) ||
            (made?.ReturnType != typeof(bool) && carried?.ReturnType != typeof(IEnumerable<ItemInstance>)))
        {
            warn("Backpack hauling unavailable on this client. Store packs manually.");
            return;
        }
        harmony.Patch(accepted, postfix: new HarmonyMethod(typeof(PackHauling), nameof(Accept)));
        if (made?.ReturnType == typeof(bool))
            harmony.Patch(made, postfix: new HarmonyMethod(typeof(PackHauling), nameof(Output)));
        else // Older clients filter the worker's inventory inline.
            harmony.Patch(carried, postfix: new HarmonyMethod(typeof(PackHauling), nameof(Outputs)));
    }

    private static bool Empty(ItemInstance item) =>
        item is { Type: FcsRecordType.Container, Section: "main" or "backpack_content",
            LockedOn: false, Quantity: 1, Contents.Items.Count: 0 };

    private static void Accept(Machine __0, ItemInstance __1, ref bool __result)
    {
        if (__0.Data.Id == ArmorWorkbench.PackBin)
            __result = !__0.Closed && Empty(__1) && __0.Data.Accepts(__1.Record, __1.Type);
    }

    private static bool Made(Machine bench, ItemInstance item) =>
        Empty(item) && bench.Data.Craft?.Options.Any(o => o.Item == item.Record) == true;

    private static void Output(ItemInstance __0, Machine __1, ref bool __result)
    {
        if (__1.Data.Id == ArmorWorkbench.Building && __0.Type == FcsRecordType.Container)
            __result = Made(__1, __0);
    }

    private static void Outputs(Inventory __0, Machine __1, ref IEnumerable<ItemInstance> __result)
    {
        if (__1.Data.Id == ArmorWorkbench.Building)
            __result = __result.Concat(__0.All().Where(item => Made(__1, item)));
    }
}
