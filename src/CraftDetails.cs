using System.Collections;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Game.Ui;
using Meitou.Simulation.Production;

namespace PowerArmorFramework;

// The two crafting UIs share a pair of native lists (ingredients, details).
// Queue rows and previews without a Product skip the item tooltip callback.
internal static class CraftDetails
{
    private sealed record Detail(object Plain, object WithTip);
    private static readonly Dictionary<string, Detail[]> Rows = new(StringComparer.Ordinal);

    internal static void Install(Harmony harmony, Type windows, ArmorCatalog catalog)
    {
        var panelLine = AccessTools.Method(windows, "PanelLine", [typeof(TooltipLine)]);
        if (panelLine is not { IsStatic: true }) return;
        Rows.Clear();
        var tooltip = panelLine.ReturnType.GetProperty("Tooltip");
        foreach (var module in catalog.Modules)
        {
            var description = module.Description(catalog.Text);
            Rows[module.Record] = module.Details(catalog.Text).Select(row =>
            {
                var line = new TooltipLine(row.Label, row.Value ?? "");
                var plain = panelLine.Invoke(null, [line])!;
                var withTip = panelLine.Invoke(null, [line])!;
                if (tooltip?.CanWrite == true) tooltip.SetValue(withTip, description);
                return new Detail(plain, withTip);
            }).ToArray();
        }
        if (AccessTools.Method(windows, "BuildCraftOptionLines") is { } option)
            harmony.Patch(option, postfix: new HarmonyMethod(typeof(CraftDetails), nameof(Option)));
        if (AccessTools.Method(windows, "BuildCraftQueueLines") is { } queue)
            harmony.Patch(queue, postfix: new HarmonyMethod(typeof(CraftDetails), nameof(Queue)));
    }

    private static void Option(CraftOptionView __1, object __result) => Append(__1.Key, __result);

    private static void Queue(CraftView __1, int __2, object __result)
    {
        if ((uint)__2 < (uint)__1.Queue.Count) Append(__1.Queue[__2].Item1, __result);
    }

    // HudLine is private to Meitou. Its record equality keeps native item rows from appearing twice.
    private static void Append(string key, object result)
    {
        if (!Rows.TryGetValue(key, out var rows) || result is not ITuple { Length: 2 } panels
            || panels[1] is not IList details) return;
        foreach (var row in rows)
        {
            int index = details.IndexOf(row.Plain);
            if (index >= 0) details[index] = row.WithTip;
            else if (!details.Contains(row.WithTip)) details.Add(row.WithTip);
        }
    }
}
