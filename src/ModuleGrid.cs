using System.Text.Json;
using Meitou.Data.Save;
using Meitou.Simulation.Items;
using Meitou.Simulation.Saving;

namespace PowerArmorFramework;

internal sealed record StoredModule(SaveItem Item, int Width, int Height, int StolenFaction, bool SwitchedOff = false,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool RecoveryOnly = false);
internal sealed record SavedGrid(int FormatVersion, bool KitGranted, StoredModule[] Modules, int Revision = 0);

/// <summary>Character-owned module storage. Unknown records retain their saved cells until their pack returns.</summary>
internal sealed class ModuleGrid
{
    internal bool KitGranted { get; set; }
    internal int Revision { get; set; }
    internal List<StoredModule> Modules { get; } = [];
    internal string Message { get; set; } = "select";

    internal bool Fits(int x, int y, int width, int height, StoredModule? ignore = null) =>
        x >= 0 && y >= 0 && width is > 0 and <= ArmorCatalog.MaxModuleSize && height is > 0 and <= ArmorCatalog.MaxModuleSize
        && x <= ArmorCatalog.MaxGridSize - width && y <= ArmorCatalog.MaxGridSize - height
        && Modules.All(m => ReferenceEquals(m, ignore) || x >= m.Item.X + m.Width || m.Item.X >= x + width
            || y >= m.Item.Y + m.Height || m.Item.Y >= y + height);

    internal static StoredModule Store(ItemInstance item, int x, int y)
    {
        var copy = item.WithQuantity(1);
        copy.Saved = item.Saved;
        copy.Section = "main";
        copy.Rotated = false;
        copy.X = x;
        copy.Y = y;
        var inventory = new Inventory(ArmorCatalog.MaxGridSize, ArmorCatalog.MaxGridSize);
        inventory.Items.Add(copy);
        return new StoredModule(SavedKit.FromInventory(inventory).Single(), copy.Width, copy.Height, item.StolenFrom);
    }

    internal static ItemInstance? Restore(StoredModule stored, ItemFactory factory)
    {
        var result = SavedKit.ToInventory([stored.Item], factory).Items.SingleOrDefault();
        if (result is not null) result.StolenFrom = stored.StolenFaction;
        return result;
    }

    internal string Save() => JsonSerializer.Serialize(new SavedGrid(1, KitGranted, Modules.ToArray(), Revision), ArmorCatalog.Json);

    internal static ModuleGrid Load(string? json)
    {
        var grid = new ModuleGrid();
        if (string.IsNullOrEmpty(json)) return grid;
        var saved = JsonSerializer.Deserialize<SavedGrid>(json, ArmorCatalog.Json)
            ?? throw new InvalidDataException("Empty module save.");
        if (saved.FormatVersion != 1 || saved.Modules is null || saved.Modules.Length > ArmorCatalog.MaxGridSize * ArmorCatalog.MaxGridSize || saved.Revision < 0)
            throw new InvalidDataException("Unsupported module save.");
        foreach (var module in saved.Modules)
        {
            if (module?.Item is not { } item || string.IsNullOrWhiteSpace(item.BaseId)
                || item.Quantity != 1 || item.Section != "main" || item.Contents is not null
                || !float.IsFinite(item.Quality) || !float.IsFinite(item.Charges)
                || !grid.Fits(item.X, item.Y, module.Width, module.Height))
                throw new InvalidDataException("Invalid or overlapping saved module.");
            grid.Modules.Add(module);
        }
        grid.KitGranted = saved.KitGranted;
        grid.Revision = saved.Revision;
        return grid;
    }
}
