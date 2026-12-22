using System.Runtime.CompilerServices;
using Meitou.Data;
using Meitou.Modding;
using Meitou.Simulation;

namespace PowerArmorFramework;

/// <summary>Registers item records before data caches, then simulation and native UI extensions.</summary>
public sealed class PowerArmorMod : IMod, IModDataPhase
{
    // Dependency assemblies are shared, but each load has a distinct database.
    private static readonly ConditionalWeakTable<GameDatabase, List<(string Owner, string Folder, PackDefinition Pack)>> Pending = new();
    private ArmorCatalog? _catalog;

    public void EditData(ModDataContext context) => Pending.Add(context.Data, []);

    /// <summary>Call from the dependent's EditData. References are resolved in PAF's EditLateData.</summary>
    public static void Register(ModDataContext context, ArmourDefinition[]? armours = null, ModuleDefinition[]? modules = null)
    {
        if (!Pending.TryGetValue(context.Data, out var queue))
            throw new InvalidOperationException($"{context.Id}: call PowerArmorMod.Register during EditData after declaring power-armor-framework as a dependency.");
        queue.Add((context.Id, context.Folder, new(1, armours ?? [], modules ?? [])));
    }

    public void EditLateData(ModDataContext context)
    {
        if (!Pending.TryGetValue(context.Data, out var queue))
            throw new InvalidOperationException("PAF registration is closed for this database.");
        Pending.Remove(context.Data);
        var catalog = ArmorCatalog.Load(context.Folder, context.Data, context.Log);
        foreach (var (owner, folder, pack) in queue.OrderBy(p => p.Owner, StringComparer.Ordinal))
        {
            try { catalog.Register(pack, folder, context.Data); }
            catch (InvalidDataException e) { context.LogError($"Rejected PAF registration from {owner}: {e.Message}"); }
        }
        foreach (var record in ArmorWorkbench.Records(context.Data, catalog, context.Folder)) context.Apply(record);
        _catalog = catalog;
        context.Log($"Power Armor Workbench: {catalog.CraftPieces.Count} armor recipes, {catalog.BackpackCrafts.Count} backpacks, {catalog.Modules.Count} modules, 4 components.");
    }

    public void Initialize(ModContext context)
    {
        var catalog = _catalog ?? throw new InvalidOperationException("PAF data phase did not finish.");
        if (catalog.Modules.Any(m => m.Attribute == "Lockpicking")) LockpickSpeed.Install(context.Harmony, context.LogError);
        ArmorWeights.Install(context.Harmony, catalog);
        ArmorProtection.Install(context.Harmony, catalog, context.LogError);
        if (catalog.BackpackCrafts.Count > 0) PackHauling.Install(context.Harmony, context.LogError);
        CraftIcons.Install(context.Harmony, context.Data, catalog);
        var presenter = new ArmorPresenter(context.Enqueue, () => context.Tick);
        var ui = new ArmorUi(presenter, catalog, catalog.EnableTestKit);
        NativeModuleDrop.Install(context.Harmony, ui);
        context.AddSystem("modules", _ =>
        {
            var system = new ArmorSystem(catalog, context.Population.Items, context.LogError);
            presenter.Bind(system);
            return system;
        }, SystemAnchor.End);
        context.RegisterCommand("modules", new ArmorCommandCodec(), (world, command) =>
            world.Characters.TryResolveNext(command.Character, out int slot) && world.Characters.Cold(slot)?.IsPlayer == true);
        context.AddFrame(frame => { if (!frame.IsOpen("inventory")) ui.Close(); else ui.Pointer = frame.Pointer; });
        context.AddUi(ui);
        context.Log("Power Armor Framework ready: torso-sized grids and attribute modules. Open Inventory > Modules.");
    }
}
