using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Ui;
using Meitou.Game.Rendering.Ui;
using Meitou.Game.Ui;

namespace PowerArmorFramework;

// The native recipe list draws a button, a separate name label and a duration.
// Keep its hit area, scrolling and queue action intact and inset only the name.
internal static class CraftIcons
{
    private static FieldInfo? _player, _painter;
    private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal);

    internal static void Install(Harmony harmony, GameDatabase data, ArmorCatalog catalog)
    {
        var windows = typeof(UiHost).Assembly.GetType("Meitou.Game.Ui.ProductionWindows");
        if (windows is null) return;
        CraftDetails.Install(harmony, windows, catalog);
        var build = AccessTools.Method(windows, "AddCraftItems");
        _player = AccessTools.Field(windows, "<player>P");
        if (build is null || _player is null) return;
        _painter = AccessTools.Field(_player.FieldType, "UiPainter");
        if (_painter is null) return;
        foreach (var id in new[] { ArmorWorkbench.Processor, ArmorWorkbench.Servo, ArmorWorkbench.Frame, ArmorWorkbench.Plating })
            Files[id] = data.Find(id)!.Filenames["icon"];
        foreach (var module in catalog.Modules) Files[module.Record] = module.IconPath;
        harmony.Patch(build, postfix: new HarmonyMethod(typeof(CraftIcons), nameof(AfterRows)));
    }

    private static void AfterRows(object __instance, List<UiControl> __0)
    {
        if (_painter?.GetValue(_player?.GetValue(__instance)) is UiPainter painter)
            Decorate(__0, file => painter.IconReady(file));
    }

    internal static void Decorate(List<UiControl> controls, Func<string, bool> ready)
    {
        int count = controls.Count;
        for (int i = 0; i < count; i++)
        {
            var row = controls[i];
            if (!row.Name.StartsWith("craft-row-", StringComparison.Ordinal)
                || !(row.Action.StartsWith("craft-queue:", StringComparison.Ordinal) || row.Action.StartsWith("craft-focus:", StringComparison.Ordinal))
                || !Files.TryGetValue(row.Action[12..], out string? path) || !ready(path)) continue;
            int label = controls.FindIndex(i, c => c.Name == row.Name + "-name");
            if (label < 0) continue;
            var text = controls[label];
            var b = text.Bounds;
            float size = Math.Min(b.Height, row.Bounds.Height);
            if (size <= 0 || b.Width < 2 * size) continue;
            controls[label] = text with { Bounds = new(b.X + size + 3, b.Y, b.Width - size - 3, b.Height) };
            controls.Add(new("paf-icon-" + row.Name, "ImageBox", new(b.X, b.Y + (b.Height - size) / 2, size, size),
                "", "", "", true, new Dictionary<string, string> { ["ImageTexture"] = UiPainter.IconTexture(path) },
                Vector4.Zero, Pickable: false, Clip: text.Clip ?? row.Clip));
        }
    }
}
