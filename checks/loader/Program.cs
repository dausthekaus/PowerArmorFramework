using System.Text.Json;
using Meitou.Content;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.Ogre;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Saving;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;

// A separate executable deliberately has no compile-time reference to the mod assembly:
// otherwise .NET's trusted-platform assembly list makes the loader treat it as a host assembly.
string package = Path.GetFullPath(args[0]);
var order = LoadOrder.BaseGame(GameInstall.Open(args[1]));
var info = ModList.Discover(GameInstall.Open(args[1])).Single(m => m.Name == "PowerArmorFramework");
if (!info.HasCode || info.Path != Path.Combine(package, "PowerArmorFramework.mod"))
    throw new Exception($"Unexpected PAF discovery: {info.Path}");
Console.WriteLine($"OK {info.Source} discovery: {info.Path}");
bool armorFirst = args.Length == 3 && Environment.GetEnvironmentVariable("PAF_ARMOR_FIRST") == "1";
if (args.Length == 3)
{
    var armor = ModList.Discover(GameInstall.Open(args[1])).Single(m => m.Name == "Dorulak");
    if (armor.Path != Path.GetFullPath(args[2])) throw new Exception($"Unexpected armor path {armor.Path}");
    Console.WriteLine($"OK {armor.Source} discovery: {armor.Path}, armor first = {armorFirst}");
    if (armorFirst) order.Entries.Add(new LoadOrderEntry("Dorulak.mod", armor.Path));
}
order.Entries.Add(new LoadOrderEntry(info.Name + ".mod", info.Path));
using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(package, "powerarmor.json")));
if (json.RootElement.GetProperty("armours").GetArrayLength() != 0)
    throw new Exception("PAF must not register armor packs");
int baseRecipes = 4 + json.RootElement.GetProperty("modules").GetArrayLength();
if (args.Length == 4)
{
    var enabled = new List<ModInfo> { info };
    foreach (var name in args.Skip(2))
    {
        string file = Path.Combine(args[1], "mods", name, name + ".mod");
        enabled.Add(new ModInfo(name, file, ModSource.Local));
        order.Entries.Add(new LoadOrderEntry(name + ".mod", file));
    }
    var testHost = ModHost.Prepare(enabled);
    var merged = GameDatabase.Load(order, d => testHost.EditData(d, enabled.Select(i => i.Name).ToHashSet()));
    var recipes = MachineData.From(merged, merged.Find("200-PowerArmorFramework.mod")!)!.Craft!.Options;
    if (recipes.Count != baseRecipes + 3 || recipes.Select(o => o.Item).Distinct().Count() != baseRecipes + 3
        || !new[] { "1-Suit.mod", "1-Booster.mod", "2-Booster.mod" }.All(id => recipes.Any(o => o.Item == id)))
        throw new Exception("Expected one recipe each for the API suit, API module and JSON module.");
    var population = PopulationData.Create(merged, []);
    testHost.Start(new ModHostOptions(enabled, merged, population, () => null));
    if (testHost.Mods.Count != 3 || testHost.Notices.Count != 0) throw new Exception("Addon startup failed");
    var sim = testHost.Simulation!.Systems.Single().Create(new SystemBuildContext(population, []))!;
    using var world = new World(new WorldSettings { Seed = 123, PublishSnapshots = false }, new OpenGroundWalkability((_, _) => 0), [sim]);
    var inv = new Inventory();
    var suit = population.Items.Create("1-Suit.mod")!;
    suit.Section = suit.EquipmentSection;
    inv.Items.Add(suit);
    var stats = new CharacterStats();
    stats[Meitou.Data.Gameplay.Bodies.StatsEnumerated.Strength] = 20;
    var hero = world.Characters.Spawn(new CharacterHot { Health = 100 },
        new CharacterCold { IsPlayer = true, Inventory = inv, Stats = stats }, 0);
    // Version 1 layout with an original Strength module plus an independent provider's module.
    const string saved = """{"FormatVersion":1,"Modules":[{"Item":{"BaseId":"100-PowerArmorFramework.mod","Section":"main","Quantity":1},"Width":2,"Height":2},{"Item":{"BaseId":"1-Booster.mod","X":2,"Section":"main","Quantity":1},"Width":2,"Height":2}]}""";
    world.SaveFields.SetString(hero, CharacterSaveRecord.Stats, "power-armor-framework.grid.v1", saved);
    ((IWorldReady)sim).Ready(world, true);
    if (stats.Strength != 38 || world.SaveFields.String(hero, CharacterSaveRecord.Stats, "power-armor-framework.grid.v1") != saved)
        throw new Exception($"Expected both restored bonuses (+11 and +7), got {stats.Strength}");
    Console.WriteLine($"PASS {args[2]} then {args[3]}: unique recipes, cross-pack bonuses and unchanged v1 save");
    return;
}
if (args.Length > 2 && !armorFirst) order.Entries.Add(new LoadOrderEntry("Dorulak.mod", Path.GetFullPath(args[2])));

string[] pieces = ["10-Dorulak.mod", "16-Dorulak.mod", "19-Dorulak.mod", "21-Dorulak.mod"];
void CheckBase(GameDatabase db, string mode)
{
    if (args.Length == 2) return;
    if (pieces.Sum(id => db.Find(id)!.GetInt("combat def bonus")) != 12
        || db.Find(pieces[0])!.GetFloat("fist injury mult") != .15f
        || pieces.Any(id => new[] { "combat attk bonus", "unarmed bonus", "perception bonus" }
            .Any(key => db.Find(id)!.GetInt(key) != 0)
            || new[] { "dexterity mult", "athletics mult", "combat speed mult" }
                .Any(key => db.Find(id)!.GetFloat(key, 1) != 1)))
        throw new Exception($"Unexpected Dorulak base attributes ({mode}).");
    Console.WriteLine($"OK Dorulak {mode} has +12 defense and fist protection without passive boosts");
}
var host = ModHost.Prepare([info]);
var scan = typeof(IMod).Assembly.GetType("Meitou.Modding.ModDataScan", true)!
    .GetMethod("HasDataPhase", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
if (scan.Invoke(null, [info]) is not true) throw new Exception("Engine metadata scan did not detect the packaged data phase.");
var db = GameDatabase.Load(order, merged =>
{
    CheckBase(merged, "standalone");
    host.EditData(merged, new HashSet<string> { info.Name });
});
CheckBase(db, "with framework");
var assets = new AssetLocator(GameInstall.Open(args[1]));
var icons = new ItemIcons(db, path => assets.FindInGroup(path, "Icons"), new ItemIconCache([]));
foreach (var (number, asset) in new[] { (206, "Microprocessor"), (202, "Servomotor"), (207, "PoweredFrame"), (203, "ReinforcedPlates") })
{
    var choice = icons.Choose($"{number}-PowerArmorFramework.mod", "", "");
    if (choice.Source != ItemIconSource.File || choice.File != Path.Combine(package, "icons", $"PAF_{asset}.png"))
        throw new Exception($"Missing component icon for {asset}: {choice}");
}
Console.WriteLine("OK all four components resolve their own PNGs in the installed Icons group");
foreach (var module in json.RootElement.GetProperty("modules").EnumerateArray())
{
    string id = module.GetProperty("record").GetString()!;
    if (db.Find(id) is not { Type: FcsRecordType.Item } record || !File.Exists(record.Filenames["mesh"]))
        throw new Exception("Packaged module data phase did not create the expected item and model.");
    var choice = icons.Choose(id, "", "");
    if (choice.Source != ItemIconSource.File || choice.File != Path.Combine(package, "icons", module.GetProperty("icon").GetString()!))
        throw new Exception($"Wrong installed inventory icon for {id}: {choice}");
}
Console.WriteLine("OK packaged DLL loads in the engine's isolated context and resolves the shared model and module icons");
if (ResearchGate.Unlocked(db, ["2297-gamedata.base"]).Contains("200-PowerArmorFramework.mod")
    || !ResearchData.From(db.Find("221-PowerArmorFramework.mod")!).Cost.SequenceEqual([("43392-changes_otto.mod", 1)]))
    throw new Exception("Separate workbench research must require one AI Core");
var unlocked = ResearchGate.Unlocked(db, ["2297-gamedata.base", "221-PowerArmorFramework.mod"]);
var bench = MachineData.From(db, db.Find("200-PowerArmorFramework.mod")!);
if (args.Length == 2)
{
    if (bench?.Craft?.Options.Count != baseRecipes || bench.Craft.Options.Any(o => o.Kind == CraftKind.Armour)
        || !bench.Craft.Options.Any(o => o.Item == "32-Dorulak.mod"))
        throw new Exception("Expected all configured modules and four components without armor mods.");
    var standalone = PopulationData.Create(db, []);
    host.Start(new ModHostOptions([info], db, standalone, () => null));
    if (host.Mods.Count != 1 || host.Notices.Count != 0 || host.UiExtensions.Count != 1)
        throw new Exception("Failed framework-only startup");
    Console.WriteLine("PASS framework without any armor mods");
    return;
}
using var armorJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[2])!, "powerarmor.json")));
if (armorJson.RootElement.GetProperty("modules").GetArrayLength() != 0)
    throw new Exception("Dorulak must not register PAF modules");
int expected = baseRecipes + armorJson.RootElement.GetProperty("armours").EnumerateArray()
    .Where(a => db.Find(a.GetProperty("torso").GetString()!) != null)
    .SelectMany(a => a.GetProperty("craftPieces").EnumerateArray()).Select(p => p.GetString()).Distinct().Count();
expected += armorJson.RootElement.GetProperty("armours").EnumerateArray()
    .Where(a => db.Find(a.GetProperty("torso").GetString()!) != null && a.TryGetProperty("backpackCrafts", out _))
    .SelectMany(a => a.GetProperty("backpackCrafts").EnumerateArray()).Select(p => p.GetString()!)
    .Distinct().Count(id => db.Find(id)?.Type == FcsRecordType.Container);
if (bench?.Craft?.Options.Count != expected || !unlocked.Contains("200-PowerArmorFramework.mod"))
    throw new Exception("Missing workbench recipes or research unlock in packaged DLL.");
Console.WriteLine($"OK packaged workbench unlock and {expected} crafting recipes");
string[][] filters = [
    ["206-PowerArmorFramework.mod"], ["202-PowerArmorFramework.mod"],
    ["207-PowerArmorFramework.mod"], ["203-PowerArmorFramework.mod"],
    json.RootElement.GetProperty("modules").EnumerateArray().Select(m => m.GetProperty("record").GetString()!).ToArray()
];
for (int i = 0; i < filters.Length; i++)
{
    string id = $"{210 + i}-PowerArmorFramework.mod";
    if (!unlocked.Contains(id) || MachineData.From(db, db.Find(id)!) is not { IsStorage: true } bin
        || !bin.StorageLimit.ToHashSet().SetEquals(filters[i]))
        throw new Exception($"Packaged storage {id} failed research or inventory filter checks.");
}
Console.WriteLine("OK packaged storage unlocks and filters for components and modules");
var data = PopulationData.Create(db, []);
host.Start(new ModHostOptions([info], db, data, () => null));
if (host.Mods.Count != 1 || host.Notices.Count != 0 || host.Simulation?.Systems.Count != 1 || host.UiExtensions.Count != 1)
    throw new Exception("Packaged initialization failed: " + string.Join("; ", host.Notices));
var smith = MachineData.From(db, db.Find("2257-gamedata.base")!)!;
if (smith.Craft!.Options.Any(o => pieces.Contains(o.Item)) || !pieces.All(id => bench.Craft.Options.Any(o => o.Item == id))
    || pieces.Sum(id => data.Items.Create(id, 1, 65)!.UnitWeight) != 72)
    throw new Exception("Installed Dorulak crafting exclusivity or graded weight failed.");
Console.WriteLine("OK packaged framework registers simulation, UI, exclusive crafting and 72 kg of graded armor");
var system = host.Simulation.Systems.Single().Create(new SystemBuildContext(data, []));
if (system is not IWorldReady || system is not IPausedCommandHandler)
    throw new Exception("Packaged system does not support reloads and paused interaction.");
Console.WriteLine("OK packaged system supports world reloads and paused interaction");
Console.WriteLine("PASS 8 isolated loader checks");
