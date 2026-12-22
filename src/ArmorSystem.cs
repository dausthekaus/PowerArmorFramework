using System.Text.Json;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Items;
using Meitou.Simulation.Saving;

namespace PowerArmorFramework;

internal sealed record CellView(string Record, string Name, string Icon, int X, int Y, int Width, int Height, string Bonus, bool Online, bool SwitchedOff);
internal sealed record AvailableView(string Record, string Name, string Icon, int Count, int StoredX = -1, int StoredY = -1, int Width = 0, int Height = 0);
internal readonly record struct BonusView(string Name, string Value);
internal sealed record ArmorView(CharacterId Character, string Name, TorsoDefinition Torso, int Revision, bool KitGranted,
    CellView[] Installed, AvailableView[] Available, BonusView[] Bonuses, string Message, int Used, int Capacity, int Demand);

/// <summary>All inventory and attribute changes happen in serial simulation phases, including paused commands.</summary>
internal sealed class ArmorSystem(ArmorCatalog catalog, ItemFactory factory, Action<string> log)
    : IWorldReady, IPausedCommandHandler, IStateHashed
{
    internal const string SaveKey = "power-armor-framework.grid.v1";
    internal const string ModifierKey = "power-armor-framework.modules";
    private static readonly TorsoDefinition NoTorso = new("", "", "", 0, 0, 0, 0,
        new Dictionary<string, int>(), new HashSet<string>());
    private readonly Dictionary<CharacterId, ModuleGrid> _grids = [];
    private readonly HashSet<ItemInstance> _lightened = [];
    private readonly HashSet<CharacterId> _broken = [];
    private Dictionary<CharacterId, ArmorView> _views = [];
    internal IReadOnlyDictionary<CharacterId, ArmorView> Views => Volatile.Read(ref _views);

    public void Ready(World world, bool fromSave) => Reconcile(world);

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands.OfType<ArmorCommand>()) Apply(world, command);
        Reconcile(world);
    }

    public void Schedule(World world) => Reconcile(world, world.TickSeconds);
    public void SlowWorld(World world) => Reconcile(world);

    private ModuleGrid? Grid(World world, CharacterId id)
    {
        if (_broken.Contains(id)) return null;
        if (_grids.TryGetValue(id, out var grid)) return grid;
        try
        {
            grid = ModuleGrid.Load(world.SaveFields.String(id, CharacterSaveRecord.Stats, SaveKey));
            _grids.Add(id, grid);
            return grid;
        }
        catch (Exception e) when (e is JsonException or InvalidDataException)
        {
            _broken.Add(id);
            log($"Keeping unreadable module data for {id} unchanged: {e.Message}");
            return null;
        }
    }

    internal void Apply(World world, ArmorCommand command)
    {
        if (world.Player.InCreation || !world.Characters.TryResolveNext(command.Character, out int slot)
            || world.Characters.Cold(slot) is not { IsPlayer: true, Inventory: { } inventory } cold
            || cold.Medical?.Dead == true || Grid(world, command.Character) is not { } grid) return;
        var torso = catalog.EquippedTorso(inventory) ?? NoTorso;
        if ((torso == NoTorso && command.Action != ModuleAction.Remove) || command.Torso != torso.Record
            || command.Revision != grid.Revision)
        {
            grid.Message = "stale";
            return;
        }
        bool changed = command.Action switch
        {
            ModuleAction.TestKit when catalog.EnableTestKit => GrantKit(inventory, grid),
            ModuleAction.Install or ModuleAction.InstallHeld => Install(world, inventory, grid, command, torso),
            ModuleAction.Toggle => Toggle(grid, command, torso),
            ModuleAction.Remove => ReturnModule(inventory, grid, Find(grid, command)),
            ModuleAction.Move => Move(grid, command, torso),
            _ => false
        };
        if (!changed) return;
        Save(world, command.Character, grid);
    }

    private static void Save(World world, CharacterId id, ModuleGrid grid)
    {
        grid.Revision++;
        world.SaveFields.SetString(id, CharacterSaveRecord.Stats, SaveKey, grid.Save());
    }

    private bool GrantKit(Inventory inventory, ModuleGrid grid)
    {
        if (grid.KitGranted) { grid.Message = "already"; return false; }
        // Pack larger footprints first so the default kit fits an empty 8×10 inventory.
        var items = catalog.Modules.OrderByDescending(m => m.Width * m.Height).Select(m => factory.Create(m.Record)).ToArray();
        var preview = inventory.Copy();
        if (items.Any(i => i is null) || items.Any(i => !preview.Add(i!.Copy())))
        { grid.Message = "space"; return false; }
        foreach (var item in items) inventory.Add(item!);
        grid.KitGranted = true;
        grid.Message = "received";
        return true;
    }

    // Installation order is persisted. Losing a generator never deletes or rearranges consumers.
    private sealed record Power(int Capacity, int Demand, int Used, Dictionary<StoredModule, ModuleDefinition> Online);

    private Power ResolvePower(IEnumerable<StoredModule> fitted, TorsoDefinition torso, Inventory inventory)
    {
        // A definition is shared by every copy, but each physical item draws its own power.
        var modules = fitted.Where(item => !item.SwitchedOff).Select(item => (Item: item, Definition: catalog.Module(item.Item.BaseId))).ToArray();
        int gearPower = inventory.Items.Where(ArmorWeights.Equipped).Select(i => i.Record)
            .Distinct(StringComparer.Ordinal).Sum(id => torso.PieceEnergy.GetValueOrDefault(id));
        int capacity = torso.EnergyCapacity + gearPower + modules.Sum(m => m.Definition?.EnergyGeneration ?? 0);
        int used = 0, demand = 0;
        var online = new Dictionary<StoredModule, ModuleDefinition>(ReferenceEqualityComparer.Instance);
        foreach (var (item, module) in modules)
        {
            if (module is null) continue;
            demand += module.EnergyCost;
            if (used + module.EnergyCost > capacity) continue;
            used += module.EnergyCost;
            online.Add(item, module);
        }
        return new(capacity, demand, used, online);
    }

    private bool Install(World world, Inventory inventory, ModuleGrid grid, ArmorCommand command, TorsoDefinition torso)
    {
        if (catalog.Module(command.Record) is not { } definition)
        { grid.Message = "unavailable"; return false; }
        bool fromHand = command.Action == ModuleAction.InstallHeld;
        ItemInstance? item;
        var seat = fromHand ? world.Players.SeatOf(command) : null;
        if (fromHand)
        {
            if (seat?.Held is not { } held || held.From != ItemOwner.Of(command.Character)
                || held.Actor != command.Character || !ReferenceEquals(held.Grid, inventory)
                || held.Section is not ("main" or "backpack_content")
                || held.Item.Quantity != 1 || held.Item.Record != command.Record
                || command.HeldSerial != seat.HeldSerial
                || AvailableItems(inventory).Contains(held.Item))
            { grid.Message = "wrongOwner"; return false; }
            item = held.Item;
        }
        else item = AvailableItems(inventory).FirstOrDefault(i => i.Record == command.Record && i.Quantity > 0);
        if (item is null) { grid.Message = "missing"; return false; }
        if (!torso.Contains(command.X, command.Y, definition.Width, definition.Height)
            || !grid.Fits(command.X, command.Y, definition.Width, definition.Height))
        { grid.Message = "fit"; return false; }
        var power = ResolvePower(grid.Modules.Where(torso.Contains), torso, inventory);
        if (definition.EnergyCost > 0 && power.Demand + definition.EnergyCost > power.Capacity)
        { grid.Message = "noPower"; return false; }
        var stored = ModuleGrid.Store(item, command.X, command.Y);
        if (stored.Width != definition.Width || stored.Height != definition.Height)
        { grid.Message = "size"; return false; }
        if (fromHand) seat!.Held = null;
        else if (!inventory.RemoveOne(item)) return false;
        grid.Modules.Add(stored);
        grid.Message = "installed";
        return true;
    }

    private bool Toggle(ModuleGrid grid, ArmorCommand command, TorsoDefinition torso)
    {
        var stored = Find(grid, command);
        if (stored is null || !torso.Contains(stored) || catalog.Module(command.Record) is null)
        { grid.Message = "unavailable"; return false; }
        // Keep the same position in the power queue. The next reconciliation handles any shortage.
        grid.Modules[grid.Modules.IndexOf(stored)] = stored with { SwitchedOff = !stored.SwitchedOff };
        grid.Message = stored.SwitchedOff ? "enabled" : "disabled";
        return true;
    }

    private bool ReturnModule(Inventory inventory, ModuleGrid grid, StoredModule? stored)
    {
        if (stored is null || ModuleGrid.Restore(stored, factory) is not { } item)
        { grid.Message = "unavailable"; return false; }
        if (!inventory.Copy().Add(item.Copy()))
        { grid.Message = "full"; return false; }
        if (!inventory.Add(item)) return false;
        grid.Modules.Remove(stored);
        grid.Message = "removed";
        return true;
    }

    // Returning a copy and clearing its slot are a single serial operation, as for manual removal.
    private void Detach(World world, CharacterId id, Inventory inventory, ModuleGrid grid)
    {
        if (world.Player.InCreation || !grid.Modules.Any(m => !m.RecoveryOnly)) return;
        for (int i = grid.Modules.Count - 1; i >= 0; i--)
        {
            var stored = grid.Modules[i];
            if (stored.RecoveryOnly) continue;
            if (!ReturnModule(inventory, grid, stored))
                grid.Modules[i] = stored with { RecoveryOnly = true };
        }
        grid.Message = grid.Modules.Count == 0 ? "returned" : "pending";
        Save(world, id, grid);
    }

    private AvailableView Recovery(StoredModule m) =>
        new(m.Item.BaseId, catalog.Module(m.Item.BaseId)?.Name ?? catalog.Text["unavailable"],
            "", 1, m.Item.X, m.Item.Y, m.Width, m.Height);

    private static bool Move(ModuleGrid grid, ArmorCommand command, TorsoDefinition torso)
    {
        var stored = Find(grid, command);
        if (stored is null || stored.RecoveryOnly || !torso.Contains(command.X, command.Y, stored.Width, stored.Height)
            || !grid.Fits(command.X, command.Y, stored.Width, stored.Height, stored))
        { grid.Message = "fit"; return false; }
        var item = stored.Item;
        // SaveItem is immutable; copy through a temporary restored item is unnecessary for a cell-only move.
        var json = JsonSerializer.SerializeToNode(item, ArmorCatalog.Json)!;
        json[nameof(item.X)] = command.X;
        json[nameof(item.Y)] = command.Y;
        var moved = json.Deserialize<Meitou.Data.Save.SaveItem>(ArmorCatalog.Json)!;
        grid.Modules[grid.Modules.IndexOf(stored)] = stored with { Item = moved };
        grid.Message = "moved";
        return true;
    }

    private static StoredModule? Find(ModuleGrid grid, ArmorCommand command) => grid.Modules.Find(m =>
        m.Item.BaseId == command.Record && m.Item.X == command.FromX && m.Item.Y == command.FromY);

    private static IEnumerable<ItemInstance> AvailableItems(Inventory inventory) =>
        inventory.Items.Where(i => i.Section == "main").Concat(inventory.Backpack?.Contents?.Items ?? []);

    // Always use the trained value. Neither the cuirass nor another module can amplify this percentage.
    private static float Percent(CharacterStats? stats, StatsEnumerated stat, int percent) =>
        Math.Max(0, stats?.Stored(stat) ?? 0) * percent / 100f;

    private static float ModuleAmount(CharacterStats? stats, ModuleDefinition module) =>
        module.Bonus + Percent(stats, module.Stat, module.BonusPercent);

    // Only Schedule advances time. Inputs, loading and UI refreshes must never treat wounds.
    internal void Reconcile(World world, float elapsed = 0)
    {
        foreach (var item in _lightened) ArmorWeights.Reset(item);
        _lightened.Clear();
        var views = new Dictionary<CharacterId, ArmorView>();
        var present = new HashSet<CharacterId>();
        for (int slot = 0; slot < world.Characters.HighWater; slot++)
        {
            if (world.Characters.Cold(slot) is not { } cold) continue;
            var id = world.Characters.IdOf(slot);
            if (!world.Characters.TryResolveNext(id, out _)) continue;
            present.Add(id);
            var stats = cold.Stats;
            if (!cold.IsPlayer || cold.Medical?.Dead == true || cold.Inventory is not { } inventory
                || Grid(world, id) is not { } grid)
            { stats?.Modifiers.RemoveAll(ModifierKey); continue; }
            if (catalog.EquippedTorso(inventory) is not { } torso)
            {
                stats?.Modifiers.RemoveAll(ModifierKey);
                Detach(world, id, inventory, grid);
                views[id] = new ArmorView(id, cold.Name, NoTorso, grid.Revision, grid.KitGranted,
                    [], grid.Modules.Select(Recovery).ToArray(), [], catalog.Text[grid.Message], 0, 0, 0);
                continue;
            }
            // Keep saved coordinates intact across torso changes. Only complete footprints count.
            var fitted = grid.Modules.Where(torso.Contains).ToArray();
            var power = ResolvePower(fitted, torso, inventory);
            var totals = new Dictionary<StatsEnumerated, float>();
            float weightFactor = 1, bandageRate = 0;
            int generated = 0;
            foreach (var module in power.Online.Values)
            {
                generated += module.EnergyGeneration;
                if (module.Bandages) bandageRate += module.Bonus;
                if (module.ReducesWeight) weightFactor *= 1 - module.Bonus / 100f;
                if (!module.IsStat) continue;
                totals[module.Stat] = totals.GetValueOrDefault(module.Stat) + ModuleAmount(stats, module);
                if (module.Attribute == "Visor")
                    totals[StatsEnumerated.Crossbows] = totals.GetValueOrDefault(StatsEnumerated.Crossbows) + module.Bonus;
            }
            if (bandageRate > 0 && elapsed > 0 && !world.Player.InCreation
                && cold.Medical is { } patient && cold.Race is { } race)
                patient.Bandage(bandageRate * elapsed, false, race, out _);
            if (weightFactor < 1)
                foreach (var piece in inventory.Items.Where(ArmorWeights.Equipped).Where(i => torso.SetPieces.Contains(i.Record)))
                {
                    ArmorWeights.Reduce(piece, inventory, torso.Record, weightFactor);
                    _lightened.Add(piece);
                }
            float assist = Percent(stats, StatsEnumerated.Strength, torso.StrengthPercent);
            if (assist > 0) totals[StatsEnumerated.Strength] = totals.GetValueOrDefault(StatsEnumerated.Strength) + assist;
            if (stats is not null)
            {
                var modifiers = stats.Modifiers;
                for (int i = modifiers.All.Count - 1; i >= 0; i--)
                {
                    var prior = modifiers.All[i];
                    if (prior.Key == ModifierKey && !totals.ContainsKey(prior.Stat))
                        modifiers.Remove(ModifierKey, prior.Stat);
                }
                foreach (var (stat, amount) in totals)
                    if (modifiers.All.FirstOrDefault(m => m.Key == ModifierKey && m.Stat == stat).Amount != amount)
                        modifiers.Set(ModifierKey, stat, amount);
            }
            var installed = fitted.Select(m =>
            {
                var module = catalog.Module(m.Item.BaseId);
                bool online = power.Online.ContainsKey(m);
                string label = module is null ? catalog.Text["inactive"] : m.SwitchedOff ? catalog.Text["off"] : !online ? catalog.Text["offline"]
                    : module.IsGenerator ? $"+{module.EnergyGeneration} {catalog.Text["energyUnit"]}"
                    : module.ReducesWeight ? $"-{module.Bonus:0.#}% {catalog.Text["weightShort"]}"
                    : module.Bandages ? catalog.Text.Format("bandageRate", module.Bonus)
                    : module.Attribute == "Visor" ? $"+{module.Bonus:0.#} {catalog.Text["PerceptionShort"]}/{catalog.Text["CrossbowsShort"]}"
                    : $"+{ModuleAmount(stats, module):0.#} {catalog.Text[module.Stat + "Short"]}";
                return new CellView(m.Item.BaseId, module?.Name ?? catalog.Text["unavailable"], module?.IconPath ?? "", m.Item.X, m.Item.Y,
                    m.Width, m.Height, label, online, m.SwitchedOff);
            }).ToArray();
            var overflow = grid.Modules.Where(m => !torso.Contains(m)).Select(Recovery);
            var available = overflow.Concat(AvailableItems(inventory).Where(i => catalog.Module(i.Record) is not null).GroupBy(i => i.Record)
                .OrderBy(g => catalog.Modules.IndexOf(catalog.Module(g.Key)!))
                .Select(g => new AvailableView(g.Key, catalog.Module(g.Key)!.Name, catalog.Module(g.Key)!.IconPath, g.Sum(i => i.Quantity)))).ToArray();
            // Report the same totals we actually applied, including the torso and duplicate modules.
            var bonuses = totals.OrderBy(p => p.Key)
                .Select(p => new BonusView(catalog.Text[p.Key.ToString()], $"+{p.Value:0.#}")).ToList();
            if (weightFactor < 1)
                bonuses.Add(new(catalog.Text["weightEffect"], $"-{(1 - weightFactor) * 100:0.##}%"));
            if (totals.TryGetValue(StatsEnumerated.Lockpicking, out float picks))
                bonuses.Add(new(catalog.Text["pickSpeed"], $"+{picks * LockpickSpeed.PercentPerPoint:0.##}%"));
            if (bandageRate > 0)
                bonuses.Add(new(catalog.Text["Bandage"], catalog.Text.Format("bandageRate", bandageRate)));
            if (generated > 0)
                bonuses.Add(new(catalog.Text["generators"], $"+{generated} {catalog.Text["energyUnit"]}"));
            var protection = ArmorProtection.Evaluate(inventory, torso);
            if (ArmorProtection.StaggerEnabled) bonuses.Add(new(catalog.Text["staggerResist"], $"{protection.Percent}%"));
            if (ArmorProtection.WaterEnabled && protection.Sealed) bonuses.Add(new(catalog.Text["acidWater"], "100%"));
            views[id] = new ArmorView(id, cold.Name, torso, grid.Revision, grid.KitGranted, installed, available, bonuses.ToArray(), catalog.Text[grid.Message],
                power.Used, power.Capacity, power.Demand);
        }
        foreach (var gone in _grids.Keys.Where(id => !present.Contains(id)).ToArray()) _grids.Remove(gone);
        _broken.RemoveWhere(id => !present.Contains(id));
        Volatile.Write(ref _views, views);
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(catalog.EnableTestKit ? 1 : 0);
        foreach (var armour in catalog.Armours)
        {
            hasher.Add(Rng.StableHash(armour.Id));
            hasher.Add(Rng.StableHash(armour.Record)); hasher.Add(armour.Width); hasher.Add(armour.Height); hasher.Add(armour.EnergyCapacity);
            hasher.Add(armour.StrengthPercent);
            foreach (var id in armour.SetPieces.Order(StringComparer.Ordinal))
            {
                hasher.Add(Rng.StableHash(id));
                hasher.Add(armour.PieceEnergy.GetValueOrDefault(id));
            }
        }
        foreach (var (record, kg) in catalog.PieceWeightsKg)
        {
            hasher.Add(Rng.StableHash(record)); hasher.Add(kg);
        }
        foreach (var module in catalog.Modules)
        {
            hasher.Add(Rng.StableHash(module.Record)); hasher.Add(Rng.StableHash(module.Attribute)); hasher.Add(module.Bonus);
            hasher.Add(module.BonusPercent);
            hasher.Add(module.Width); hasher.Add(module.Height); hasher.Add(module.EnergyCost); hasher.Add(module.EnergyGeneration);
        }
        foreach (var (id, grid) in _grids.OrderBy(p => p.Key.Slot).ThenBy(p => p.Key.Generation))
        { hasher.Add(id); hasher.Add(Rng.StableHash(grid.Save())); hasher.Add(grid.Revision); }
    }
}
