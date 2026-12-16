using Meitou.Data;
using Meitou.Data.Fcs;

namespace PowerArmorFramework;

/// <summary>All work uses Meitou's construction, research and crafting systems.</summary>
internal static class ArmorWorkbench
{
    internal const string Building = "200-PowerArmorFramework.mod", Function = "201-PowerArmorFramework.mod",
        Servo = "202-PowerArmorFramework.mod", Plating = "203-PowerArmorFramework.mod",
        Processor = "206-PowerArmorFramework.mod", Frame = "207-PowerArmorFramework.mod";
    internal const string PlateTech = "2297-gamedata.base", Iron = "42159-gamedata.base",
        Electrical = "42164-gamedata.base", ArmorPlate = "2288-gamedata.base", Steel = "579-gamedata.base",
        Alloy = "42160-gamedata.base", Copper = "42158-gamedata.base";
    internal const string RoboticsBench = "43881-Newwworld.mod", Part = "204-PowerArmorFramework.mod",
        Material = "205-PowerArmorFramework.mod",
        Animation = "43871-rebirth.mod";

    // Assemble and validate the whole batch before queuing any records in the data phase.
    internal static IReadOnlyList<FcsRecord> Records(GameDatabase db, ArmorCatalog catalog, string folder)
    {
        var text = catalog.Text;
        GameRecord Require(string id, FcsRecordType type) => db.Find(id) is { } r && r.Type == type
            ? r : throw new InvalidDataException($"Missing {type} record {id} for the Power Armor Workbench.");
        foreach (string id in new[] { Iron, Electrical, ArmorPlate, Steel, Alloy, Copper }) Require(id, FcsRecordType.Item);
        var template = Require(RoboticsBench, FcsRecordType.Building);
        string Asset(string filename, string directory = "workbench")
        {
            var path = Path.GetFullPath(Path.Combine(folder, directory, "PAF_" + filename));
            return File.Exists(path) ? path : throw new InvalidDataException($"Missing workbench asset {path}");
        }
        var material = new FcsRecord
        {
            StringId = Material, RecordType = FcsRecordType.MaterialSpec, Name = "PAF Station • Steel",
            Ints = { ["material type"] = 0 },
            Floats = { ["tile X"] = 1, ["tile Y"] = 1, ["specular mult"] = .45f },
            Filenames = { ["texture map"] = Asset("Station.dds") }
        };
        var part = new FcsRecord
        {
            StringId = Part, RecordType = FcsRecordType.BuildingPart, Name = text["bench"],
            Ints = { ["material match chance"] = 100 }, Bools = { ["affects footprint"] = true },
            Floats = { ["density"] = 1 },
            Filenames = { ["phs or mesh"] = Asset("Station.mesh"), ["xml collision"] = Asset("Station_COL.xml") }
        };
        part.References["material"] = [Link(Material)];
        var tech = Require(PlateTech, FcsRecordType.Research);
        var building = new FcsRecord { StringId = Building, RecordType = FcsRecordType.Building, Name = text["bench"] };
        // Keep the indoor placement rules, worker animation and stable building ID for existing saves.
        foreach (var pair in template.Ints) building.Ints[pair.Key] = pair.Value;
        foreach (var pair in template.Floats) building.Floats[pair.Key] = pair.Value;
        foreach (var pair in template.Bools) building.Bools[pair.Key] = pair.Value;
        building.Floats["building height"] = 27;
        building.Ints["build materials"] = 8;
        building.Ints["power output"] = -10;
        building.Strings["building category"] = "CRAFTING";
        building.Strings["building group"] = "";
        building.Strings["Description"] = text["benchDescription"];
        building.References["parts"] = [new(Part, 0, 100, 0)];
        building.References["construction"] = [Link(Iron, 6), Link(Electrical, 2)];
        building.References["functionality"] = [Link(Function)];
        var function = new FcsRecord
        {
            StringId = Function, RecordType = FcsRecordType.BuildingFunctionality, Name = "PAF - assembly",
            Ints = { ["function"] = 10, ["max operators"] = 1, ["stat used"] = 8, ["tech level"] = 100 },
            Bools = { ["is production building"] = true, ["overrides ingredients"] = false },
            Floats = { ["use range"] = 20, ["production mult"] = 1, ["hunger rate"] = 1 }
        };
        if (db.Find(Animation) is not null) function.References["animation"] = [Link(Animation)];
        // Native armor recipes scale both inputs with coverage. Ten units fit a full Dorulak run.
        function.References["consumes"] = [new(Frame, 10, 100, 0), new(Plating, 10, 100, 0)];
        function.References["armour crafts"] = catalog.CraftPieces.Select(id => Link(id)).ToList();
        var unlock = new FcsRecord { StringId = PlateTech, RecordType = tech.Type, Name = tech.Name, Flags = 1 };
        unlock.References["enable buildings"] = [Link(Building)];

        FcsRecord Component(string id, string key, string asset, int hours, float weight, string first, string second)
        {
            var item = new FcsRecord
            {
                StringId = id, RecordType = FcsRecordType.Item, Name = text[key],
                Ints = { ["inventory footprint width"] = 2, ["inventory footprint height"] = 2,
                    ["item function"] = 0, ["slot"] = 7, ["stackable"] = 10, ["production time"] = hours },
                Floats = { ["weight kg"] = weight, ["profitability"] = .1f, ["quality"] = 1, ["charges"] = 1 },
                Strings = { ["description"] = text[key + "Description"] },
                Bools = { ["auto icon image"] = false },
                Filenames = { ["icon"] = Asset(asset + ".png", "icons"), ["mesh"] = Asset(asset + ".mesh"),
                    ["physics file"] = Require(ArmorPlate, FcsRecordType.Item).Filenames["physics file"] }
            };
            item.References["material"] = [Link(Material)];
            item.References["ingredients"] = [Link(first, 100), Link(second, 100)];
            return item;
        }

        var records = new List<FcsRecord>
        {
            Component(Processor, "processor", "Microprocessor", 1, .5f, Electrical, Alloy),
            Component(Servo, "servo", "Servomotor", 1, 1.5f, Steel, Copper),
            Component(Frame, "frame", "PoweredFrame", 2, 2, Processor, Servo),
            Component(Plating, "plating", "ReinforcedPlates", 1, 4, ArmorPlate, Steel)
        };
        function.References["item crafts"] = records.Select(r => Link(r.StringId, 10)).ToList();
        foreach (var module in catalog.Modules)
        {
            var item = catalog.ItemRecord(module, Require(Electrical, FcsRecordType.Item));
            item.Filenames["mesh"] = Asset("Module.mesh");
            item.Filenames["ground mesh"] = item.Filenames["mesh"];
            item.References["material"] = [Link(Material)];
            // Upgrades branch off at the processor and need no finished armor parts.
            var (extra, quantity) = module.Attribute switch
            {
                "Visor" => (Electrical, 4),
                "ImprovedServos" => (Servo, 3),
                "WeightReduction" => (Plating, 2),
                "Perception" => (Electrical, 3),
                "MeleeAttack" => (Steel, 2),
                "MartialArts" => (ArmorPlate, 2),
                "Generator" => (Alloy, 2),
                "Athletics" => (Copper, 2),
                "Strength" => (Steel, 1),
                "Dexterity" => (Electrical, 2),
                "Toughness" => (ArmorPlate, 1),
                _ => throw new InvalidDataException($"Unknown module attribute {module.Attribute}")
            };
            item.Ints["production time"] = 2;
            item.References["ingredients"] = [Link(Processor, 100), Link(extra, quantity * 100)];
            function.References["item crafts"].Add(Link(module.Record, 1));
            records.Add(item);
        }
        unlock.References["enable item"] = records.Select(item => Link(item.StringId)).ToList();
        records.AddRange([material, part, function, building, unlock]);
        // Remove only opted-in links. Other recipes, unlocks and source mods remain intact.
        if (catalog.ExclusivePieces.Count != 0)
            foreach (var station in db.OfType(FcsRecordType.BuildingFunctionality))
            {
                var removed = station.GetReferences("armour crafts")
                    .Where(r => catalog.ExclusivePieces.Contains(r.TargetStringId))
                    .Select(r => FcsReference.Removed(r.TargetStringId)).ToList();
                if (removed.Count == 0) continue;
                var edit = new FcsRecord { StringId = station.StringId, Name = station.BaseName, RecordType = station.Type, Flags = 1 };
                edit.References["armour crafts"] = removed;
                records.Add(edit);
            }
        foreach (var (piece, kg) in catalog.PieceWeightsKg)
        {
            var armor = Require(piece, FcsRecordType.Armour);
            records.Add(new FcsRecord { StringId = piece, Name = armor.BaseName, RecordType = armor.Type, Flags = 1,
                Floats = { ["weight kg"] = kg } });
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in records)
            if (!ids.Add(record.StringId) || (!record.IsModified && db.Find(record.StringId) is not null))
                throw new InvalidDataException($"Duplicate Power Armor Framework record: {record.StringId}");
        return records;
    }

    private static FcsReference Link(string id, int count = 0) => new(id, count, 0, 0);
}
