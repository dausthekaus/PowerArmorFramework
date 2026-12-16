using System.Numerics;
using HarmonyLib;
using Meitou.Game.Ui;
using Meitou.Simulation.Items;

namespace PowerArmorFramework;

// Meitou 0.31.1 handles held objects separately from extension pointer events.
// Intercept only releases within the open drawer. The simulation owns the item.
internal static class NativeModuleDrop
{
    private static ArmorUi? _drawer;
    internal static void Install(Harmony harmony, ArmorUi drawer)
    {
        var windows = typeof(UiHost).Assembly.GetType("Meitou.Game.Ui.InventoryWindows", true)!;
        harmony.Patch(AccessTools.Method(windows, "PlaceHeldAt", [typeof(Vector2)]),
            prefix: new HarmonyMethod(typeof(NativeModuleDrop), nameof(BeforePlace)));
        _drawer = drawer;
    }

    private static bool BeforePlace(Vector2 __0, ref HeldItemView? ___Held, long ___HeldSerial)
    {
        if (___Held is not { } held || _drawer is null || !_drawer.OverGrid(__0)) return true;
        if (_drawer.DropHeld(held, __0, ___HeldSerial)) ___Held = null;
        return false;
    }
}
