using System.Numerics;
using System.Text.Json;
using System.Reflection;
using System.Security.Cryptography;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.Save;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;
using Meitou.Simulation.Saving;
using Meitou.Game.Building;
using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Production;
using PowerArmorFramework;

string repo = Path.GetFullPath(args[0]);
var install = GameInstall.Open(args[1]);
var order = LoadOrder.BaseGame(install);
string dorulak = Environment.GetEnvironmentVariable("DORULAK_MOD") ?? Path.Combine(repo, "../Dorulak/Dorulak-Linux/Dorulak-2.4/Package/Dorulak/Dorulak.mod");
order.Entries.Add(new LoadOrderEntry("Dorulak.mod", Path.GetFullPath(dorulak)));
var db = GameDatabase.Load(order);
var catalog = new ArmorCatalog(new ArmorText(repo));
catalog.AddFile(Path.Combine(repo, "powerarmor.json"), db, framework: true);
var armorJson = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dorulak))!, "powerarmor.json");
catalog.AddFile(File.Exists(armorJson) ? armorJson : Path.Combine(repo, "checks", "fixtures", "dorulak-2.4.json"), db);

var constants = GameConstants.FromDatabase(db);
var previousSmithy = db.Find("2296-gamedata.base")!.GetReferences("armour crafts").ToArray();
var pieces = catalog.CraftPieces;
var standalone = pieces.ToDictionary(id => id, id => (
    Ints: db.Find(id)!.Ints.ToDictionary(), Floats: db.Find(id)!.Floats.ToDictionary()));
var previousCoverage = catalog.CraftPieces.ToDictionary(id => id, id => db.Find(id)!.GetReferences("part coverage").ToArray());
var originalFactory = new ItemFactory(db, constants);
var vanillaWeight = originalFactory.Create("549-gamedata.base", 1, 65)!.UnitWeight;
var originalWeight = catalog.CraftPieces.Sum(id => originalFactory.Create(id, 1, 65)!.UnitWeight);
var modules = new FcsFile { Author = "Power Armor Framework" };
var visual = db.OfType(FcsRecordType.Item).First(r => r.BaseName == "Electrical Components");
modules.Records.AddRange(ArmorWorkbench.Records(db, catalog, repo));
db.Apply(modules, "PowerArmorFramework.mod");
ArmorWeights.Install(new HarmonyLib.Harmony("paf.tests.weights"), catalog);
var factory = new ItemFactory(db, constants);
var data = PopulationData.Create(db, []);
int assertions = 0;
Check(standalone.Count == 4 && standalone.Values.Sum(r => r.Ints["combat def bonus"]) == 12
    && standalone.Values.All(r => r.Ints["combat attk bonus"] == 0 && r.Ints["unarmed bonus"] == 0
        && r.Ints["perception bonus"] == 0 && r.Floats["dexterity mult"] == 1
        && r.Floats["athletics mult"] == 1 && r.Floats["combat speed mult"] == 1),
    "standalone Dorulak 2.4 has +12 defense without passive offense or mobility boosts");
Check(standalone["10-Dorulak.mod"].Floats["fist injury mult"] == .15f
    && standalone["10-Dorulak.mod"].Floats["dodge mult"] == .9f
    && standalone["16-Dorulak.mod"].Floats["dodge mult"] == 1.1f,
    "base retains protected fists and original dodge modifiers");
foreach (var (id, original) in standalone)
{
    var edited = db.Find(id)!;
    Check(original.Ints.All(kv => edited.Ints[kv.Key] == kv.Value)
        && original.Floats.All(kv => kv.Key == "weight kg" || edited.Floats[kv.Key] == kv.Value),
        id + " keeps its native attributes when the framework loads");
}
Check(modules.Records.Where(r => r.RecordType == FcsRecordType.Armour).All(r =>
    r.Ints.Count == 0 && r.Floats.Keys.SequenceEqual(new[] { "weight kg" })),
    "armor edits are limited to explicitly configured weights");
// Optional armor entries share the framework registry.
var c1Dir = repo;
var frameworkPack = JsonSerializer.Deserialize<PackDefinition>(File.ReadAllText(Path.Combine(repo, "powerarmor.json")), ArmorCatalog.Json)!;
Check(frameworkPack.Armours.Length == 0 && catalog.Armours.Count == 1,
    "the external fixture alone supplies the original suit");
var silent = frameworkPack.Modules.Single(m => m.Id == "c1.silent_servos");
Check(silent.Stat == StatsEnumerated.Stealth && silent is { Bonus: 8, BonusPercent: 20, Width: 2, Height: 2, EnergyCost: 2 }
    && File.Exists(Path.Combine(c1Dir, "icons", silent.Icon)) && silent.Tooltip(catalog.Text).Contains("Stealth")
    && silent.Description(catalog.Text).Contains(catalog.Text["c1.silent_servos.description"]),
    "Silent Servos use the Stealth attribute, icon and localized description");
var fox = frameworkPack.Modules.Single(m => m.Id == "paf.stealth_girl");
Check(fox.Stat == StatsEnumerated.Stealth && fox is { Bonus: 30, BonusPercent: 10, Width: 3, Height: 2, EnergyCost: 4 }
    && File.Exists(Path.Combine(repo, "icons", fox.Icon)) && fox.Description(catalog.Text).Contains("kitsune"), "Stealth Girl stats, artwork and description");
Check(!catalog.EnableTestKit, "stock production settings disable test kits");
Check(previousSmithy.Count(r => catalog.CraftPieces.Contains(r.TargetStringId)) == 4 &&
    db.Find("2296-gamedata.base")!.GetReferences("armour crafts").SequenceEqual(previousSmithy.Where(r => !catalog.CraftPieces.Contains(r.TargetStringId))),
    "only the four Dorulak recipes leave the Heavy Armour Smithy");
Check(catalog.CraftPieces.All(id => db.Find(id)!.GetReferences("part coverage").SequenceEqual(previousCoverage[id])),
    "physical weight override leaves all armor coverage intact");
Check(factory.Create("549-gamedata.base", 1, 65)!.UnitWeight == vanillaWeight, "Samurai Boots keep their native weight");
foreach (int quality in new[]{0, 10, 65, 100})
{
    var load = new Inventory(20, 20);
    foreach (string id in catalog.CraftPieces)
    {
        var part = factory.Create(id, 1, quality)!;
        part.Section = part.EquipmentSection;
        load.Items.Add(part);
    }
    Check(load.ContentWeight() == 72 && load.Items.Select(i => i.UnitWeight).SequenceEqual(new float[]{34,20,8,10}),
        $"equipped Dorulak weighs 72 kg at quality {quality} (stock graded weight {originalWeight} kg)");
}
CraftIcons.Install(new HarmonyLib.Harmony("paf.tests.icons"), db, catalog);
CheckWorkbench();
CheckWikiSuit();
// Exercise the optional developer kit and its legacy save flag separately.
catalog.EnableTestKit = true;
var logs = new List<string>();
var system = new ArmorSystem(catalog, factory, logs.Add);
using var world = NewWorld(system);
var hero = Spawn(world, "Hero");
var other = Spawn(world, "Other");
var cold = world.Characters.Cold(hero.Slot)!;
var inventory = cold.Inventory!;
var strength = catalog.Modules[0];
var dexterity = catalog.Modules[1];
var toughness = catalog.Modules[2];
system.Ready(world, false);
const string cuirass = "10-Dorulak.mod";
Check(catalog.Torso(cuirass) is { Width: 6, Height: 6 } && catalog.Torso("21-Dorulak.mod") is null,
    "only the Dorulak body record grants a 6x6 grid");
var testTorsos = db.OfType(FcsRecordType.Armour).Where(r => r.GetInt("slot") == 5 && r.StringId != cuirass)
    .Select(r => r.StringId).Where(id => factory.Create(id)?.EquipmentSection == "armour").Take(3).ToArray();
string small = testTorsos[0], large = testTorsos[1], ordinary = testTorsos[2];
void Pack(ArmorCatalog target, object definition) =>
    LoadPackJson(target, JsonSerializer.Serialize(new { formatVersion = 1, armours = new[] { definition }, modules = Array.Empty<object>() }));
void LoadPackJson(ArmorCatalog target, string json)
{
    string file = Path.Combine(Path.GetTempPath(), "paf-pack-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        File.WriteAllText(file, json);
        target.AddFile(file, db);
    }
    finally { File.Delete(file); }
}
var legacy = new ArmorCatalog(catalog.Text);
Pack(legacy, new { id = "legacy", name = "Legacy", pieces = new[] { "21-Dorulak.mod", cuirass, "16-Dorulak.mod" } });
Check(legacy.Torso(cuirass) is { Width: 4, Height: 4 } && legacy.Torso("21-Dorulak.mod") is null,
    "old set JSON defaults to a 4x4 torso without counting other slots");
Pack(catalog, new { id = "small", name = "Small", torso = small, gridWidth = 3, gridHeight = 2 });
Pack(catalog, new { id = "large", name = "Large", torso = large, gridWidth = 8, gridHeight = 6 });
foreach (var bad in new[] { ("21-Dorulak.mod", 4), (ordinary, 0), (ordinary, 9), (cuirass, 4) })
{
    bool rejected = false;
    try { Pack(catalog, new { id = "bad", name = "Bad", torso = bad.Item1, gridWidth = bad.Item2, gridHeight = 4 }); }
    catch (InvalidDataException) { rejected = true; }
    Check(rejected && catalog.Armours.Count == 3, "reject invalid or duplicate torso/grid " + bad);
}
foreach (var (record, power) in new[] { (cuirass, 1), ("bogus", 1), (pieces[1], 0), (pieces[1], 1001) })
{
    bool rejected = false;
    try { Pack(catalog, new { id = "bad", name = "Bad", torso = ordinary, pieceEnergy = new Dictionary<string, int> { [record] = power } }); }
    catch (InvalidDataException) { rejected = true; }
    Check(rejected && catalog.Torso(ordinary) is null, $"reject accessory power {record} = {power}");
}
foreach (int invalidPercent in new[] { -1, 101 })
{
    bool rejected = false;
    try { Pack(catalog, new { id = "bad", name = "Bad", torso = ordinary, strengthPercent = invalidPercent }); }
    catch (InvalidDataException) { rejected = true; }
    Check(rejected && catalog.Torso(ordinary) is null, "reject invalid torso percentage " + invalidPercent);
}
Check(system.Views[hero].Torso.Width == 0, "empty character panel without an equipped torso");
system.Inputs(world, [new ArmorCommand(hero, ModuleAction.TestKit, Torso: cuirass) { Tick = world.Tick }]);
Check(inventory.Items.Count == 0, "simulation rejects a kit request without a torso");
Equip(cuirass);
var chest = inventory.Items.Single();
system.Reconcile(world);
Check(system.Views[hero].Torso.Record == cuirass && system.Views[hero].Capacity == 4, "the torso alone opens the module grid with 4 power");
{
    ArmorProtection.Install(new HarmonyLib.Harmony("paf.tests.protection"), catalog, message => throw new Exception(message));
    var weather = new Meitou.Simulation.Weather.WeatherSystem(constants);
    bool Burns()
    {
        var body = MedicalState.Create(cold.Race!, 20);
        var before = body.Parts.Select(p => (p.Flesh, p.Stun)).ToArray();
        var original = (cold.Medical, cold.WaterState, world.Weather, cold.WeatherNotice);
        cold.Medical = body;
        cold.WaterState = 3;
        world.Weather = new AcidLake();
        weather.SlowWorld(world);
        (cold.Medical, cold.WaterState, world.Weather, cold.WeatherNotice) = original;
        return !body.Parts.Select(p => (p.Flesh, p.Stun)).SequenceEqual(before);
    }
    var dataCombat = Meitou.Data.Gameplay.Combat.CombatDatabase.From(db);
    var combat = new Meitou.Simulation.Combat.CombatSystem(dataCombat.Techniques, dataCombat.Constants,
        constants, new BodyOptions(), new AnimationLengths());
    var stagger = HarmonyLib.AccessTools.Method(combat.GetType(), "Stagger");
    bool Resisted(int counter)
    {
        var slot = new Meitou.Simulation.Combat.CombatSlot { TargetSlot = other.Slot, HitPart = -1 };
        object[] args = [world, slot, hero.Slot, cold, true, 40, (ulong)counter, counter % 2 == 0];
        stagger.Invoke(combat, args);
        return ((Meitou.Simulation.Combat.CombatSlot)args[1]) is { HitHeavy: false, ReadyTick: 0 };
    }
    void CheckRate(int percent)
    {
        int count = Enumerable.Range(0, 10000).Count(Resisted);
        Check(Math.Abs(count - percent * 100) < 200 && (percent != 0 || count == 0),
            $"resisted {count}/10000 melee and bolt staggers at {percent}%");
    }
    CheckRate(20);
    Check(Burns(), "cuirass alone takes swimming damage");
    foreach (var (piece, percent) in pieces.Skip(1).Zip(new[] {40, 50, 60}))
    {
        Equip(piece);
        CheckRate(percent);
    }
    Check(!Burns(), "matching suit blocks acid water");
    var helmet = inventory.Items.Single(i => i.Section == "head");
    helmet.Section = "main";
    Check(Burns(), "carried helmet breaks the seal immediately");
    helmet.Section = "head";
    chest.Section = "main";
    CheckRate(0);
    Check(Burns(), "no swimming protection without cuirass");
    Equip(small);
    Check(Burns(), "unrelated registered cuirass cannot complete Dorulak");
    inventory.Items.RemoveAt(inventory.Items.Count - 1);
    chest.Section = "armour";
}
Command(ModuleAction.TestKit);
Check(inventory.Items.Count == pieces.Count + catalog.Modules.Count && system.Views[hero].KitGranted, "one-time test kit supplies sixteen real inventory items");
Command(ModuleAction.TestKit);
Check(inventory.Items.Count == pieces.Count + catalog.Modules.Count, "test kit cannot be duplicated");
var picks = catalog.Modules.Single(m => m.Id == "paf.lockpicks");
var sedative = catalog.Modules.Single(m => m.Id == "paf.sedative");
LockpickSpeed.Install(new HarmonyLib.Harmony("paf.tests.picking"), message => throw new Exception(message));
var picker = new Meitou.Simulation.Locks.Lockpicking(constants, new BodyOptions());
var roll = HarmonyLib.AccessTools.Method(picker.GetType(), "Roll");
float PickProgress(CharacterCold actor)
{
    var target = new Meitou.Simulation.Locks.LockState();
    roll.Invoke(picker, [world, actor, target, 0UL, 1f]);
    return target.PickTime;
}
var skills = cold.Stats!;
float initialPick = skills[StatsEnumerated.Lockpicking], initialKo = skills[StatsEnumerated.Assassination];
Command(ModuleAction.Install, picks.Record, 0, 0);
Command(ModuleAction.Install, sedative.Record, 2, 0);
Check(skills[StatsEnumerated.Lockpicking] == initialPick + 10 && skills[StatsEnumerated.Assassination] == initialKo + 15
    && system.Views[hero].Used == 4 && system.Views[hero].Bonuses.Any(b => b.Name == "Picking speed" && b.Value == "+20%"),
    "Precision Lockpicks and Sedative grant temporary skills and report picking speed");
Check(Math.Abs(PickProgress(cold) - 1.2f) < .0001f && PickProgress(world.Characters.Cold(other.Slot)!) == 1,
    "native lock timer advances 20% faster for the wearer only");
Command(ModuleAction.Toggle, picks.Record, fromX: 0, fromY: 0);
Check(PickProgress(cold) == 1 && skills[StatsEnumerated.Lockpicking] == initialPick, "disabled picks restore speed and skill");
Command(ModuleAction.Remove, picks.Record, fromX: 0, fromY: 0);
Command(ModuleAction.Remove, sedative.Record, fromX: 2, fromY: 0);
Check(skills[StatsEnumerated.Assassination] == initialKo, "removing Sedative restores Assassination");
var lazarus = catalog.Modules.Single(m => m.Id == "paf.lazarus");
Command(ModuleAction.Install, lazarus.Record, 0, 0);
var patient = cold.Medical!;
var wound = patient.Parts.First();
float healthy = wound.Flesh;
wound.Flesh -= 20;
system.Inputs(world, []);
system.SlowWorld(world);
Check(wound.Bandage == 0 && system.Views[hero].Bonuses.Any(b => b.Name == "Auto-bandage"), "Lazarus waits for simulation time");
world.RunTicks(20);
float treated = wound.Bandage;
Check(Math.Abs(treated - 20 * world.TickSeconds * .25f) < .0001f && treated > 0 && wound.Flesh == healthy - 20
    && inventory.Items.Count == pieces.Count + catalog.Modules.Count - 1, $"Lazarus only applies free bandages ({treated} in 20 ticks)");
Command(ModuleAction.Toggle, lazarus.Record, fromX: 0, fromY: 0);
world.RunTicks(5);
Check(wound.Bandage == treated, "Lazarus stops when switched off");
Command(ModuleAction.Remove, lazarus.Record, fromX: 0, fromY: 0);
wound.Bandage = 0;
wound.Flesh = healthy;
Command(ModuleAction.Install, strength.Record, 0, 0);
Command(ModuleAction.Install, dexterity.Record, 2, 0);
Command(ModuleAction.Install, toughness.Record, 0, 2);
Check(system.Views[hero].Installed.Length == 3 && inventory.Items.Count == pieces.Count + catalog.Modules.Count - 3, "installing consumes exactly the moved items");
Check(cold.Stats!.Strength == 39 && cold.Stats[StatsEnumerated.Dexterity] == 29 && cold.Stats.Toughness == 29,
    "trained 20 gives 39 STR with the torso and 29 DEX and TGH with basic modules");
Check(world.Characters.Cold(other.Slot)!.Stats!.Strength == 20, "bonuses affect only the character owning the grid");
for (int i = 0; i < 20; i++) system.Reconcile(world);
Check(cold.Stats.Strength == 39 && cold.Stats.Stored(StatsEnumerated.Strength) == 20, "repeated refreshes do not stack or train the bonus");

chest.Section = "main";

system.Reconcile(world);
Check(system.Views[hero].Torso.Width == 0 && cold.Stats.Strength == 20 && cold.Stats.Toughness == 20,
    "three accessories and a carried torso grant no bonuses or active slots");
Check(system.Views[hero].Installed.Length == 0 && new[] { strength, toughness, dexterity }.All(m =>
    inventory.Items.Count(i => i.Record == m.Record) == 1), "losing the torso returns each module once");
inventory.Items.RemoveAll(i => pieces.Contains(i.Record));
Equip(ordinary);
foreach (string piece in pieces.Skip(1)) Equip(piece);
system.Reconcile(world);
Check(system.Views[hero].Torso.Width == 0 && cold.Stats.Strength == 20, "ordinary body armor does not unlock modules");
void Switch(string record)
{
    inventory.Items.RemoveAll(i => i.Section == "armour");
    Equip(record);
    system.Reconcile(world);
}
Switch(cuirass);
Command(ModuleAction.Install, strength.Record, 0, 0);
Command(ModuleAction.Install, dexterity.Record, 2, 0);
Command(ModuleAction.Install, toughness.Record, 0, 2);
var initialSave = world.SaveFields.String(hero, CharacterSaveRecord.Stats, ArmorSystem.SaveKey);
Switch(small);
Check(system.Views[hero].Installed.Length == 1 && system.Views[hero].Available.Count(m => m.StoredX >= 0) == 2
    && cold.Stats.Strength == 31 && cold.Stats.Toughness == 20 && cold.Stats[StatsEnumerated.Dexterity] == 20,
    "a 3x2 torso suspends partially and completely out-of-bounds modules and offers recovery");
system.Inputs(world, [new ArmorCommand(hero, ModuleAction.Remove, strength.Record, FromX: 0, FromY: 0,
    Revision: system.Views[hero].Revision, Torso: cuirass) { Tick = world.Tick }]);
Command(ModuleAction.Move, strength.Record, 2, 0, 0, 0);
Check(world.SaveFields.String(hero, CharacterSaveRecord.Stats, ArmorSystem.SaveKey) == initialSave,
    "stale commands and invalid moves after a torso swap leave all saved modules untouched");
Switch(cuirass);
Check(system.Views[hero].Installed.Length == 3 && cold.Stats.Toughness == 29 && cold.Stats.Strength == 39,
    "re-equipping the original torso restores all bonuses once");
Switch(small);
Command(ModuleAction.Remove, toughness.Record, fromX: 0, fromY: 2);
Check(inventory.Items.Count(i => i.Record == toughness.Record) == 1 && system.Views[hero].Available.Count(m => m.StoredX >= 0) == 1,
    "recovery returns a suspended module exactly once");
Command(ModuleAction.Install, toughness.Record, 0, 2);
Check(inventory.Items.Any(i => i.Record == toughness.Record), "install beyond the torso boundary leaves the item in inventory");
Switch(large);
Command(ModuleAction.Install, toughness.Record, 6, 4);
var expanded = ModuleGrid.Load(world.SaveFields.String(hero, CharacterSaveRecord.Stats, ArmorSystem.SaveKey));
Check(expanded.Modules.Any(m => m.Item.X == 6 && m.Item.Y == 4) && cold.Stats.Toughness == 29,
    "coordinates beyond the legacy 4x4 grid survive save and restore");
Command(ModuleAction.Move, toughness.Record, 0, 2, 6, 4);
Switch(cuirass);
Command(ModuleAction.Move, strength.Record, 2, 2, 0, 0);
Check(system.Views[hero].Installed.Single(m => m.Record == strength.Record).X == 2, "installed modules can move to a free 2x2 area");
Command(ModuleAction.Move, strength.Record, 2, 0, 2, 2);
Check(system.Views[hero].Installed.Single(m => m.Record == strength.Record).Y == 2, "overlapping placement is rejected without moving the item");
Command(ModuleAction.Move, strength.Record, 4, 4, 2, 2);
Check(system.Views[hero].Installed.Any(m => m.Record == strength.Record && m.X == 4 && m.Y == 4),
    "bottom right 2x2 area of the Dorulak grid accepts modules");
Command(ModuleAction.Move, strength.Record, 2, 2, 4, 4);
Command(ModuleAction.Move, strength.Record, 5, 5, 2, 2);
Check(system.Views[hero].Installed.Single(m => m.Record == strength.Record).X == 2, "out-of-bounds placement is rejected");
Command(ModuleAction.Move, strength.Record, int.MaxValue, int.MaxValue, 2, 2);
Check(system.Views[hero].Installed.Single(m => m.Record == strength.Record).X == 2, "extreme coordinates cannot bypass grid bounds through integer overflow");
string saved = world.SaveFields.String(hero, CharacterSaveRecord.Stats, ArmorSystem.SaveKey)!;
var roundtrip = ModuleGrid.Load(saved);
Check(roundtrip.Modules.Count == 3 && roundtrip.KitGranted && roundtrip.Save() == saved,
    "grid cells, item metadata and kit flag round-trip through the persistent character field");
var nativeSource = new FcsRecord { StringId = "source", Name = "test" };
nativeSource.Ints["unknown key"] = 42;
var metadataItem = factory.Create(strength.Record)!;
metadataItem.ModTag = "metadata";
metadataItem.StolenFrom = 2;
metadataItem.Saved = nativeSource;
var metadataGrid = new ModuleGrid();
metadataGrid.Modules.Add(ModuleGrid.Store(metadataItem, 0, 0));
var metadataBack = ModuleGrid.Restore(ModuleGrid.Load(metadataGrid.Save()).Modules[0], factory)!;
Check(metadataBack.ModTag == "metadata" && metadataBack.StolenFrom == 2
    && metadataBack.Saved!.Ints["unknown key"] == 42, "module saves preserve tags, stolen faction and unknown native item fields");
var restoredSystem = new ArmorSystem(catalog, factory, logs.Add);
restoredSystem.Ready(world, true);
Check(restoredSystem.Views[hero].Installed.Length == 3 && cold.Stats.Strength == 39,
    "a fresh system restores modules and bonuses without recreating items");
var stale = new ArmorCommand(hero, ModuleAction.Remove, strength.Record, FromX: 2, FromY: 2, Revision: -1, Torso: cuirass) { Tick = world.Tick };
restoredSystem.Inputs(world, [stale]);
Check(restoredSystem.Views[hero].Installed.Length == 3, "stale interface requests cannot duplicate or remove items");
Command(ModuleAction.Remove, strength.Record, fromX: 2, fromY: 2);
Check(inventory.Items.Count(i => i.Record == strength.Record) == 1 && cold.Stats.Strength == 28,
    "removing a module restores one inventory item and clears its bonus");
Command(ModuleAction.Install, strength.Record, 2, 2);
var filler = new List<ItemInstance>();
while (true)
{
    var item = factory.Create(strength.Record)!;
    if (!inventory.Add(item)) break;
    filler.Add(item);
}
Command(ModuleAction.Remove, strength.Record, fromX: 2, fromY: 2);
Check(system.Views[hero].Installed.Length == 3, "a full inventory leaves the module installed instead of destroying it");
Switch(small);
var beforeFullRecovery = world.SaveFields.String(hero, CharacterSaveRecord.Stats, ArmorSystem.SaveKey);
Command(ModuleAction.Remove, strength.Record, fromX: 2, fromY: 2);
Check(system.Views[hero].Available.Count(v => v.StoredX >= 0) == 3 &&
    world.SaveFields.String(hero, CharacterSaveRecord.Stats, ArmorSystem.SaveKey) == beforeFullRecovery,
    "a full inventory keeps suspended modules and their original coordinates intact");
Switch(cuirass);
foreach (var item in filler) inventory.Remove(item);
var otherChest = factory.Create(cuirass)!;
otherChest.Section = otherChest.EquipmentSection;
world.Characters.Cold(other.Slot)!.Inventory!.Items.Add(otherChest);
system.Reconcile(world);
long tick = world.Tick;
world.Commands.Enqueue(new ArmorCommand(other, ModuleAction.TestKit, Revision: system.Views[other].Revision, Torso: cuirass) { Tick = tick });
world.ApplyPausedInterfaceCommands();
Check(world.Tick == tick && system.Views[other].KitGranted, "module commands work while paused without advancing simulation time");
var encoded = new MemoryStream();
new ArmorCommandCodec().Write(new BinaryWriter(encoded), stale);
encoded.Position = 0;
Check(new ArmorCommandCodec().Read(new BinaryReader(encoded), 17).Tick == 17, "network command codec uses the authoritative tick");
Check(HashRun(1) == HashRun(4), "module system state agrees across simulation thread counts");

// Identical items share a record ID but have separate power, positions and metadata.
var specialist = Spawn(world, "Specialist");
var specialistCold = world.Characters.Cold(specialist.Slot)!;
var pack = specialistCold.Inventory!;
var suit = factory.Create(cuirass)!;
suit.Section = "armour";
pack.Items.Add(suit);
foreach (var piece in pieces.Skip(1)) Wear(pack, piece);
var generatorModule = catalog.Modules.Single(m => m.IsGenerator);
for (int i = 1; i <= 5; i++)
{
    var copy = factory.Create(strength.Record)!;
    copy.StolenFrom = i;
    pack.Add(copy);
}
pack.Add(factory.Create(generatorModule.Record)!);
pack.Add(factory.Create(generatorModule.Record)!);
system.Reconcile(world);
ArmorView Specialist() => system.Views[specialist];
void Specialize(ModuleAction action, ModuleDefinition module, int x, int y, int fromX = -1, int fromY = -1)
{
    system.Inputs(world, [new ArmorCommand(specialist, action, module.Record, x, y, fromX, fromY,
        Specialist().Revision, Specialist().Torso.Record) { Tick = world.Tick }]);
}
Check(Specialist().Available.Single(m => m.Record == strength.Record).Count == 5, "available list groups five real copies");
for (int i = 0; i < 4; i++) Specialize(ModuleAction.Install, strength, i % 3 * 2, i / 3 * 2);
Check(Specialist() is { Used: 8, Capacity: 8, Installed.Length: 4 } && specialistCold.Stats!.Strength == 72
    && Specialist().Bonuses is [{ Name: "Strength", Value: "+52" }, { Name: "Stagger resist", Value: "60%" }, { Name: "Acid water", Value: "100%" }], "cuirass and four Strength copies give +52 at exactly eight power");
Specialize(ModuleAction.Install, strength, 2, 2);
Check(Specialist().Installed.Length == 4 && pack.Items.Count(i => i.Record == strength.Record) == 1
    && Specialist().Message == catalog.Text["noPower"], "extra copies still require power and a real item");
Specialize(ModuleAction.Install, generatorModule, 4, 2);
Specialize(ModuleAction.Install, generatorModule, 0, 4);
Specialize(ModuleAction.Install, strength, 2, 2);
Check(Specialist() is { Used: 10, Capacity: 20 } && specialistCold.Stats!.Strength == 83,
    "two generators and five identical consumers stack independently");
Specialize(ModuleAction.Install, strength, 2, 4);
Check(Specialist().Installed.Length == 7 && Specialist().Message == catalog.Text["missing"],
    "an empty inventory cannot create another copy");
Specialize(ModuleAction.Move, strength, 4, 4, 2, 2);
Specialize(ModuleAction.Remove, generatorModule, 0, 0, 0, 4);
Specialize(ModuleAction.Remove, generatorModule, 0, 0, 4, 2);
Check(Specialist() is { Used: 8, Demand: 10, Capacity: 8 } && Specialist().Installed.Single(m => !m.Online) is { X: 4, Y: 4 }
    && specialistCold.Stats!.Strength == 72, "only the fifth copy goes offline after generation is removed");

// Exercise the real engine save writer and loader, not just a JSON copy.
string saveFolder = Path.Combine(Path.GetTempPath(), "paf-check-" + Guid.NewGuid().ToString("N"));
try
{
    var captured = SaveCapture.Capture(world, data, new SaveClock(2, 10, 0));
    captured.Write(saveFolder);
    var loaded = SaveGame.Load(saveFolder);
    var loadedSystem = new ArmorSystem(catalog, factory, logs.Add);
    using var loadedWorld = NewWorld(loadedSystem);
    SaveLoader.Load(loadedWorld, loaded, data);
    loadedSystem.Ready(loadedWorld, true);
    var loadedSpec = loadedSystem.Views.Values.Single(v => v.Name == "Specialist");
    var savedSpec = loadedWorld.Characters.Cold(loadedSpec.Character.Slot)!;
    Check(loadedSpec.Installed.Length == 5 && loadedSpec.Installed.Single(m => !m.Online) is { X: 4, Y: 4 }
        && savedSpec.Stats!.Strength == 72, "native save preserves independent copies, priority and bonuses");
    loadedSystem.Inputs(loadedWorld, [new ArmorCommand(loadedSpec.Character, ModuleAction.Remove, strength.Record,
        FromX: 2, FromY: 0, Revision: loadedSpec.Revision, Torso: cuirass) { Tick = loadedWorld.Tick }]);
    Check(savedSpec.Inventory!.Items.Single(i => i.Record == strength.Record).StolenFrom == 2
        && loadedSystem.Views[loadedSpec.Character].Installed.All(m => m.Online) && savedSpec.Stats!.Strength == 72,
        "removing the selected copy restores its metadata and powers the next one");
    var back = loadedSystem.Views.Values.Single(v => v.Name == "Hero");
    var loadedHero = loadedWorld.Characters.Cold(back.Character.Slot)!;
    Check(loadedHero.Inventory!.Items.Single(i => i.Record == cuirass).UnitWeight == 34 && back.Torso is { Width: 6, Height: 6 },
        "loaded cuirass keeps the new inventory weight and grid size");
    Check(back.Installed.Length == 3 && back.KitGranted && back.Torso.Record == cuirass, "native save/load restores grid, kit flag and equipped armour");
    Check(loadedHero.Stats!.Stored(StatsEnumerated.Strength) == 20 && loadedHero.Stats.Strength == 39,
        "native save keeps trained attributes and restores the temporary +19 once");
}
finally { if (Directory.Exists(saveFolder)) Directory.Delete(saveFolder, true); }
world.RunTicks(1); // The first tick after SaveCapture releases the native save hold.
foreach (var item in filler) Check(inventory.Add(item), "refill inventory for recovery test");
Switch(ordinary);
Check(system.Views[hero].Available.Length == 3 && system.Views[hero].Installed.Length == 0,
    "no space leaves all three modules in recovery");
try
{
    SaveCapture.Capture(world, data, new SaveClock(2, 10, 0)).Write(saveFolder);
    var dormant = new ArmorSystem(catalog, factory, logs.Add);
    using var dormantWorld = NewWorld(dormant);
    SaveLoader.Load(dormantWorld, SaveGame.Load(saveFolder), data);
    dormant.Ready(dormantWorld, true);
    var slot = Enumerable.Range(0, dormantWorld.Characters.HighWater).Single(i => dormantWorld.Characters.Cold(i)?.Name == "Hero");
    var savedHero = dormantWorld.Characters.Cold(slot)!;
    var id = dormantWorld.Characters.IdOf(slot);
    Check(dormant.Views[id].Torso.Width == 0 && savedHero.Stats!.Strength == 20, "save/load without a compatible torso keeps bonuses dormant");
    var items = savedHero.Inventory!.Items;
    items.RemoveAll(i => i.Section == "armour");
    var body = factory.Create(cuirass)!;
    body.Section = body.EquipmentSection;
    items.Add(body);
    dormant.Reconcile(dormantWorld);
    Check(dormant.Views[id].Installed.Length == 0 && dormant.Views[id].Available.Count(a => a.StoredX >= 0) == 3 && dormant.Views[id].KitGranted && savedHero.Stats!.Strength == 28,
        "pending recovery stays inactive after loading and re-equipping");
}
finally { if (Directory.Exists(saveFolder)) Directory.Delete(saveFolder, true); }
world.RunTicks(1);
foreach (var item in filler) inventory.Remove(item);
foreach (var m in system.Views[hero].Available)
    Command(ModuleAction.Remove, m.Record, fromX: m.StoredX, fromY: m.StoredY);
Check(system.Views[hero].Available.Length == 0 && inventory.Items.Count(i => i.Record == strength.Record) == 1,
    "Recover works without a torso and returns each copy once");
void RestoreTestLoadout()
{
    Switch(cuirass);
    Command(ModuleAction.Install, dexterity.Record, 2, 0);
    Command(ModuleAction.Install, toughness.Record, 0, 2);
    Command(ModuleAction.Install, strength.Record, 2, 2);
}
RestoreTestLoadout();
Check(logs.Count == 0, "no module save errors were logged");

CheckPower();
CheckSpecialModules();
Check(strength.Name == "PAF - Strength +8 +15%" && catalog.ItemRecord(strength).Strings["description"].Contains("power armor torso"),
    "English names and descriptions are applied to physical items");
Check(catalog.Modules.Take(8).Where(m => !m.IsGenerator).All(m => m.Bonus == (m == strength ? 8 : 6) && m.BonusPercent is 15 or 20
    && m.Details(catalog.Text).First().Value == $"+{m.Bonus} +{m.BonusPercent}% base"),
    "physical module tooltips identify both the flat and trained bonuses");
Check(new ArmorText(repo, "missing")["button"] == "MODULES", "missing translation falls back to English");
var pending = new List<SimCommand>();
var presenter = new ArmorPresenter(pending.Add, () => world.Tick);
presenter.Bind(system);
var ui = new UiHost();
var diagnostics = new List<UiDiagnostic>();
ui.Diagnostic += d => { diagnostics.Add(d); Console.WriteLine(d); };
var extension = new ArmorUi(presenter, catalog);
NativeModuleDrop.Install(new HarmonyLib.Harmony("paf.tests.drag"), extension);
var layout = MyGuiReader.ReadLayout(Path.Combine(install.DataDirectory, "gui/layout/Kenshi_InventoryCharacterWindow.layout"));
var arrange = typeof(UiHost).GetMethod("ArrangeScreenControls", BindingFlags.Instance | BindingFlags.NonPublic)!;
var viewType = arrange.GetParameters()[0].ParameterType;
using (ui.Register(extension, repo))
{
    CheckDetails();
    foreach (var mode in new[] { UiMode.Meitou, UiMode.Faithful })
    {
        var hud = ui.Arrange(mode, 1280, 720, new UiBindings(), new Dictionary<string, UiRect>
            { [UiSlots.Overlay] = new(0, 0, 1280, 720) });
        Check(!hud.Any(c => c.Name.Contains(extension.Id)), $"{mode} no standalone HUD panel");
        List<UiControl> Inventory(CharacterId owner, int x = 25, string screen = "inventory", HeldItemView? held = null)
        {
            var snapshot = new CharacterSnapshot(owner, null, Vector3.Zero, 0, []);
            var view = Activator.CreateInstance(viewType, screen, "inventory", snapshot, null, null,
                new WorldSnapshot(world.Tick, [snapshot]) { Held = held, HeldSerial = held is null ? 0 : 77 }, (Func<long>)(() => world.Tick), (Action<SimCommand>)pending.Add)!;
            var bindings = new UiBindings { WindowPosition = new Vector2(x, 32) };
            bindings.Disabled.Add("LimbsButton");
            bindings.Positions["Root"] = new UiRect(x, 32, 332, 412);
            var result = MyGuiPresentation.Arrange(layout, 1280, 720, bindings, ["Window"]).ToList();
            arrange.Invoke(ui, [view, result, mode, 1280, 720]);
            return result;
        }
        static UiControl Find(List<UiControl> controls, string action) =>
            controls.First(c => c.Action == "power-armor-framework:" + action);
        static Vector2 Center(UiControl c) => new(c.Bounds.X + c.Bounds.Width / 2, c.Bounds.Y + c.Bounds.Height / 2);
        static bool HasPanel(List<UiControl> controls) => controls.Any(c => c.Caption == "POWER ARMOR");
        var closed = Inventory(hero);
        var toggle = Find(closed, "toggle");
        var bagButton = closed.First(c => c.Name == "OpenBagButton");
        var limbButton = closed.First(c => c.Name == "LimbsButton");
        var weaponLabel = closed.First(c => c.Name == "lbWeapon1");
        Check(!HasPanel(closed) && toggle.Caption == "MODULES" && toggle.Enabled && !limbButton.Enabled
            && bagButton.Bounds.Y + bagButton.Bounds.Height <= limbButton.Bounds.Y
            && limbButton.Bounds.Y + limbButton.Bounds.Height <= toggle.Bounds.Y
            && toggle.Bounds.Y + toggle.Bounds.Height <= weaponLabel.Bounds.Y,
            $"{mode} MODULES fits under disabled LIMBS without overlapping native controls");
        Check(MyGuiPresentation.HitTest(closed, Center(toggle).X, Center(toggle).Y)?.Name == toggle.Name,
            $"{mode} MODULES receives clicks in the inventory layout");
        Check(ui.DispatchScreen("inventory", toggle.Name, Center(toggle)), $"{mode} native inventory button dispatch");
        var controls = Inventory(hero);
        Check(!controls.Any(c => c.Action == extension.Id + ":kit") && controls.Any(c => c.Caption == catalog.Text["craftHint"]),
            $"{mode} production UI directs players to the workbench without offering a free kit");
        var root = controls.Single(c => c.Name == "Root").Bounds;
        Check(HasPanel(controls) && controls.Count(c => c.Action == extension.Id + ":cell") == 36
            && controls.Count(c => c.Action == extension.Id + ":installed") == 3,
            $"{mode} inventory opens 36 cells and three installed modules");
        Check(controls.Count(c => c.Caption == "+9" && c.Name.Contains("bonus-")) == 2
            && controls.Any(c => c.Caption == "+11") && controls.Any(c => c.Caption.Contains("+40% STR")),
            $"{mode} 6x6 grid keeps compact module bonuses readable");
        Check(controls.Any(c => c.Caption == "ACTIVE BONUSES") && controls.Any(c => c.Caption == "Strength")
            && controls.Any(c => c.Caption == "+19") && controls.Count(c => c.Name.Contains("effect-name-")) == 5
            && controls.Where(c => c.Name.Contains("effect-value-")).All(c =>
                c.Bounds.Y + c.Bounds.Height <= controls.Single(c => c.Caption == "AVAILABLE MODULES").Bounds.Y),
            $"{mode} drawer shows total effects by name above available modules");
        Check(controls.Any(c => c.Caption == "POWER   5 / 8"), $"{mode} drawer shows active consumption and budget");
        var cell = Find(controls, "cell");
        Check(cell.Bounds.X >= root.X + root.Width && controls.Where(c => c.Name.Contains(extension.Id)).All(c =>
            c.Bounds.X >= 0 && c.Bounds.Y >= 0 && c.Bounds.X + c.Bounds.Width <= 1280.1f && c.Bounds.Y + c.Bounds.Height <= 720.1f),
            $"{mode} drawer fits alongside inventory");
        var module = Find(controls, "installed");
        var point = Center(module);
        Check(MyGuiPresentation.HitTest(controls, point.X, point.Y - 18)?.Name == module.Name
            && MyGuiPresentation.HitTest(controls, point.X, point.Y + 15)?.Name == module.Name,
            $"{mode} module artwork and label forward clicks to the installed item");
        Check(ui.PressScreen("inventory", module.Name, point, Meitou.Game.Host.Input.MouseButton.Left)
            && ui.PointerUp(point) && pending.Single() is ArmorCommand { Action: ModuleAction.Toggle } toggleCommand && toggleCommand.Character == hero,
            $"{mode} left click toggles the installed module for the inventory owner");
        pending.Clear();
        Check(ui.PressScreen("inventory", module.Name, point, Meitou.Game.Host.Input.MouseButton.Right)
            && pending.Single() is ArmorCommand { Action: ModuleAction.Remove } remove && remove.Character == hero,
            $"{mode} right click removes the installed module");
        pending.Clear();
        var corner = Center(controls.Single(c => c.Action == extension.Id + ":cell" && c.Argument == "4,4"));
        extension.Pointer = corner;
        var duplicatePreview = Inventory(hero, held: new HeldItemView(strength.Record, strength.Name, "", FcsRecordType.Item,
            "", 1, 2, 2, null, ItemOwner.Of(hero), 0));
        Check(duplicatePreview.Any(c => c.Caption.Contains("Uses 2 power")), $"{mode} duplicate drag preview accepts a free powered slot");
        Inventory(hero);
        var origin = new Vector2(module.Bounds.X + 6, module.Bounds.Y + 6);
        ui.PressScreen("inventory", module.Name, origin, Meitou.Game.Host.Input.MouseButton.Left);
        ui.PointerMove(corner);
        var preview = Inventory(hero);
        Check(preview.Any(c => c.Name.Contains("drag-icon")) && preview.Any(c => c.Name.Contains("drop-preview")),
            $"{mode} live placement preview follows the dragged module");
        ui.PointerUp(corner);
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.Move, X: 4, Y: 4 },
            $"{mode} dragging into the expanded 6x6 area targets the last two columns and rows");
        pending.Clear();
        var free = Center(controls.Single(c => c.Action == extension.Id + ":cell" && c.Argument == "0,0"));
        var grab = new Vector2(module.Bounds.X + 10, module.Bounds.Y + 10);
        ui.PressScreen("inventory", module.Name, grab, Meitou.Game.Host.Input.MouseButton.Left);
        ui.PointerMove(free);
        ui.PointerUp(free);
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.Move, X: 0, Y: 0 },
            $"{mode} releasing a drag moves the installed item instead of removing it");
        pending.Clear();
        ui.PressScreen("inventory", module.Name, grab, Meitou.Game.Host.Input.MouseButton.Left);
        ui.PointerMove(new Vector2(1200, 600));
        ui.PointerUp(new Vector2(1200, 600));
        Check(pending.Count == 0, $"{mode} dragging outside both windows cancels the move");
        ui.PressScreen("inventory", module.Name, grab, Meitou.Game.Host.Input.MouseButton.Left);
        ui.PointerMove(new Vector2(root.X + 50, root.Y + 90));
        ui.PointerUp(new Vector2(root.X + 50, root.Y + 90));
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.Remove }, $"{mode} drag back into inventory uninstalls");
        pending.Clear();
        var moved = Inventory(hero, 920);
        Check(Find(moved, "cell").Bounds.X < moved.Single(c => c.Name == "Root").Bounds.X, $"{mode} drawer flips at right edge");
        Switch(small);
        var compact = Inventory(hero);
        Check(compact.Count(c => c.Action == extension.Id + ":cell") == 6
            && compact.Count(c => c.Action == extension.Id + ":recover") == 3, $"{mode} 3x2 grid shows recovery for all overflow");
        Check(compact.Count(c => c.Caption == "×" && !c.Enabled) == 2,
            $"{mode} a partially fitting module marks its occupied cells as reserved");
        ui.DispatchScreen("inventory", Find(compact, "recover").Name);
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.Remove } recovery && recovery.Torso == small,
            $"{mode} recovery action targets the equipped torso");
        pending.Clear();
        Switch(large);
        Check(Inventory(hero).Count(c => c.Action == extension.Id + ":cell") == 48, $"{mode} 8x6 grid resizes without reopening inventory");
        Switch(ordinary);
        var idle = Inventory(hero);
        Check(HasPanel(idle) && Find(idle, "toggle").Enabled && idle.Any(c => c.Caption == catalog.Text["noTorso"])
            && !idle.Any(c => c.Action == extension.Id + ":cell"), $"{mode} ordinary armor keeps MODULES visible with no active grid");
        RestoreTestLoadout();
        Check(HasPanel(Inventory(hero)), $"{mode} re-equipping Dorulak restores access");
        Check(!HasPanel(Inventory(other)), $"{mode} changing inventory owner closes the drawer");
        var available = Inventory(other);
        ui.DispatchScreen("inventory", Find(available, "toggle").Name);
        available = Inventory(other);
        var source = Find(available, "source");
        var destination = Center(Find(available, "cell"));
        ui.PressScreen("inventory", source.Name, Center(source), Meitou.Game.Host.Input.MouseButton.Left);
        ui.PointerMove(destination);
        ui.PointerUp(destination);
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.Install, X: 0, Y: 0 } add && add.Character == other,
            $"{mode} drag from inventory list installs for the correct character");
        pending.Clear();
        Check(available.Count(c => c.Action == extension.Id + ":source") == 5 && available.Any(c => c.Caption == "+6 PWR"),
            $"{mode} first five sources include the upgraded generator");
        ui.DispatchScreen("inventory", Find(available, "next").Name);
        var secondPage = Inventory(other);
        Check(secondPage.Count(c => c.Action == extension.Id + ":source") == 5
            && catalog.Modules.Skip(5).Take(3).All(m => secondPage.Any(c => c.Argument == m.Record && c.Caption.Contains("+20%"))),
            $"{mode} all three specialist modules appear on page two with scaling");
        ui.DispatchScreen("inventory", Find(secondPage, "next").Name);
        var thirdPage = Inventory(other);
        Check(thirdPage.Any(c => c.Argument == "110-PowerArmorFramework.mod") && thirdPage.Any(c => c.Caption == "0 PWR"),
            $"{mode} passive plates show zero cost on page three");
        ui.DispatchScreen("inventory", Find(thirdPage, "previous").Name);
        ui.DispatchScreen("inventory", Find(Inventory(other), "previous").Name);
        available = Inventory(other);
        var windows = typeof(UiHost).Assembly.GetType("Meitou.Game.Ui.InventoryWindows", true)!;
        var window = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(windows);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var hand = windows.GetField("Held", flags)!;
        var nativeDrop = windows.GetMethod("PlaceHeldAt", flags)!;
        var lifted = new HeldItemView(strength.Record, strength.Name, "", FcsRecordType.Item, "", 1, 2, 2, null, ItemOwner.Of(other), 0);
        extension.Pointer = destination;
        var nativePreview = Inventory(other, held: lifted);
        Check(nativePreview.Any(c => c.Name.Contains("drop-preview")) && nativePreview.Any(c => c.Caption.Contains("Uses 2 power")),
            $"{mode} native drag highlights its footprint and cost");
        windows.GetField("HeldSerial", flags)!.SetValue(window, 42L);
        hand.SetValue(window, lifted with { From = ItemOwner.Of(hero) });
        nativeDrop.Invoke(window, [destination]);
        Check(pending.Count == 0 && hand.GetValue(window) is not null, $"{mode} foreign drag remains in hand");
        hand.SetValue(window, lifted);
        nativeDrop.Invoke(window, [destination]);
        Check(hand.GetValue(window) is null && pending.Single() is ArmorCommand
            { Action: ModuleAction.InstallHeld, X: 0, Y: 0, HeldSerial: 42 } drop && drop.Character == other
            && drop.Record == strength.Record, $"{mode} native PlaceHeldAt routes a module into the open drawer");
        pending.Clear();
        windows.GetField("HeldSerial", flags)!.SetValue(window, 0L);
        hand.SetValue(window, lifted);
        nativeDrop.Invoke(window, [destination]);
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.InstallHeld, HeldSerial: 77 },
            $"{mode} a long drag uses the published lift serial");
        pending.Clear();
        ui.DispatchScreen("inventory", Find(available, "toggle").Name);
        Check(!HasPanel(Inventory(other)), $"{mode} button toggles the drawer off");
        ui.DispatchScreen("inventory", Find(Inventory(other), "toggle").Name);
        Check(HasPanel(Inventory(other)), $"{mode} button reopens the drawer");
        extension.Close();
        Check(!HasPanel(Inventory(other)), $"{mode} closing the inventory resets the drawer");
        pack.Items.Remove(suit);
        var smaller = factory.Create(small)!;
        smaller.Section = "armour";
        pack.Items.Add(smaller);
        system.Reconcile(world);
        ui.DispatchScreen("inventory", Find(Inventory(specialist), "toggle").Name);
        var overflow = Inventory(specialist).Single(c => c.Action == extension.Id + ":recover" && c.Argument == "4,4");
        ui.DispatchScreen("inventory", overflow.Name);
        Check(pending.Single() is ArmorCommand { Action: ModuleAction.Remove, FromX: 4, FromY: 4 },
            $"{mode} recovery targets the chosen duplicate outside the grid");
        pending.Clear();
        extension.Close();
        pack.Items.Remove(smaller);
        pack.Items.Add(suit);
        system.Reconcile(world);
        Check(!Inventory(hero, 25, "inventory-pinned").Any(c => c.Action.StartsWith(extension.Id)), $"{mode} pinned windows stay untouched");
    }
}
Check(diagnostics.Count == 0, "native inventory extension reports no errors");
string invalid = Path.Combine(Path.GetTempPath(), "paf-invalid-" + Guid.NewGuid().ToString("N") + ".json");
try
{
    File.WriteAllText(invalid, """{"formatVersion":1,"armours":[{"id":"bad","name":"bad","pieces":["missing","10-Dorulak.mod","16-Dorulak.mod"]}],"modules":[]}""");
    int count = catalog.Armours.Count;
    bool rejected = false;
    try { catalog.AddFile(invalid, db); } catch (InvalidDataException) { rejected = true; }
    Check(rejected && catalog.Armours.Count == count, "an invalid optional JSON pack is rejected without partial registration");
}
finally { File.Delete(invalid); }

if (args.Contains("--package"))
{
    string package = Path.Combine(repo, "artifacts/package/PowerArmorFramework");
    Directory.CreateDirectory(package);
    FcsWriter.WriteFile(new FcsFile { Author = "Power Armor Framework", Description = "Meitou power armour module framework" },
        Path.Combine(package, "PowerArmorFramework.mod"));
    foreach (string file in new[] { "meitou.json", "powerarmor.json", "README.md" }) File.Copy(Path.Combine(repo, file), Path.Combine(package, file), true);
    File.Copy(typeof(PowerArmorMod).Assembly.Location, Path.Combine(package, "PowerArmorFramework.dll"), true);
    Directory.CreateDirectory(Path.Combine(package, "docs", "examples"));
    foreach (string file in new[] { "docs/Adding-Power-Armor.md", "docs/examples/powerarmor.json" })
        File.Copy(Path.Combine(repo, file), Path.Combine(package, file), true);
    Directory.CreateDirectory(Path.Combine(package, "locales"));
    foreach (var path in Directory.GetFiles(Path.Combine(repo, "locales"), "*.json")) File.Copy(path, Path.Combine(package, "locales", Path.GetFileName(path)), true);
    Directory.CreateDirectory(Path.Combine(package, "icons"));
    foreach (var path in Directory.GetFiles(Path.Combine(repo, "icons"))) File.Copy(path, Path.Combine(package, "icons", Path.GetFileName(path)), true);
    Directory.CreateDirectory(Path.Combine(package, "workbench"));
    foreach (var path in Directory.GetFiles(Path.Combine(repo, "workbench"))) File.Copy(path, Path.Combine(package, "workbench", Path.GetFileName(path)), true);
    var files = Directory.GetFiles(package, "*", SearchOption.AllDirectories)
        .ToDictionary(p => Path.GetRelativePath(package, p), p => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant());
    File.WriteAllText(Path.Combine(repo, "artifacts/checks.json"), JsonSerializer.Serialize(new
    {
        checks = assertions, meitou = typeof(World).Assembly.GetName().Version!.ToString(),
        dllSha256 = files["PowerArmorFramework.dll"], files
    }, ArmorCatalog.Json));
    Console.WriteLine("Packaged " + package);
}
Console.WriteLine($"PASS {assertions} checks against Meitou {typeof(World).Assembly.GetName().Version}");

ItemInstance Wear(Inventory inv, string record)
{
    var piece = factory.Create(record, 1, 65)!;
    piece.Section = piece.EquipmentSection;
    inv.Items.Add(piece);
    return piece;
}

void CheckDetails()
{
    // Use the native recipe and queue builders with an empty snapshot, without starting a game or a GPU.
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var assembly = typeof(UiHost).Assembly;
    object Blank(Type t) => System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(t);
    void Set(object target, string field, object value) => target.GetType().GetField(field, flags)!.SetValue(target, value);
    var player = Blank(assembly.GetType("Meitou.Game.PlayerInterface", true)!);
    var session = Blank(player.GetType().GetProperty("Session", flags)!.PropertyType.Assembly.GetType("Meitou.Game.Host.WorldSession", true)!);
    Set(session, "_held", true);
    Set(session, "_heldCurrent", new WorldSnapshot(0, []));
    Set(player, "<Session>k__BackingField", session);
    Set(player, "_uiHost", ui);
    var runtime = Blank(assembly.GetType("Meitou.Game.Ui.TooltipRuntime", true)!);
    Set(runtime, "<player>P", player);
    Set(runtime, "<ItemRecordOf>k__BackingField", (Func<string, GameRecord?>)(id => db.Find(id)));
    Set(player, "<TooltipRuntime>k__BackingField", runtime);
    var production = Blank(assembly.GetType("Meitou.Game.Ui.ProductionWindows", true)!);
    Set(production, "<player>P", player);
    string[] Build(string name, params object[] parameters)
    {
        var panels = (System.Runtime.CompilerServices.ITuple)production.GetType().GetMethod(name, flags)!.Invoke(production, parameters)!;
        var lines = (System.Collections.IList)panels[1]!;
        return lines.Cast<object>().SelectMany(line => new[] {
            line.GetType().GetProperty("Label")!.GetValue(line) + "=" + line.GetType().GetProperty("Value")!.GetValue(line),
            line.GetType().GetProperty("Tooltip")!.GetValue(line) as string ?? "" }).ToArray();
    }
    var tips = typeof(UiHost).GetMethod("ItemTooltipLines", flags)!;
    foreach (var m in catalog.Modules)
    {
        var context = new UiItemTooltipContext(m.Record, m.Name, "", 1, 0, 1);
        var lines = (IReadOnlyList<UiItemTooltipLine>)tips.Invoke(ui, [context])!;
        var details = m.Details(catalog.Text).Select(l => l.Label + "=" + l.Value).ToArray();
        Check(lines.Select(l => l.Label + "=" + l.Value).SequenceEqual(details)
            && db.Find(m.Record)!.GetString("description").Contains(catalog.Text.Description(m)!),
            m.Name + " has a specific description and item tooltip stats");
        var option = new CraftOptionView(m.Record, m.Name, CraftKind.Item, 0, 2, [], true);
        var craft = new CraftView([(m.Record, m.Name, 0f, 2f)], false, []);
        var queue = Build("BuildCraftQueueLines", "workbench", craft, 0, new[] { option });
        var recipe = Build("BuildCraftOptionLines", "workbench", option);
        var withProduct = Build("BuildCraftOptionLines", "workbench", option with
            { Product = new InventoryItemView(0, m.Record, m.Name, "main", 0, 0, m.Width, m.Height, 1, 0, 1) });
        Check(new[] { queue, recipe, withProduct }.All(panel =>
            panel.Contains(m.Description(catalog.Text)) && details.All(want => panel.Count(r => r == want) == 1)),
            m.Name + " shows each detail once in the recipe, product preview and queue");
    }
    Check(!Build("BuildCraftOptionLines", "workbench", new CraftOptionView(ArmorWorkbench.Servo, "Servo", CraftKind.Item, 0, 1, [], true))
        .Any(r => r.StartsWith("Grid size=")), "ordinary recipes keep their original details");
}

void CheckSpecialModules()
{
    var system = new ArmorSystem(catalog, factory, logs.Add);
    using var w = NewWorld(system);
    var id = Spawn(w, "Engineer");
    var owner = w.Characters.Cold(id.Slot)!;
    var inv = owner.Inventory!;
    var stats = owner.Stats!;
    stats[StatsEnumerated.Perception] = 13;
    stats[StatsEnumerated.Crossbows] = 27;
    var gear = pieces.Select(piece => Wear(inv, piece)).ToArray();
    system.Ready(w, false);
    ArmorView View() => system.Views[id];
    void Fit(string attribute, int x, int y, bool remove = false)
    {
        var m = catalog.Modules.Single(m => m.Attribute == attribute);
        if (!remove && !inv.Items.Any(i => i.Record == m.Record) && !inv.Add(factory.Create(m.Record)!)) throw new Exception("Missing test space");
        system.Inputs(w, [new ArmorCommand(id, remove ? ModuleAction.Remove : ModuleAction.Install,
            m.Record, x, y, x, y, View().Revision, cuirass) { Tick = w.Tick }]);
    }
    void Toggle(string attribute, int x, int y) => system.Inputs(w, [new ArmorCommand(id, ModuleAction.Toggle,
        catalog.Modules.Single(m => m.Attribute == attribute).Record, FromX: x, FromY: y,
        Revision: View().Revision, Torso: cuirass) { Tick = w.Tick }]);
    Fit("Visor", 4, 5);
    Check(View().Installed.Single() is { Width: 2, Height: 1 } && stats[StatsEnumerated.Perception] == 33
        && stats[StatsEnumerated.Crossbows] == 47 && View().Used == 4, "visor fits the last row and adds 20 to both skills");
    Fit("ImprovedServos", 0, 0);
    Check(View().Installed.Last() is { Width: 3, Height: 3 } && stats.Strength == 58 && View().Used == 8,
        "improved servos add 30 flat strength after cuirass assistance");
    gear[1].Section = "main";
    system.Reconcile(w);
    Check(View() is { Capacity: 6, Demand: 8, Used: 4 } && stats.Strength == 28,
        "carried greaves stop supplying power and suspend the second module");
    Check(View().Bonuses.Length == 4 && View().Bonuses.Contains(new BonusView("Strength", "+8"))
        && View().Bonuses.Contains(new BonusView("Crossbows", "+20")) && View().Bonuses.Contains(new BonusView("Perception", "+20")),
        "offline servos do not count, both visor skills and the torso bonus remain visible");
    Fit("WeightReduction", 3, 0);
    Check(View().Installed.Last() is { Width: 3, Height: 3, Online: true } && View().Demand == 8
        && gear[1].UnitWeight == 20 && inv.ContentWeight() == 59, "passive plates fit during a power deficit and exclude carried gear");
    gear[1].Section = gear[1].EquipmentSection;
    system.Reconcile(w);
    Check(View().Capacity == 8 && stats.Strength == 58 && inv.ContentWeight() == 54 && gear[0].UnitWeight == 25.5f,
        "all three upgrades run together at 8 power and lighten the full 72 kg suit to 54 kg");
    Toggle("WeightReduction", 3, 0);
    Check(View().Bonuses.All(b => b.Name != "Suit weight") && View().Bonuses.Contains(new BonusView("Strength", "+38")),
        "toggling plates off removes their effect while online servos and torso stack");
    Check(inv.ContentWeight() == 72 && View().Used == 8, "switching off passive plates restores weight without changing demand");
    Toggle("WeightReduction", 3, 0);
    Toggle("Visor", 4, 5);
    Check(View() is { Used: 4, Demand: 4 } && stats[StatsEnumerated.Crossbows] == 27 && stats[StatsEnumerated.Perception] == 13,
        "switching off a visor frees power and removes both bonuses");
    Toggle("Visor", 4, 5);
    var spare = factory.Create(cuirass, 1, 65)!;
    spare.Section = "main";
    inv.Items.Add(spare);
    system.Reconcile(w);
    Check(spare.UnitWeight == 34 && inv.ContentWeight() == 88, "an identical carried cuirass keeps its weight");
    inv.Items.Remove(spare);
    Fit("WeightReduction", 0, 3);
    Check(View().Bonuses.Contains(new BonusView("Suit weight", "-43.75%")), "two plates report the combined multiplicative reduction");
    Check(inv.ContentWeight() == 40.5f, "a second passive copy reduces only remaining weight");
    Toggle("WeightReduction", 3, 0);
    Check(inv.ContentWeight() == 54 && View().Installed.Single(m => m.SwitchedOff).X == 3
        && View().Installed.Last().Online, "manual switches target the selected copy of a duplicate module");
    Toggle("WeightReduction", 3, 0);
    Fit("WeightReduction", 0, 3, true);
    Check(inv.ContentWeight() == 54, "uninstalling plates restores exactly one discount");
    gear[0].Section = "main";
    system.Reconcile(w);
    Check(system.Views[id].Torso.Width == 0 && stats.Strength == 20 && stats[StatsEnumerated.Perception] == 13
        && stats[StatsEnumerated.Crossbows] == 27 && inv.ContentWeight() == 72, "removing the torso restores all weights and attributes");
    gear[0].Section = "armour";
    system.Reconcile(w);
    Check(View().Installed.Length == 0 && stats.Strength == 28 && View().Used == 0, "re-equipping starts with an empty grid");
    Fit("Visor", 4, 5);
    Fit("ImprovedServos", 0, 0);
    Fit("WeightReduction", 3, 0);
    Fit("WeightReduction", 3, 0, true);
    Check(inv.ContentWeight() == 72, "removing the last plate restores graded weights");
    Fit("WeightReduction", 3, 0);
    Toggle("Visor", 4, 5);
    try
    {
        SaveCapture.Capture(w, data, new SaveClock(2, 10, 0)).Write(saveFolder);
        var restored = new ArmorSystem(catalog, factory, logs.Add);
        using var copy = NewWorld(restored);
        SaveLoader.Load(copy, SaveGame.Load(saveFolder), data);
        restored.Ready(copy, true);
        var restoredView = restored.Views.Values.Single(v => v.Name == "Engineer");
        var engineer = copy.Characters.Cold(restoredView.Character.Slot)!;
        Check(restoredView is { Used: 4, Capacity: 8, Installed.Length: 3 } && engineer.Inventory!.ContentWeight() == 54
            && engineer.Stats!.Strength == 58 && engineer.Stats[StatsEnumerated.Crossbows] == 27
            && restoredView.Installed.First() is { SwitchedOff: true, Online: false },
            "native save restores manual switches and active modules independently");
    }
    finally { if (Directory.Exists(saveFolder)) Directory.Delete(saveFolder, true); }
}

void CheckPower()
{
    var system = new ArmorSystem(catalog, factory, logs.Add);
    using var w = NewWorld(system);
    var id = Spawn(w, "Technician");
    var owner = w.Characters.Cold(id.Slot)!;
    var inv = owner.Inventory!;
    var stats = owner.Stats!;
    stats[StatsEnumerated.Athletics] = 20;
    var torso = factory.Create(cuirass)!;
    torso.Section = "armour";
    inv.Items.Add(torso);
    system.Ready(w, false);
    var generator = catalog.Modules.Single(m => m.IsGenerator);
    var runner = catalog.Modules.Single(m => m.Attribute == "Athletics");
    ArmorView View() => system.Views[id];
    void Send(ModuleAction action, ModuleDefinition m, int x, int y, long serial = 0)
    {
        w.Commands.Enqueue(new ArmorCommand(id, action, m.Record, x, y, x, y, View().Revision, View().Torso.Record, serial) { Tick = w.Tick });
        w.ApplyPausedInterfaceCommands();
    }
    Check(View().Capacity == 4, "cuirass power starts at four");
    foreach (var (piece, capacity) in pieces.Skip(1).Zip(new[] {6, 7, 8}))
    {
        Wear(inv, piece);
        system.Reconcile(w);
        Check(View().Capacity == capacity, $"{piece} increases equipped power to {capacity}");
    }
    Check(stats.Strength == 28 && View().Bonuses is [{ Name: "Strength", Value: "+8" }, { Name: "Stagger resist", Value: "60%" }, { Name: "Acid water", Value: "100%" }] && View().Installed.Length == 0,
        "the empty cuirass grants 40% of trained strength without using power");
    stats[StatsEnumerated.Strength] = 50;
    stats.Modifiers.Set("other-test", StatsEnumerated.Strength, 7);
    system.Reconcile(w);
    Check(stats.Strength == 77 && View().Bonuses is [{ Name: "Strength", Value: "+20" }, { Name: "Stagger resist", Value: "60%" }, { Name: "Acid water", Value: "100%" }], "torso tracks training and ignores external modifiers");
    stats.Modifiers.RemoveAll("other-test");
    stats[StatsEnumerated.Strength] = 0;
    system.Reconcile(w);
    Check(stats.Strength == 0 && stats.Modifiers.All.All(m => m.Key != ArmorSystem.ModifierKey),
        "zero trained strength clears an earlier percentage bonus");
    stats[StatsEnumerated.Strength] = 20;
    system.Reconcile(w);
    var nativeType = typeof(World).Assembly.GetType("Meitou.Simulation.Player.HeldItems", true)!;
    var handler = Activator.CreateInstance(nativeType, data)!;
    var input = nativeType.GetMethod("Input", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
    void Lift(ItemInstance item, long serial)
    {
        int index = inv.All().ToList().IndexOf(item);
        var token = new InventoryItemToken(index, item.Record, item.Section, item.X, item.Y, item.Quantity, item.Quality);
        input.Invoke(handler, [w, new LiftItem(id, ItemOwner.Of(id), token, 1) { Serial = serial, Tick = w.Tick }]);
        Check(w.Player.Held?.Item.Record == item.Record && !inv.All().Contains(item) && w.Player.HeldSerial == serial,
            "native lift from " + item.Section + " puts only the original module in hand");
    }
    var cargo = factory.Create(strength.Record)!;
    cargo.StolenFrom = 75;
    inv.Add(cargo);
    Lift(cargo, 9);
    Send(ModuleAction.InstallHeld, strength, 0, 0, 8);
    Check(w.Player.Held is not null && View().Installed.Length == 0, "stale native drag cannot take an item");
    Send(ModuleAction.InstallHeld, strength, 0, 0, 9);
    Check(w.Player.Held is null && View().Used == 2 && stats.Strength == 39, "native drag installs while paused");
    stats[StatsEnumerated.Strength] = 50;
    system.Reconcile(w);
    Check(stats.Strength == 85.5f && stats.Stored(StatsEnumerated.Strength) == 50 && View().Bonuses is [{ Name: "Strength", Value: "+35.5" }, { Name: "Stagger resist", Value: "60%" }, { Name: "Acid water", Value: "100%" }],
        "strength 50 plus 40% and one 8 + 15% module gives 85.5 without compounding");
    stats[StatsEnumerated.Strength] = 20;
    Send(ModuleAction.Remove, strength, 0, 0);
    Check(inv.All().Single(i => i.Record == strength.Record).StolenFrom == 75, "drag and return preserve ownership metadata");
    Send(ModuleAction.Install, strength, 0, 0);
    inv.Add(factory.Create(dexterity.Record)!);
    inv.Add(factory.Create(toughness.Record)!);
    Send(ModuleAction.Install, dexterity, 2, 0);
    Send(ModuleAction.Install, toughness, 4, 0);
    var bag = db.OfType(FcsRecordType.Container)
        .Where(r => r.BaseName.Contains("backpack", StringComparison.OrdinalIgnoreCase)).Select(r => factory.Create(r.StringId)).First(i => i?.Contents is not null)!;
    bag.Section = "backpack_attach";
    inv.Items.Add(bag);
    var chip = factory.Create(runner.Record)!;
    chip.Section = "backpack_content";
    bag.Contents!.Items.Add(chip);
    Lift(chip, 10);
    Send(ModuleAction.InstallHeld, runner, 0, 2, 10);
    Check(View() is { Used: 5, Demand: 5, Capacity: 8 } && View().Message == catalog.Text["noPower"]
        && w.Player.Held?.Item.Record == runner.Record && stats[StatsEnumerated.Athletics] == 20,
        "over-budget backpack drop keeps module in hand and leaves stats untouched");
    inv.Add(factory.Create(generator.Record)!);
    Send(ModuleAction.Install, generator, 2, 2);
    Send(ModuleAction.InstallHeld, runner, 0, 0, 10);
    Check(w.Player.Held is not null && View().Message == catalog.Text["fit"], "overlap preserves the lifted module");
    Send(ModuleAction.InstallHeld, runner, 0, 2, 10);
    Check(View() is { Used: 9, Demand: 9, Capacity: 14 } && stats[StatsEnumerated.Athletics] == 30
        && w.Player.Held is null && !inv.All().Any(i => i.Record == runner.Record), "generator powers all four stat modules");
    Send(ModuleAction.Toggle, generator, 2, 2);
    Check(View() is { Used: 5, Demand: 9, Capacity: 8 } && View().Installed.Single(m => m.SwitchedOff).Record == generator.Record
        && View().Installed.Single(m => !m.Online && !m.SwitchedOff).Record == runner.Record,
        "switching off a generator distinguishes manual off from insufficient power");
    Send(ModuleAction.Toggle, strength, 0, 0);
    Check(View() is { Used: 7, Demand: 7 } && stats.Strength == 28 && stats[StatsEnumerated.Athletics] == 30,
        "freed power wakes the next consumer while paused");
    var prior = View();
    var move = new ArmorCommand(id, ModuleAction.Move, strength.Record, 0, 4, 0, 0, prior.Revision, cuirass) { Tick = w.Tick };
    system.Inputs(w, [move]);
    Check(View().Installed.First() is { SwitchedOff: true, X: 0, Y: 4 } && View().Used == 7,
        "moving a disabled copy keeps the switch and priority intact");
    system.Inputs(w, [move with { Action = ModuleAction.Toggle, FromY = 4 }]);
    Check(View().Installed.First().SwitchedOff && View().Message == catalog.Text["stale"], "stale clicks cannot change a moved module");
    system.Inputs(w, [move with { FromY = 4, Y = 0, Revision = View().Revision }]);
    Send(ModuleAction.Toggle, strength, 0, 0);
    Check(View().Installed.First().Online && View().Installed.Last().Online == false && stats.Strength == 39,
        "switching back on retains original installation priority");
    Send(ModuleAction.Toggle, runner, 0, 2);
    Send(ModuleAction.Toggle, generator, 2, 2);
    Check(View() is { Used: 5, Demand: 5, Capacity: 14 } && View().Installed.Last().SwitchedOff
        && stats[StatsEnumerated.Athletics] == 20, "restored power cannot wake a manually disabled consumer");
    Send(ModuleAction.Toggle, runner, 0, 2);
    Send(ModuleAction.Remove, generator, 2, 2);
    Check(View() is { Used: 5, Demand: 9, Capacity: 8 } && View().Installed.Single(m => !m.Online).Record == runner.Record
        && stats[StatsEnumerated.Athletics] == 20 && stats.Strength == 39, "removing generator suspends last consumer without losing it");
    var reload = new ArmorSystem(catalog, factory, logs.Add);
    reload.Ready(w, true);
    Check(reload.Views[id].Installed.Single(m => !m.Online).Record == runner.Record, "saved installation order preserves power priority");
    Send(ModuleAction.Install, generator, 2, 2);
    Check(View().Used == 9 && stats[StatsEnumerated.Athletics] == 30, "restoring power automatically reactivates the offline module");
    var specialists = new[] { StatsEnumerated.Perception, StatsEnumerated.MeleeAttack, StatsEnumerated.MartialArts };
    inv.Add(factory.Create(generator.Record)!);
    Send(ModuleAction.Install, generator, 4, 2);
    for (int index = 0; index < specialists.Length; index++)
    {
        var stat = specialists[index];
        stats[stat] = 40;
        var upgrade = catalog.Modules.Single(m => m.IsStat && m.Stat == stat && m.BonusPercent > 0);
        inv.Add(factory.Create(upgrade.Record)!);
        Send(ModuleAction.Install, upgrade, index * 2, 4);
        Check(stats[stat] == 54 && stats.Stored(stat) == 40, stat + " grants 6 plus 20% of its own trained skill");
    }
    Check(View() is { Capacity: 20, Used: 18, Installed.Length: 9 } && View().Bonuses.Length == 10
        && View().Bonuses.Contains(new BonusView("Generators", "+12 PWR")),
        "all seven attributes and two generators fit a full Dorulak grid");
    Send(ModuleAction.Remove, generator, 4, 2);
    Check(View().Capacity == 14 && stats[StatsEnumerated.Perception] == 54 && stats[StatsEnumerated.MeleeAttack] == 40
        && stats[StatsEnumerated.MartialArts] == 54, "low power drops the unaffordable specialist and runs the next one");
    inv.Items.Remove(torso);
    var alt = factory.Create(small)!;
    alt.Section = "armour";
    inv.Items.Add(alt);
    system.Reconcile(w);
    Check(View() is { Capacity: 5, Used: 2 } && stats[StatsEnumerated.Athletics] == 20
        && stats.Strength == 31 && specialists.All(stat => stats[stat] == 40),
        "smaller torso excludes out-of-bounds generation and bonuses");
    inv.Items.Remove(alt);
    system.Reconcile(w);
    Check(system.Views[id].Torso.Width == 0 && stats.Strength == 20 && stats[StatsEnumerated.Athletics] == 20,
        "unequipping removes all power armor effects");
}

void Command(ModuleAction action, string record = "", int x = 0, int y = 0, int fromX = -1, int fromY = -1)
{
    system.Inputs(world, [new ArmorCommand(hero, action, record, x, y, fromX, fromY, system.Views[hero].Revision, system.Views[hero].Torso.Record) { Tick = world.Tick }]);
}
void Equip(string record)
{
    var item = factory.Create(record)!;
    item.Section = item.EquipmentSection;
    inventory.Items.Add(item);
}
World NewWorld(ArmorSystem s) => new(new WorldSettings { Seed = 123, PublishSnapshots = false }, new OpenGroundWalkability((_, _) => 0), [s]);
CharacterId Spawn(World w, string name)
{
    w.Player.Faction = data.PlayerFaction;
    var race = db.OfType(FcsRecordType.Race).First(r => r.BaseName == "Greenlander");
    var template = db.OfType(FcsRecordType.Character).First(r => r.GetReferences("race").Any(reference => reference.TargetStringId == race.StringId));
    var squad = new Squad { Id = w.Squads.NextId(), TemplateId = "12-Dorulak.mod", Faction = data.PlayerFaction, HomeCentre = Vector2.Zero, HomeRadius = 10 };
    w.Squads.Add(squad);
    if (w.Player.Squad < 0) w.Player.Squad = squad.Id;
    var appearance = new CharacterAppearance { Race = race };
    typeof(CharacterAppearance).GetProperty("Loadout")!.SetValue(appearance, new Loadout
    { Seed = 1, Race = race, Female = false, Appearance = new AppearanceFile { Record = new FcsRecord() } });
    var character = new CharacterCold
    {
        Name = name, RecordId = template.StringId, IsPlayer = true, Faction = data.PlayerFaction, SquadId = squad.Id,
        Race = RaceData.From(race, db), Stats = new CharacterStats(), Medical = MedicalState.Create(RaceData.From(race, db), 20), Appearance = appearance, Inventory = new Inventory()
    };
    foreach (var stat in new[] { StatsEnumerated.Strength, StatsEnumerated.Dexterity, StatsEnumerated.Toughness }) character.Stats[stat] = 20;
    var id = w.Characters.Spawn(new CharacterHot { Health = 100 }, character, 0);
    squad.Members.Add(id); squad.Leader = id;
    return id;
}
ulong HashRun(int threads)
{
    var s = new ArmorSystem(catalog, factory, logs.Add);
    using var w = new World(new WorldSettings { Seed = 123, Threads = threads, MinPartitionSize = 1, PublishSnapshots = false },
        new OpenGroundWalkability((_, _) => 0), [s]);
    var id = Spawn(w, "Hash");
    var body = factory.Create(cuirass)!;
    body.Section = body.EquipmentSection;
    w.Characters.Cold(id.Slot)!.Inventory!.Items.Add(body);
    s.Ready(w, false);
    s.Inputs(w, [new ArmorCommand(id, ModuleAction.TestKit, Torso: cuirass) { Tick = 0 }]);
    w.RunTicks(3);
    return w.StateHash();
}
void CheckWikiSuit()
{
    var docs = Path.Combine(repo, "docs");
    var example = File.ReadAllText(Path.Combine(docs, "examples", "powerarmor.json")).ReplaceLineEndings("\n");
    var page = File.ReadAllText(Path.Combine(docs, "Adding-Power-Armor.md")).ReplaceLineEndings("\n");
    Check(page.Contains(example), "wiki and downloadable JSON agree");

    // Substitute real fixture IDs without changing the user's registry or registering its torso twice.
    var registry = new ArmorCatalog(catalog.Text);
    LoadPackJson(registry, example.Replace("-Ranger.mod", "-Dorulak.mod"));
    registry.Modules.AddRange(catalog.Modules);
    var sim = new ArmorSystem(registry, factory, Console.WriteLine);
    using var w = NewWorld(sim);
    var id = Spawn(w, "Ranger");
    var inv = w.Characters.Cold(id.Slot)!.Inventory!;
    ArmorView View() => sim.Views[id];
    Wear(inv, "10-Dorulak.mod");
    sim.Ready(w, false);
    Check(View().Torso is { Width: 5, Height: 4 } && View().Capacity == 3 && registry.CraftPieces.Count == 0,
        "wiki torso activates a 5x4 grid with 3 power and leaves crafting unchanged");
    var legs = Wear(inv, "16-Dorulak.mod");
    Wear(inv, "19-Dorulak.mod");
    Wear(inv, "21-Dorulak.mod");
    sim.Reconcile(w);
    foreach (var (key, x) in new[] { ("paf.visor", 0), ("c1.silent_servos", 2) })
    {
        var record = registry.Modules.Single(m => m.Id == key).Record;
        if (!inv.Add(factory.Create(record)!)) throw new Exception("Missing space in Ranger inventory");
        sim.Inputs(w, [new ArmorCommand(id, ModuleAction.Install, record, x, 0,
            Revision: View().Revision, Torso: View().Torso.Record) { Tick = w.Tick }]);
    }
    Check(View() is { Capacity: 7, Used: 6 }, "wiki visor and servos use 6 of 7 power");
    inv.Items.Remove(legs);
    sim.Reconcile(w);
    Check(View() is { Capacity: 5, Used: 4 } && !View().Installed.Single(i => i.Record == silent.Record).Online,
        "wiki servos go offline when greaves are removed");
    inv.Items.Add(legs);
    sim.Reconcile(w);
    Check(View().Used == 6 && View().Installed.All(i => i.Online), "wiki servos resume after re-equipping greaves");
}

void CheckWorkbench()
{
    var production = new ProductionSystem(data);
    using var w = new World(new WorldSettings { Seed = 456, PublishSnapshots = false },
        new OpenGroundWalkability((_, _) => 0), [production]);
    w.Player.Faction = data.PlayerFaction;
    var menu = new BuildMenu(BuildingBuildData.LoadAll(db));
    w.Research.Set(db, [ResearchGate.DefaultStartId]);
    Check(!w.Research.IsUnlocked(ArmorWorkbench.Building), "new games require Plate Armour Crafting for the bench");
    w.Research.Set(db, [ArmorWorkbench.PlateTech]);
    var research = ResearchData.From(db.Find(ArmorWorkbench.WorkbenchTech)!);
    Check(!w.Research.IsUnlocked(ArmorWorkbench.Building) && w.Research.IsUnlocked(ArmorWorkbench.ModuleChest)
        && research.Requirements.SequenceEqual([ArmorWorkbench.PlateTech])
        && research.Cost.SequenceEqual([(ArmorWorkbench.AiCore, 1)])
        && db.Find(ArmorWorkbench.AiCore)!.BaseName == "AI Core" && research.Level == 5 && research.Time == 8,
        "Plate Armour Crafting keeps storage but requires separate workbench research costing one AI Core");
    w.Research.Set(db, [ArmorWorkbench.PlateTech, ArmorWorkbench.WorkbenchTech]);
    var entry = menu.Groups("CRAFTING", w.Research.Unlocked).Single(g => g.Default.Id == ArmorWorkbench.Building).Default;
    Check(entry.Name == "Power Armor Workbench" && entry.IsInteriorFurniture && !entry.IsExteriorFurniture
        && entry.Materials.SequenceEqual(new[] { new MaterialCost(ArmorWorkbench.Iron, 6), new MaterialCost(ArmorWorkbench.Electrical, 2) }),
        "Power Armor Workbench research exposes the indoor bench with its two construction costs");
    Check(w.Research.IsUnlocked("2257-gamedata.base") && w.Research.IsUnlocked("2261-gamedata.base"),
        "vanilla smithy and plate station research unlocks are preserved");
    var part = db.Find(db.Find(ArmorWorkbench.Building)!.GetReferences("parts").Single().TargetStringId)!;
    bool Exists(string path) => File.Exists(Path.Combine(install.Root, path.Replace('\\', '/')));
    Check(Exists(part.Filenames["phs or mesh"]) && Exists(part.Filenames["xml collision"])
        && part.GetReferences("material").All(m => db.Find(m.TargetStringId) is not null), "workbench mesh, collision and material resolve");
    var meshPath = part.Filenames["phs or mesh"];
    var geo = Meitou.Data.Ogre.OgreMeshReader.ReadFile(meshPath);
    var shapes = Meitou.Data.Physics.CollisionFile.ReadFile(part.Filenames["xml collision"]).Shapes;
    var locator = new Meitou.Data.Ogre.AssetLocator(install);
    var resolver = new Meitou.Game.Rendering.Objects.MaterialResolver(db, null, locator);
    var surfaces = resolver.Candidates(meshPath, geo.SubMeshes.Single());
    Check(geo.SubMeshes.Single().Indices.Indices.Length is > 12000 and < 45000 && shapes.Count == 4
        && shapes.All(shape => shape.HalfExtents.Y > 0), "custom mesh and four collision boxes load through Meitou");
    Check(shapes.All(shape => shape.Pose.Translation.Y - shape.HalfExtents.Y > 0),
        "front approach and worker origin are outside workbench collision");
    var texture = db.Find(ArmorWorkbench.Material)!.Filenames["texture map"];
    Check(surfaces.Any(m => m.Diffuse == texture) && Meitou.Data.Textures.DdsReader.ReadFile(texture) is { Width: 2048, Height: 2048, MipCount: 12 },
        "native material resolver finds the station texture atlas");
    foreach (var id in new[] { ArmorWorkbench.Processor, ArmorWorkbench.Servo, ArmorWorkbench.Frame, ArmorWorkbench.Plating })
    {
        var record = db.Find(id)!;
        var modelPath = record.Filenames["mesh"];
        var model = Meitou.Data.Ogre.OgreMeshReader.ReadFile(modelPath).SubMeshes.Single();
        Check(model.Indices.Indices.Length is > 300 and < 10000 && resolver.Candidates(modelPath, model).Any(m => m.Diffuse == texture),
            record.Name + " has an original model using the shared material atlas");
        var clip = new UiRect(0, 0, 320, 360);
        var windows = typeof(UiHost).Assembly.GetType("Meitou.Game.Ui.ProductionWindows", true)!;
        var instance = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(windows);
        var rows = new List<UiControl>();
        windows.GetMethod("ResearchLine", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!
            .Invoke(instance, [rows, "craft-row-1", new UiRect(10, 20, 240, 24), 240f, clip, "craft-queue:" + id,
                (record.Name, "1h"), Vector4.One, 0f]);
        CraftIcons.Decorate(rows, File.Exists);
        var picture = rows.Single(r => r.Type == "ImageBox");
        Check(picture.Properties["ImageTexture"] == "file:" + record.Filenames["icon"]
            && picture.Pickable == false && picture.Clip == clip && rows[1].Bounds.X > picture.Bounds.X + picture.Bounds.Width
            && rows[0].Action == "craft-queue:" + id, record.Name + " has a clipped, click-through crafting icon");
        Check(!ItemIcons.Renders(record) && Exists(record.Filenames["icon"]) && Exists(record.Filenames["physics file"])
            && factory.Create(id) is { Width: 2, Height: 2, StackLimit: 10 },
            record.Name + " has a working inventory footprint, icon and model");
    }
    var icons = new ItemIcons(db, path => File.Exists(path) ? path : locator.FindInGroup(path, "Icons"), new ItemIconCache([]));
    var cases = catalog.Modules.Select(m => db.Find(m.Record)!.Filenames["mesh"]).Distinct().ToArray();
    var moduleMesh = Meitou.Data.Ogre.OgreMeshReader.ReadFile(cases.Single()).SubMeshes.Single();
    Check(cases.Single().EndsWith("PAF_Module.mesh") && resolver.Candidates(cases.Single(), moduleMesh).Any(m => m.Diffuse == texture),
        "all modules share one OGRE model with the station material");
    foreach (var module in catalog.Modules)
    {
        var icon = icons.Choose(module.Record, "", "");
        Check(icon.Source == ItemIconSource.File && icon.File == module.IconPath && Exists(icon.File),
            module.Name + " uses its own static inventory icon: " + icon);
    }
    var pos = new Vector3(20, 0, 20);
    var site = new BuildSite { Id = w.Buildings.NewId(Meitou.Data.World.WorldLayout.ZoneOf(pos.X, pos.Z)),
        Record = entry.Id, Owner = data.PlayerFaction, Position = pos, Town = w.Buildings.AddTown(pos, data.PlayerFaction).Number,
        Materials = [], Complete = true };
    var meshes = Meitou.Data.World.WorldObjectLayout.Building(db, db.Find(entry.Id)!, site.Id, pos, Quaternion.Identity);
    Check(meshes.Count > 0 && meshes.All(m => Exists(m.MeshPath)), "native placement resolves the workbench's visible geometry");
    w.Buildings.Add(site);
    var machine = production.Ensure(w, site)!;
    var bench = machine.Data.Craft!;
    Check(machine.Data.PowerOutput == -10 && machine.Data.Stat == 8 && machine.Inputs.Length == 2
        && bench.Options.Count == 8 + catalog.Modules.Count && bench.Options.Count(o => o.Kind == CraftKind.Armour) == 4,
        "native machine offers four armor pieces, sixteen modules and four components");
    Check(bench.Options.All(o => production.CanCraft(w, bench, o) == (o.Kind == CraftKind.Item)),
        "component and module recipes are available before Dorulak Power Armour");
    void Queue(string key) => production.Inputs(w, [new QueueCraft(site.Id, key) { Tick = w.Tick }]);
    Queue("10-Dorulak.mod");
    Check(machine.Craft!.Queue.Count == 0, "the crafting queue rejects unresearched armor");
    Check(production.Learn(w, "23-Dorulak.mod") && bench.Options.All(o => production.CanCraft(w, bench, o)),
        "Dorulak Power Armour unlocks all four original pieces");
    var smith = MachineData.From(db, db.Find("2257-gamedata.base")!)!;
    Check(smith.Craft!.Options.All(o => !catalog.CraftPieces.Contains(o.Item)) && smith.Craft.Options.Any(o => o.Item == "549-gamedata.base")
        && smith.Inputs.Any(i => i.Item == ArmorWorkbench.ArmorPlate), "smithy offers its ordinary recipes without Dorulak");
    Check(db.OfType(FcsRecordType.BuildingFunctionality).Where(f => f.GetReferences("armour crafts")
        .Any(r => catalog.CraftPieces.Contains(r.TargetStringId))).Single().StringId == ArmorWorkbench.Function,
        "Power Armor Workbench is the only Dorulak crafting station");
    var forge = production.Ensure(w, new BuildSite { Id = w.Buildings.NewId(Meitou.Data.World.WorldLayout.ZoneOf(pos.X, pos.Z)),
        Record = "2257-gamedata.base", Owner = data.PlayerFaction, Position = pos, Town = site.Town,
        Materials = [], Complete = true })!;
    foreach (string id in catalog.CraftPieces) production.Inputs(w, [new QueueCraft(forge.Site, id) { Tick = w.Tick }]);
    Check(forge.Craft!.Queue.Count == 0, "traditional smithy rejects Dorulak jobs even after research");

    // Drive the installed release's own single-operator production routine in a test world.
    var step = typeof(ProductionSystem).GetMethod("CraftStep", BindingFlags.NonPublic | BindingFlags.Instance)!;
    // Newer clients added a fast-forward flag. Exercise normal production on both signatures.
    void Work(float dt = 100000f)
    {
        object?[] args = [w, machine, 65f, 1f, dt];
        if (step.GetParameters() is [_, _, _, _, _, { Name: "fast", ParameterType: var type }] && type == typeof(bool))
            args = [.. args, false];
        step.Invoke(production, args);
    }
    var smithId = Spawn(w, "Test Smith");
    var stock = w.Characters.Cold(smithId.Slot)!.Inventory!;
    foreach (var option in bench.Options)
    {
        Queue(option.Key);
        var recipe = machine.Craft.Queue.Single().Recipe;
        Check(recipe.Hours > 0 && recipe.Inputs.Count == 2 && recipe.Inputs.All(i => i.PerItem > 0 && factory.Create(i.Item) != null)
            && machine.Inputs.Select(i => i.Item).SequenceEqual(recipe.Inputs.Select(i => i.Item)),
            recipe.Name + " binds two valid, positive-cost inputs");
        if (option.Kind == CraftKind.Armour)
            Check(recipe.Inputs.Select(i => i.Item).SequenceEqual(new[] { ArmorWorkbench.Frame, ArmorWorkbench.Plating }),
                recipe.Name + " uses powered frames and reinforced plates");
        if (catalog.Module(option.Item) is not null)
            Check(recipe.Hours == 2, recipe.Name + " takes two hours after the processor is available");
        Work();
        Check(machine.Craft.Done.Count == 0 && machine.Craft.Queue.Count == 1, recipe.Name + " cannot be made without materials");
        foreach (var input in machine.Inputs) input.Count = (int)MathF.Ceiling(input.Rate);
        Work();
        var output = machine.Craft.Done.Single();
        Check(machine.Craft.Queue.Count == 0 && machine.Inputs.All(i => i.Count == 0)
            && output.Record == option.Item && output.Quantity == 1 && output.Section == "out"
            && output.Width <= bench.OutputWidth && output.Height <= bench.OutputHeight,
            recipe.Name + " consumes inputs and produces the correct physical item");
        if (option.Kind == CraftKind.Armour) Check(output.UnitWeight == catalog.PieceWeightsKg[option.Item],
            recipe.Name + " has configured weight directly from production");
        if (option.Item == catalog.Modules[0].Record || option.Item == "10-Dorulak.mod")
        {
            output.Section = output.Record == "10-Dorulak.mod" ? output.EquipmentSection : "main";
            stock.Items.Add(output);
        }
        machine.Craft.Done.Clear();
        foreach (var input in machine.Inputs) input.Level = 0;
    }
    var armor = new ArmorSystem(catalog, factory, message => throw new Exception(message));
    armor.Ready(w, false);
    armor.Inputs(w, [new ArmorCommand(smithId, ModuleAction.TestKit, Torso: "10-Dorulak.mod") { Tick = w.Tick }]);
    Check(!armor.Views[smithId].KitGranted && stock.Items.Count == 2, "simulation also rejects a free kit with a registered torso in production");
    armor.Inputs(w, [new ArmorCommand(smithId, ModuleAction.Install, catalog.Modules[0].Record, Torso: "10-Dorulak.mod") { Tick = w.Tick }]);
    Check(armor.Views[smithId].Installed.Length == 1 && !armor.Views[smithId].KitGranted &&
        w.Characters.Cold(smithId.Slot)!.Stats!.Strength == 39, "crafted torso and module grant +19 at 20 Strength without the test kit");

    // Run a complete kit from raw stock. Model manual transfers between the output and the two inputs.
    var stores = new Dictionary<string, int>
    {
        [ArmorWorkbench.Electrical] = 5, [ArmorWorkbench.Alloy] = 3,
        [ArmorWorkbench.ArmorPlate] = 1, [ArmorWorkbench.Steel] = 1
    };
    float batchHours = 0;
    void Batch(string record, int count)
    {
        production.Inputs(w, [new QueueCraft(site.Id, record, count) { Tick = w.Tick }]);
        Check(machine.Craft.Queue.Count == count, "queue accepts a single batch of " + count + " " + db.Find(record)!.Name);
        batchHours += machine.Craft.Queue.Sum(j => j.Recipe.Hours);
        foreach (var input in machine.Inputs)
        {
            int needed = (int)MathF.Ceiling(input.Rate * count);
            if (stores.GetValueOrDefault(input.Item) < needed) throw new Exception("Not enough raw stock for " + record);
            stores[input.Item] -= needed;
            input.Count = needed;
        }
        for (int n = 0; n < count; n++) Work();
        Check(machine.Craft.Queue.Count == 0 && machine.Craft.Done.Count == 1 && machine.Craft.Done.Sum(i => i.Quantity) == count &&
            machine.Craft.Done.All(i => i.Record == record) && machine.Inputs.All(i => i.Count == 0 && i.Level == 0),
            $"batch delivers {count} x {db.Find(record)!.Name} with no leftover input");
        stores[record] = stores.GetValueOrDefault(record) + machine.Craft.Done.Sum(i => i.Quantity);
        machine.Craft.Done.Clear();
    }
    Batch(ArmorWorkbench.Processor, 3);
    foreach (var module in catalog.Modules.Take(3)) Batch(module.Record, 1);
    Check(stores.Values.Sum() == 3 && catalog.Modules.Take(3).All(m => stores[m.Record] == 1) && batchHours == 9,
        "processor-only upgrade branch makes the three existing modules in 9 base hours");

    stores = new Dictionary<string, int>
    {
        [ArmorWorkbench.Electrical] = 9, [ArmorWorkbench.Alloy] = 9, [ArmorWorkbench.Copper] = 9,
        [ArmorWorkbench.Steel] = 18, [ArmorWorkbench.ArmorPlate] = 9
    };
    batchHours = 0;
    Batch(ArmorWorkbench.Processor, 9);
    Batch(ArmorWorkbench.Servo, 9);
    Batch(ArmorWorkbench.Frame, 9);
    Batch(ArmorWorkbench.Plating, 9);
    Check(stores.Values.Sum() == 18 && stores[ArmorWorkbench.Frame] == 9 && stores[ArmorWorkbench.Plating] == 9
        && batchHours == 45, "four stock batches produce nine sets of armor inputs in 45 base hours");
    foreach (string piece in catalog.CraftPieces) Queue(piece);
    foreach (var input in machine.Inputs) input.Count = stores[input.Item];
    foreach (string piece in catalog.CraftPieces)
    {
        Work();
        Check(machine.Craft.Done.Single().Record == piece, "assembled " + piece + " from the same two input stacks");
        machine.Craft.Done.Clear();
    }
    Check(machine.Craft.Queue.Count == 0 && machine.Inputs.All(i => i.Count == 0 && Math.Abs(i.Level - .9f) < .001f),
        "a full Dorulak set consumes 8.1 of each input with fractional material retained");

    // A player can use Repeat Queue instead of clicking nine times for each part.
    Queue(ArmorWorkbench.Processor);
    production.Inputs(w, [new RepeatCrafts(site.Id, true) { Tick = w.Tick }]);
    foreach (var input in machine.Inputs) input.Count = 9;
    for (int n = 0; n < 10; n++) Work();
    Check(machine.Craft.Done.Single().Quantity == 9 && machine.Craft.Queue.Count == 1 &&
        machine.Craft.Queue[0].Progress == 0 && machine.Inputs.All(i => i.Count == 0),
        "repeat queue produces a nine-unit stack and waits when the supplied ingredients run out");
    production.Inputs(w, [new RepeatCrafts(site.Id, false) { Tick = w.Tick },
        new CancelCraft(site.Id, 0) { Tick = w.Tick }]);
    machine.Craft.Done.Clear();
    // Exercise the game's own route selection and transfers without simulating walking time.
    var filters = new Dictionary<string, string[]>
    {
        [ArmorWorkbench.ProcessorBin] = [ArmorWorkbench.Processor],
        [ArmorWorkbench.ServoBin] = [ArmorWorkbench.Servo],
        [ArmorWorkbench.FrameBin] = [ArmorWorkbench.Frame],
        [ArmorWorkbench.PlateBin] = [ArmorWorkbench.Plating],
        [ArmorWorkbench.ModuleChest] = catalog.Modules.Select(m => m.Record).ToArray()
    };
    object? Haul(string method, params object?[] args)
    {
        var routine = typeof(ProductionSystem).GetMethod(method,
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!;
        var parameters = routine.GetParameters();
        // A null reach override keeps the normal search radius on clients with HaulReach.
        if (parameters.Length == args.Length + 1 && parameters[^1].Name is "reach" or "overrideReach"
            && Nullable.GetUnderlyingType(parameters[^1].ParameterType)?.Name == "HaulReach")
            args = [.. args, null];
        return routine.Invoke(production, args);
    }
    var courier = w.Characters.Cold(Spawn(w, "Hauler").Slot)!;
    var bag = courier.Inventory!;
    var bins = new Dictionary<string, Machine>();
    var storageMenu = menu.Groups("STORAGE", w.Research.Unlocked);
    var storageTexture = db.Find(ArmorWorkbench.StorageMaterial)!.Filenames["texture map"];
    Check(Meitou.Data.Textures.DdsReader.ReadFile(storageTexture) is { Width: 1024, Height: 1024, MipCount: 11 },
        "storage enamel and labels share a complete mip chain");
    var variants = new HashSet<string>();
    foreach (var (id, allowed) in filters)
    {
        var plan = storageMenu.Single(g => g.Default.Id == id).Default;
        Check(plan.IsInteriorFurniture && plan.Materials.SequenceEqual(new[] { new MaterialCost(ArmorWorkbench.Iron, 1) }),
            plan.Name + " unlocks under STORAGE with the bench and costs one Iron Plate");
        var location = pos + new Vector3(3 + bins.Count, 0, 2);
        var box = new BuildSite { Id = w.Buildings.NewId(Meitou.Data.World.WorldLayout.ZoneOf(location.X, location.Z)),
            Record = id, Owner = site.Owner, Position = location, Town = site.Town, Materials = [], Complete = true };
        w.Buildings.Add(box);
        var model = Meitou.Data.World.WorldObjectLayout.Building(db, db.Find(id)!, box.Id, location, Quaternion.Identity);
        var mesh = model.Single().MeshPath;
        var crate = db.Find(db.Find(id)!.GetReferences("parts").Single().TargetStringId)!;
        var collision = Meitou.Data.Physics.CollisionFile.ReadFile(crate.Filenames["xml collision"]).Shapes.Single();
        var geometry = Meitou.Data.Ogre.OgreMeshReader.ReadFile(mesh);
        Check(variants.Add(mesh) && mesh == crate.Filenames["phs or mesh"] && Exists(mesh)
            && geometry.SubMeshes.Single().Indices.Indices.Length is > 3000 and < 10500
            && resolver.Candidates(mesh, geometry.SubMeshes.Single()).Any(m => m.Diffuse == storageTexture)
            && collision.Pose.Translation.Y > collision.HalfExtents.Y && plan.IsExteriorFurniture == (id != ArmorWorkbench.ModuleChest),
            plan.Name + " uses its labelled mesh, shared atlas and accessible collision shape");
        var bin = production.Ensure(w, box)!;
        bins.Add(id, bin);
        var inventory = bin.Storage!;
        int size = id == ArmorWorkbench.ModuleChest ? 9 : 2;
        Check(bin.Data.IsStorage && Haul("CanHaulTo", bin) is true && bin.Data.StorageLimit.ToHashSet().SetEquals(allowed)
            && inventory.Width == size && inventory.Height == size && inventory.LimitOf(factory.Create(allowed[0])!) == (size == 9 ? 1 : 100),
            plan.Name + " has the intended capacity and accepts a hauling job");
        Check(filters.Values.SelectMany(a => a).Append(ArmorWorkbench.Steel).All(item =>
            bin.Data.Accepts(item, FcsRecordType.Item) == allowed.Contains(item)
            && bin.Data.TakesByHand(item, FcsRecordType.Item) == allowed.Contains(item)),
            plan.Name + " rejects unrelated items on manual and automatic delivery");
        foreach (string item in allowed)
        {
            Queue(item);
            foreach (var input in machine.Inputs) input.Count = (int)MathF.Ceiling(input.Rate);
            Work();
            var made = machine.Craft.Done.Single();
            // A single chest need not hold every registered module at the same time.
            if (id == ArmorWorkbench.ModuleChest && !inventory.Copy().Add(made.Copy()))
            {
                Check(Haul("StorageFor", w, site, made, courier, pos) is null, "full chest rejects dispatch");
                inventory.Items.Clear();
            }
            Check((string?)Haul("StorageFor", w, site, made, courier, pos) == box.Id &&
                (string?)Haul("HaulSource", w, courier, box, bin, bag) == site.Id, plan.Name + " routes " + item + " from the bench");
            Haul("TakeForHaul", w, bag, machine, bin);
            Haul("Deposit", w, courier, bag, bin);
            Check(machine.Craft.Done.Count == 0 && bag.Items.Count == 0 && inventory.Items.Single(i => i.Record == item).Quantity == 1,
                plan.Name + " receives exactly one " + item);
        }
    }
    var processors = bins[ArmorWorkbench.ProcessorBin].Storage!.Items.Single();
    processors.Quantity = 100;
    Check(Haul("StorageFor", w, site, factory.Create(ArmorWorkbench.Processor), courier, pos) is null,
        "a full processor bin stops dispatch without rerouting processors to another container");
    processors.Quantity = 1;
    foreach (string job in new[] { ArmorWorkbench.Frame, "10-Dorulak.mod" })
    {
        Queue(job);
        foreach (var input in machine.Inputs)
        {
            var bin = bins[filters.Single(p => p.Value.Contains(input.Item)).Key];
            Check((string?)Haul("NearestSource", w, site, input.Item, courier) == bin.Site, job + " finds stored " + input.Item);
            Haul("FetchAt", w, machine, bin, input.Item, bag);
            Check(bin.Storage!.Items.Count == 0 && bag.Items.Single().Record == input.Item, job + " retrieves " + input.Item);
            // Return the part so every storage type is populated for the save test.
            Haul("Deposit", w, courier, bag, bin);
        }
        production.Inputs(w, [new CancelCraft(site.Id, 0) { Tick = w.Tick }]);
    }
    Queue(ArmorWorkbench.Servo);
    Queue(catalog.Modules[1].Record);
    foreach (var input in machine.Inputs) input.Count = 3;
    Work(1f);
    float progress = machine.Craft.Queue.First().Progress;
    Check(progress is > 0 and < 1, "component job is in progress before saving");
    var folder = Path.Combine(Path.GetTempPath(), "paf-workbench-" + Guid.NewGuid().ToString("N"));
    try
    {
        SaveCapture.Capture(w, data, new SaveClock(2, 10, 0)).Write(folder);
        using var restored = new World(new WorldSettings { Seed = 456, PublishSnapshots = false },
            new OpenGroundWalkability((_, _) => 0), [new ProductionSystem(data)]);
        SaveLoader.Load(restored, SaveGame.Load(folder), data);
        var saved = restored.Machines.Find(site.Id);
        Check(saved?.Craft is { } jobs && jobs.Queue.Count == 2 && jobs.Queue[0].Progress == progress
            && jobs.Queue[0].Option.Item == ArmorWorkbench.Servo && jobs.Queue[1].Option.Item == catalog.Modules[1].Record
            && saved.Inputs.Select(i => (i.Item, i.Count, i.Level)).SequenceEqual(machine.Inputs.Select(i => (i.Item, i.Count, i.Level))),
            "native save and reload preserve the station, two jobs, progress and remaining materials");
        foreach (var (id, bin) in bins)
        {
            var loaded = restored.Machines.Find(bin.Site);
            Check(loaded?.Storage is { } contents && loaded.Data.StorageLimit.ToHashSet().SetEquals(filters[id])
                && contents.Items.Count == bin.Storage!.Items.Count && contents.Items.Count > 0 && contents.Items.All(i => i.Quantity == 1)
                && contents.Items.Select(i => i.Record).ToHashSet().SetEquals(bin.Storage.Items.Select(i => i.Record)), id + " retains filters and stock after reload");
        }
        Check(restored.Research.IsUnlocked(ArmorWorkbench.Building), "bench unlock survives native save and load");
    }
    finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
}

void Check(bool value, string message)
{
    if (!value) throw new Exception("FAIL: " + message);
    assertions++; Console.WriteLine("OK " + message);
}

sealed class AcidLake : IWeatherSource
{
    public WeatherHere? At(float x, float z) => default(WeatherHere) with { AcidicWater = 4f };
    public IReadOnlyList<Meitou.Data.World.WeatherAffectZone> Zones => [];
    public IReadOnlyList<Meitou.Data.World.WeatherRegionSnapshot> Regions => [];
}
