using Meitou.Modding;
using Meitou.Simulation;

namespace PowerArmorFramework;

/// <summary>Registers item records before data caches, then simulation and native UI extensions.</summary>
public sealed class PowerArmorMod : IMod, IModDataPhase
{
    public void EditData(ModDataContext context)
    {
        var catalog = ArmorCatalog.Load(context.Folder, context.Data, context.Log);
        foreach (var record in ArmorWorkbench.Records(context.Data, catalog, context.Folder)) context.Apply(record);
        context.Log($"Power Armor Workbench: {catalog.CraftPieces.Count} armor recipes, {catalog.Modules.Count} modules, 4 components.");
    }

    public void Initialize(ModContext context)
    {
        var catalog = ArmorCatalog.Load(context.Folder, context.Data, context.Log);
        ArmorWeights.Install(context.Harmony, catalog);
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
