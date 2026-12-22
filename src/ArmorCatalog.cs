using Meitou.Simulation.Items;
using System.Text.Json;
using System.Text.Json.Serialization;
using Meitou.Content;
using Meitou.Game.Ui;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Bodies;

namespace PowerArmorFramework;

public sealed record ArmourDefinition(string Id, string Name, string? Torso = null, int GridWidth = 4,
    int GridHeight = 4, string[]? Pieces = null, string[]? CraftPieces = null,
    bool ExclusiveCrafting = false, Dictionary<string, float>? PieceWeightsKg = null, int EnergyCapacity = 5,
    int StrengthPercent = 0, Dictionary<string, int>? PieceEnergy = null)
{
    public string[]? BackpackCrafts { get; init; }
}
internal sealed record TorsoDefinition(string Id, string Name, string Record, int Width, int Height, int EnergyCapacity, int StrengthPercent,
    IReadOnlyDictionary<string, int> PieceEnergy, IReadOnlySet<string> SetPieces)
{
    internal bool Contains(int x, int y, int width, int height) =>
        x >= 0 && y >= 0 && width > 0 && height > 0 && x <= Width - width && y <= Height - height;

    internal bool Contains(StoredModule module) => !module.RecoveryOnly && Contains(module.Item.X, module.Item.Y, module.Width, module.Height);
}
public sealed record ModuleDefinition(string Id, string Record, string Name, string Attribute, float Bonus,
    int Width, int Height, string Icon, int EnergyCost = 1, int EnergyGeneration = 0, int BonusPercent = 0)
{
    internal bool IsGenerator => Attribute == "Generator";
    internal bool ReducesWeight => Attribute == "WeightReduction";
    internal bool Bandages => Attribute == "Bandage";
    internal bool IsStat => !IsGenerator && !ReducesWeight && !Bandages;
    internal string PowerLabel(ArmorText text) => IsGenerator
        ? text.Format("generation", EnergyGeneration) : text.Format("cost", EnergyCost);
    private string Effect(ArmorText text, bool description) => Attribute switch
    {
        "Lockpicking" => text.Format("pickHint", Bonus, Bonus * LockpickSpeed.PercentPerPoint),
        "Bandage" => text.Format("bandageHint", Bonus),
        "Visor" => text.Format("visorHint", Bonus),
        "ImprovedServos" => text.Format("servoHint", Bonus),
        "WeightReduction" => text.Format("platesHint", Bonus),
        _ when !description && BonusPercent > 0 => text.Format("scaledHint", Bonus, BonusPercent, text[Attribute]),
        _ => text.Format(BonusPercent > 0 ? "scaledDescription" : "description", Bonus, text[Attribute], BonusPercent).TrimEnd('.')
    };
    internal string Tooltip(ArmorText text) =>
        (IsGenerator ? "" : Effect(text, false) + "\n") + PowerLabel(text) + "  •  " + text.Format("moduleSize", Width, Height);

    internal string Description(ArmorText text)
    {
        string purpose = text.Description(this) ?? (IsGenerator ? text.Format("generatorDescription", EnergyGeneration)
            : Effect(text, true) + ".");
        if (BonusPercent > 0) purpose += " " + text["baseNote"];
        return purpose + " " + text.Format("moduleFit", Width, Height);
    }

    // Meitou omits paragraph text from recipe previews. These short rows work in both layouts.
    internal IEnumerable<UiItemTooltipLine> Details(ArmorText text)
    {
        if (ReducesWeight) yield return new(text["weightEffect"], $"-{Bonus:0.#}%");
        else if (Bandages) yield return new(text["Bandage"], text.Format("bandageRate", Bonus));
        else if (IsStat)
        {
            yield return new(text[Stat.ToString()], BonusPercent > 0 ? text.Format("trainedBonus", Bonus, BonusPercent) : $"+{Bonus:0.#}");
            if (Attribute == "Lockpicking") yield return new(text["pickSpeed"], $"+{Bonus * LockpickSpeed.PercentPerPoint:0.##}%");
            if (Attribute == "Visor") yield return new(text["Crossbows"], $"+{Bonus:0.#}");
        }
        yield return IsGenerator ? new(text["powerOutput"], $"+{EnergyGeneration}")
            : new(text["powerDraw"], EnergyCost == 0 ? text["passive"] : EnergyCost.ToString());
        yield return new(text["gridSize"], $"{Width} × {Height}");
    }
    public StatsEnumerated Stat => Attribute switch
    {
        "Visor" => StatsEnumerated.Perception,
        "ImprovedServos" => StatsEnumerated.Strength,
        _ => Enum.Parse<StatsEnumerated>(Attribute)
    };
    public string IconPath { get; init; } = "";
}
internal sealed record PackDefinition(int FormatVersion, ArmourDefinition[] Armours, ModuleDefinition[] Modules, bool EnableTestKit = false);

/// <summary>Explicit record IDs opt gear in; only successfully loaded mods supply JSON packs.</summary>
internal sealed class ArmorCatalog(ArmorText text)
{
    internal ArmorText Text { get; } = text;
    internal bool EnableTestKit { get; set; }
    internal const int MaxGridSize = 8, MaxModuleSize = 4;
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true, WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate,
        IncludeFields = true
    };
    internal List<TorsoDefinition> Armours { get; } = [];
    internal HashSet<string> BackpackCrafts { get; } = new(StringComparer.Ordinal);
    internal List<string> CraftPieces { get; } = [];
    internal HashSet<string> ExclusivePieces { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, float> PieceWeightsKg { get; } = new(StringComparer.Ordinal);
    internal List<ModuleDefinition> Modules { get; } = [];
    private readonly Dictionary<string, TorsoDefinition> _torsos = new(StringComparer.Ordinal);

    internal ModuleDefinition? Module(string record) => Modules.Find(m => m.Record == record);

    internal TorsoDefinition? EquippedTorso(Inventory inventory)
    {
        var item = inventory.Items.FirstOrDefault(i => i.Section == "armour" && i.EquipmentSection == "armour");
        return item is { Quantity: > 0 } ? Torso(item.Record) : null;
    }

    internal TorsoDefinition? Torso(string record) => _torsos.GetValueOrDefault(record);

    internal static ArmorCatalog Load(string folder, GameDatabase data, Action<string> log)
    {
        var result = new ArmorCatalog(new ArmorText(folder, log: log));
        result.AddFile(Path.Combine(folder, "powerarmor.json"), data, framework: true, log: log);
        var install = GameInstall.Locate();
        if (install is null) return result;
        var found = ModList.Discover(install).ToDictionary(m => m.Name, StringComparer.Ordinal);
        foreach (string file in data.Files.Distinct(StringComparer.Ordinal))
        {
            if (!found.TryGetValue(ModList.DependencyName(file), out var mod)
                || Path.GetFullPath(mod.Folder) == Path.GetFullPath(folder)) continue;
            string path = Path.Combine(mod.Folder, "powerarmor.json");
            if (!File.Exists(path)) continue;
            try { result.AddFile(path, data); }
            catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
            { log($"Rejected power armour pack {path}: {e.Message}"); }
        }
        return result;
    }

    internal void AddFile(string path, GameDatabase data, bool framework = false, Action<string>? log = null)
    {
        var pack = JsonSerializer.Deserialize<PackDefinition>(File.ReadAllText(path), Json)
            ?? throw new InvalidDataException("Empty powerarmor.json.");
        if (pack.FormatVersion != 1 || pack.Armours is null || pack.Modules is null)
            throw new InvalidDataException("Expected formatVersion 1, armours and modules arrays.");
        string folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        if (framework)
        {
            // Install modules even when none of the supported armor mods are loaded.
            EnableTestKit = pack.EnableTestKit;
            Register(pack with { Armours = [] }, folder, data);
            foreach (var armor in pack.Armours)
            {
                if (armor?.Torso is { } torso && data.Find(torso) is null) continue;
                try { Register(pack with { Armours = [armor!], Modules = [] }, folder, data); }
                catch (InvalidDataException e) when (log is not null)
                { log($"Skipping incompatible armor {armor?.Id}: {e.Message}"); }
            }
        }
        else Register(pack, folder, data);
    }

    internal void Register(PackDefinition pack, string folder, GameDatabase data)
    {
        var ids = Armours.Select(a => a.Id).Concat(Modules.Select(m => m.Id)).ToHashSet(StringComparer.Ordinal);
        var torsos = new Dictionary<string, TorsoDefinition>(StringComparer.Ordinal);
        var packs = new HashSet<string>(StringComparer.Ordinal);
        var craft = new List<string>();
        var exclusive = new HashSet<string>(StringComparer.Ordinal);
        var weights = new Dictionary<string, float>(StringComparer.Ordinal);
        var records = Modules.Select(m => m.Record).ToHashSet(StringComparer.Ordinal);
        foreach (var armour in pack.Armours)
        {
            if (armour is null || string.IsNullOrWhiteSpace(armour.Id) || string.IsNullOrWhiteSpace(armour.Name)
                || !ids.Add(armour.Id) || armour.GridWidth is < 1 or > MaxGridSize
                || armour.GridHeight is < 1 or > MaxGridSize || armour.EnergyCapacity is < 0 or > 1000
                || armour.StrengthPercent is < 0 or > 100)
                throw new InvalidDataException($"Invalid or repeated armour '{armour?.Id}' (torso '{armour?.Torso}'): check ID, name, strength, energy and grid dimensions.");
            string? record = armour.Torso;
            if (armour.Pieces is { } pieces)
            {
                // Legacy 0.1/0.2 packs registered entire sets. Only their body record grants access.
                if (record is not null) throw new InvalidDataException("Specify either torso or legacy pieces.");
                foreach (var piece in pieces)
                {
                    if (string.IsNullOrWhiteSpace(piece) || data.Find(piece) is not { Type: FcsRecordType.Armour } part)
                        throw new InvalidDataException($"Invalid legacy armour piece: {piece}.");
                    if (part.GetInt("slot") != 5) continue;
                    if (record is not null) throw new InvalidDataException("Register each torso separately.");
                    record = piece;
                }
            }
            var energy = armour.PieceEnergy ?? new(StringComparer.Ordinal);
            foreach (var (id, value) in energy)
                if (value is < 1 or > 1000 || data.Find(id) is not { Type: FcsRecordType.Armour } accessory
                    || accessory.GetInt("slot") == 5)
                    throw new InvalidDataException($"Invalid accessory power for {id}.");
            if (string.IsNullOrWhiteSpace(record) || data.Find(record) is not { Type: FcsRecordType.Armour } torso
                || torso.GetInt("slot") != 5 || _torsos.ContainsKey(record)
                || !torsos.TryAdd(record, new(armour.Id, armour.Name, record, armour.GridWidth, armour.GridHeight, armour.EnergyCapacity,
                    armour.StrengthPercent, energy, (armour.CraftPieces ?? armour.Pieces ?? []).Append(record)
                        .Concat(energy.Keys).ToHashSet(StringComparer.Ordinal))))
                throw new InvalidDataException($"Missing, repeated or non-body torso record: {record}.");
            // Crafting is opt-in. An existing armor mod may have its own production chain.
            if (armour.CraftPieces is { } recipes)
            {
                foreach (string piece in recipes)
                {
                    if (string.IsNullOrWhiteSpace(piece) || data.Find(piece) is not { Type: FcsRecordType.Armour })
                        throw new InvalidDataException($"Unknown armor recipe: {piece}.");
                    if (armour.ExclusiveCrafting) exclusive.Add(piece);
                    if (!CraftPieces.Contains(piece) && !craft.Contains(piece)) craft.Add(piece);
                }
            }
            // Optional accessories may be absent in older releases of the same set.
            foreach (string id in armour.BackpackCrafts ?? [])
            {
                if (string.IsNullOrWhiteSpace(id)) throw new InvalidDataException("Empty backpack record ID.");
                if (data.Find(id) is not { } packItem) continue;
                if (packItem.Type != FcsRecordType.Container) throw new InvalidDataException($"Not a backpack: {id}.");
                packs.Add(id);
                if (armour.ExclusiveCrafting) exclusive.Add(id);
            }
            if (armour.PieceWeightsKg is { } overrides)
                foreach (var (id, kg) in overrides)
                {
                    if ((id != record && armour.CraftPieces?.Contains(id) != true)
                        || !float.IsFinite(kg) || kg <= 0 || PieceWeightsKg.ContainsKey(id) || !weights.TryAdd(id, kg))
                        throw new InvalidDataException($"Invalid or repeated armor weight for {id}.");
                }
        }
        var added = new List<ModuleDefinition>();
        foreach (var module in pack.Modules)
        {
            if (module is not null && !string.IsNullOrWhiteSpace(module.Record)
                && (records.Contains(module.Record) || data.Find(module.Record) is not null || ArmorWorkbench.Reserved(module.Record)))
                throw new InvalidDataException($"Module '{module.Id}' needs a new ITEM record, '{module.Record}' is already in use.");
            if (module is null || string.IsNullOrWhiteSpace(module.Id) || !ids.Add(module.Id)
                || string.IsNullOrWhiteSpace(module.Record)
                || string.IsNullOrWhiteSpace(module.Name) || !float.IsFinite(module.Bonus) || module.BonusPercent is < 0 or > 100
                || (module.IsGenerator
                    ? module.Bonus != 0 || module.BonusPercent != 0 || module.EnergyCost != 0 || module.EnergyGeneration is < 1 or > 1000
                    : module.Attribute is not ("Strength" or "Dexterity" or "Toughness" or "Athletics" or "Stealth" or "Lockpicking" or "Assassination"
                        or "Perception" or "MeleeAttack" or "MartialArts" or "Visor" or "ImprovedServos" or "WeightReduction" or "Bandage")
                        || (module.Attribute is "Lockpicking" or "Visor" or "ImprovedServos" or "WeightReduction" or "Bandage" && module.BonusPercent != 0)
                        || (module.ReducesWeight && module.Bonus >= 100)
                        || module.Bonus is <= 0 or > 100 || module.EnergyCost < (module.ReducesWeight ? 0 : 1) || module.EnergyCost > 1000 || module.EnergyGeneration != 0)
                || module.Width is < 1 or > MaxModuleSize || module.Height is < 1 or > MaxModuleSize
                || string.IsNullOrWhiteSpace(module.Icon) || Path.GetFileName(module.Icon) != module.Icon)
                throw new InvalidDataException($"Invalid or repeated module '{module?.Id}' ({module?.Record}): check ID, name, attribute '{module?.Attribute}', bonus, size, energy and icon.");
            records.Add(module.Record);
            string icon = Path.Combine(folder, "icons", module.Icon);
            if (!File.Exists(icon)) throw new InvalidDataException($"Missing module icon: {icon}.");
            added.Add(module with { Name = Text.Name(module), IconPath = Path.GetFullPath(icon) });
        }
        BackpackCrafts.UnionWith(packs);
        CraftPieces.AddRange(craft);
        ExclusivePieces.UnionWith(exclusive);
        foreach (var entry in weights) PieceWeightsKg.Add(entry.Key, entry.Value);
        Armours.AddRange(torsos.Values);
        Modules.AddRange(added);
        foreach (var (record, torso) in torsos) _torsos.Add(record, torso);
    }

    internal FcsRecord ItemRecord(ModuleDefinition module, GameRecord? visualReference = null)
    {
        var record = new FcsRecord { RecordType = FcsRecordType.Item, StringId = module.Record, Name = module.Name };
        if (visualReference is not null)
            foreach (var (key, value) in visualReference.Filenames) record.Filenames[key] = value;
        record.Ints["item function"] = 0;
        record.Ints["inventory footprint width"] = module.Width;
        record.Ints["inventory footprint height"] = module.Height;
        record.Ints["stackable"] = 1;
        record.Ints["value"] = 0;
        record.Floats["weight kg"] = 0;
        record.Bools["auto icon image"] = false;
        record.Filenames["icon"] = module.IconPath;
        record.Strings["description"] = module.Description(Text);
        return record;
    }
}
