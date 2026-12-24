# Power Armor Framework 0.21.0

A power armor upgrade system for **Meitou 0.31.1 or later**. The manifest sets a minimum version only. Future client updates may still require compatibility fixes. Each character has one persistent module grid. The equipped power armor torso sets the grid size and base power. The separate Dorulak download includes the original heavy suit, C1, Series T Infantry and DHN-Y Recon. All four suits also work without the framework.

**Making an armor mod?** Follow the [one-page setup guide](docs/Adding-Power-Armor.md) or download the [example powerarmor.json](docs/examples/powerarmor.json).

## Install the public beta

Download the ZIP files from [GitHub Releases](https://github.com/dausthekaus/PowerArmorFramework/releases). The automatic source archives are for developers.

- **PowerArmorFramework** includes the compiled mod, workbench, five standard storage containers and an optional pack crate, components and sixteen modules including Silent Servos, Stealth Girl and Lazarus. A compatible torso is required to activate the grid.
- **Dorulak-C1** includes all four standalone suits. PAF detects their torso records automatically. Silent Servos retains its original item ID for existing saves.

Close Meitou and back up existing saves and customized mod folders. Extract each ZIP into the Kenshi `mods` directory. Check that the files are at `mods/PowerArmorFramework/PowerArmorFramework.mod` and `mods/Dorulak/Dorulak.mod`, with a separate `powerarmor.json` beside each .mod file. Update both folders together when migrating from the combined registry. Keep custom entries backed up and merge each only once. Enable the mods you want in the launcher. For a first test with both, follow the steps below.

![Power Armor Workbench](art/Station.png)

## Try it in game

1. Enable `Dorulak.mod` and `PowerArmorFramework.mod` in the launcher. Restart Meitou.
2. Open your character's main inventory. Click **MODULES** under **LIMBS**, even without armor. Equip a registered cuirass to activate the grid. The button works even if LIMBS is disabled.
3. Collect the modules you crafted at the **Power Armor Workbench**. Standard modules use 2×2 cells. The visor uses 2×1, and the improved servos and lightweight plates each use 3×3.
4. Drag a single module from the character's inventory, backpack or **AVAILABLE MODULES** to the grid. A green preview marks a valid drop. Red means the module cannot be installed there. You can also select a module in the list and click a free cell.
5. **Left-click** an installed module to switch it off or back on. **Drag** it to move it. Both actions keep its installation priority.
6. **Right-click** an installed module or drag it back to the inventory or available list to remove it. Dropping elsewhere cancels the move. If your inventory is full, the module stays installed.

The workbench lists the effect, power and grid size in the recipe and queue details. Hover over a module stat for its description. The inventory item also shows the description. Percentage bonuses use the trained attribute.

The original Dorulak Cuirass opens a 6×6 grid. C1 opens a 6×5 grid while Infantry opens a 5×5 grid and DHN-Y opens a 5×4 grid. Helmets, boots, pants and items in a bag never unlock it. **MODULES** belongs to the character. Losing or removing the powered torso returns installed modules to that character's inventory or backpack. If they do not fit, they stay inactive in **MODULE RECOVERY**. Free up space and click **Recover** for each copy. Equipping a new torso does not reactivate pending returns. A direct swap between supported torsos without an unequipped step preserves positions. A power shortage alone never ejects a module. The grid closes with the inventory or when the inventory owner changes.

### Dorulak suits

Choose **Dorulak Field Test** for one C1 leader and three Infantry soldiers. With the updated Dorulak pack, **Wanderer Dorulak C1** starts with the DHN-Y and a DHK-1 katana. For an existing character, research **Dorulak Power Armour** and craft the C1 pieces. The C1 mantle is a separate belt. Choose **Wanderer Dorulak Infantry** to try Series T. Its torso supplies 3 power and each matching piece supplies 1. Choose **Wanderer DHN-Y** for the lighter scout suit. Its cuirass supplies 2 power and the three matching pieces add 1 each. The open respirator uses the head slot. The footwear adapts to the character model.

| Full set with the framework | Original | C1 | Infantry | DHN-Y |
| --- | --- | --- | --- | --- |
| Module grid | 6×6 | 6×5 | 5×5 | 5×4 |
| Weight | 72 kg | 36 kg | 48 kg | 20 kg |
| Melee defense | +12 | +6 | +8 | +2 |
| Cuirass Strength assist | +40% | +20% | +30% | +10% |
| Power with matching pieces | 8 | 8 | 6 | 5 |

C1 trades protection for mobility and quieter movement. The torso and legs are medium armor, while the helmet and footwear are light. The new flexible lining covers the neck, waist, arms, hips and knees during movement. Unusual body proportions may still clip.

If a module reaches into row six when you switch to C1, it stays saved but inactive. Click **Recover** to move it back to inventory, or switch to the original cuirass to use the full grid again.

### Original Dorulak

The cuirass and greaves each grant +6 melee defense, for **+12 defense** in total. The base set keeps dodge modifiers, fist protection, coverage, physical resistances, weather protection and stealth penalties. It grants no passive bonuses to attack, martial arts, perception, dexterity, athletics or combat speed. These base attributes are identical with or without the framework.

Standalone Dorulak uses the Heavy Armour Smithy. The framework adds module slots and power, applies the configured weights and moves production to the Power Armor Workbench. Each armor add-on defines its own base stats in its armor records. The Dorulak integration adds a temporary **+40% of trained Strength** while the cuirass is equipped. It works with an empty grid, uses no power and requires no other pieces. Removing the cuirass clears its effect. The standalone armor file is unchanged.

With the framework active, the full Dorulak set weighs **72 kg** at all quality levels. The Cuirass weighs 34 kg, Greaves 20 kg, Boots 8 kg and Helmet 10 kg. This test configuration leaves body coverage, protection, inventory footprints and character bag capacity unchanged.

A smaller torso activates only modules that fit entirely within its grid. Click **Recover** to move an out-of-bounds module back into your inventory or equip a larger torso to use it again. A full inventory leaves the stored module intact. Recover a partly overlapping module before reusing its cells.

## Suit power

Player characters gain 20% stagger resistance from a registered cuirass, plus 20 percentage points for matching greaves and 10 each for matching boots and helmet. All four pieces grant 60% and prevent swimming damage in acidic water. These passive effects require no module power. Hits still deal damage. Acid rain and acidic ground keep their normal rules.

Each original or C1 cuirass supplies **4 power**. Matching Greaves add **2**, Boots add **1** and the Helmet adds **1** for **8 power** with all four pieces equipped. Carried spares supply no power. Each generator adds **6** while its entire footprint fits. The meter shows power used and the current limit. All sixteen modules share a physical case. Letters, symbols and color bands distinguish the inventory icons.

| Mark | Module | Effect | Power | Size |
| --- | --- | --- | --- | --- |
| S | Strength | +8 and 15% of trained Strength | Uses 2 | 2×2 |
| D | Dexterity | +6 and 15% of trained Dexterity | Uses 1 | 2×2 |
| T | Toughness | +6 and 15% of trained Toughness | Uses 2 | 2×2 |
| A | Athletics | +6 and 20% of trained Athletics | Uses 4 | 2×2 |
| P | Perception | +6 and 20% of trained Perception | Uses 2 | 2×2 |
| ATK | Melee Attack | +6 and 20% of trained Melee Attack | Uses 4 | 2×2 |
| MA | Martial Arts | +6 and 20% of trained Martial Arts | Uses 3 | 2×2 |
| + | Generator | +6 capacity | Supplies 6 | 2×2 |
| Reticle | Computerized Visor | +20 Perception and +20 Crossbows | Uses 4 | 2×1 |
| Piston | Improved Servos | +30 Strength | Uses 4 | 3×3 |
| STL | Silent Servos | +8 and 20% of trained Stealth | Uses 2 | 2×2 |
| Fox mask | Stealth Girl | +30 and 10% of trained Stealth | Uses 4 | 3×2 |
| Open lock | Precision Lockpicks | +10 Lockpicking and +20% picking speed | Uses 2 | 2×2 |
| Crescent moon | Sedative | +15 Assassination | Uses 2 | 2×2 |
| Winged cross | Lazarus | Automatically bandages organic wounds at 0.25 points per simulation second | Uses 3 | 3×2 |
| Plates | Lightweight Plates | −25% equipped suit weight | Passive, 0 | 3×3 |

The visor, improved servos and lightweight plates fit together on the original and C1 suits at **8 / 8**. Place both 3×3 modules side by side and the visor below them. Lightweight Plates reduce the original set from 72 to 54 kg and C1 from 36 to 27 kg. A second copy brings those weights to 40.5 kg and 20.25 kg respectively. The plates keep working during a power shortage. Unequipped items and unrelated gear keep their normal weight.

With 50 trained Strength, the original cuirass grants 20. Each Strength module adds another 15.5, so one module gives 85.5 total and two give 101 before other game modifiers. The percentages use the same trained value and never compound. The grid shows the current contribution of each active module. **ACTIVE BONUSES** lists the combined contribution of the cuirass and powered modules by attribute, plus generator output and the effective percentage of suit weight removed. It updates when you toggle a module or lose power.

The seven built-in attribute modules and two generators fill the original Dorulak grid at **18 / 20** power. A drop that exceeds the budget leaves the item in your hand or in the source inventory.

**Off** means you switched that copy off. It stays in the grid and contributes no bonuses, power draw or generation. This choice persists across saves and suit changes. Older saves start with every module enabled.

**Offline** means an enabled module is waiting for power. Removing a matching piece, switching off a generator or changing torsos can cause a shortage. The suit powers generators first, then tries each consumer in installation order, skipping any that exceed the remaining budget. Moving a module keeps its priority. Offline modules keep their cells and resume automatically when enough power is available.

You can install multiple copies of any module, including generators. Each copy occupies its own cells and contributes separately. For example, four Strength modules use all 8 power of a complete Dorulak set. Equipment multipliers, injuries and hunger can affect the final values. Trained attributes stay unchanged.

The component recipes changed in 0.6.0. Finish or cancel earlier jobs and empty the workbench before upgrading. Old production queues have no migration. If a module pack goes missing, its items stay in their cells without providing bonuses until the pack returns. Testing covers local play. Remote multiplayer is unverified. Merchants and armor resistance changes are outside this prototype.

## Power Armor Workbench

Under **Smithing**, complete **Plate Armour Crafting**, then research **Power Armor Workbench** at tech level 5 for **1 AI Core**. Existing saves with only Plate Armour Crafting also need this new research. Armor designs unlock separately. In **Build → CRAFTING**, select **Power Armor Workbench** and place it indoors. Construction takes 6 Iron Plates and 2 Electrical Components. The bench draws 10 power and uses one worker's Armour Smithing skill. The station has a custom model and collision. The diagnostic terminal and armor hooks are decorative. Each component has its own model and icon, occupies 2×2 cells and stacks up to 10.

### Storage and automatic hauling

![Labelled component crates and module chest](art/Storage.png)

**Plate Armour Crafting** also unlocks five containers in **Build → STORAGE**. Each costs **1 Iron Plate**. The four component crates can also be placed outdoors. The module chest requires indoor placement.

- **Storage: Microprocessors**, **Storage: Servomotors**, **Storage: Powered Frames** and **Storage: Reinforced Plates** each hold 100 units of the named part.
- **Storage: Power Armor Modules** is a compact 9×9 chest that accepts all registered upgrade modules, including those from loaded add-ons.
- **Storage: Power Armor Backpacks** appears when registered backpacks are available. This 20×12 crate takes only supported packs and also costs one Iron Plate. Hauling jobs can collect empty packs from the worker's inventory as well as the bench. Keep personal spares equipped or loaded to exclude them.

Place the containers near the workbench. Select a hauler, enable **Jobs** and **Shift + right-click** each container to add a permanent hauling job. Assign a smith to the bench and queue the recipes. For example, the hauler stores finished Microprocessors and Servomotors, and the smith can fetch them for a queued Powered Frame. Use **Repeat Queue** on separate benches for continuous production. On one bench, turn repeat off when switching to the next stage.

### Backpack production

Research **Series T Power Armour** for the Series T Recon and Logistics packs. Both work without a suit or module power. Add-ons may list native CONTAINER IDs in an armor definition's optional `backpackCrafts` array. The workbench and storage filter use the available IDs once each. Missing optional records are skipped so older sets still load. With `exclusiveCrafting`, only those recipes move from their original workstations. Packs are never counted as armor pieces.

### Armor production

Every component recipe uses one unit of each ingredient. You can make all four at the same workbench.

| Component | Ingredients | Base hours |
| --- | --- | ---: |
| Microprocessor | Electrical Components + Copper Alloy Plates | 1 |
| Servomotor | Steel Bars + Copper | 1 |
| Powered Frame | Microprocessor + Servomotor | 2 |
| Reinforced Plates | Armour Plating + Steel Bars | 1 |

Research **Dorulak Power Armour** for the original and C1 suits. Updated Dorulak packs use **Series T Power Armour** for Infantry and DHN-Y. Older packs unlock all four suits through Dorulak. Every armor recipe at this station draws **Powered Frame + Reinforced Plates** in proportion to coverage. With the framework enabled, only the Power Armor Workbench can make Dorulak. All other Heavy Armour Smithy recipes remain available.

**One full Dorulak set** starts with 18 Steel Bars and 9 each of Electrical Components, Copper Alloy Plates, Copper and Armour Plating. Workbench construction and module costs are separate.

1. Make 9 Microprocessors and 9 Servomotors. Combine the stacks into 9 Powered Frames.
2. Make 9 Reinforced Plates. Supply both stacks to the armor recipes.
3. Queue the Cuirass, Greaves, Boots and Helmet. Collect each finished piece so the next one can start.

For fewer clicks, put one component in **Repeat Queue** and supply just 9 units of each input. Turn repeat off and cancel the waiting job once the stack is ready. Automatic resupply can keep the station running.

The components take 45 base work hours before final armor assembly. The four pieces use 8.1 of each stack in total. The station retains the remaining 0.9 of each material. Actual work time depends on the smith and game settings.

### Upgrade modules

Each module uses a Microprocessor and one other ingredient. Equip a registered torso to install or use the modules.

| Module | Ingredients | Base hours |
| --- | --- | ---: |
| Strength | 1 Microprocessor + 1 Steel Bar | 2 |
| Dexterity | 1 Microprocessor + 2 Electrical Components | 2 |
| Toughness | 1 Microprocessor + 1 Armour Plating | 2 |
| Generator | 1 Microprocessor + 2 Copper Alloy Plates | 2 |
| Athletics | 1 Microprocessor + 2 Copper | 2 |
| Perception | 1 Microprocessor + 3 Electrical Components | 2 |
| Melee Attack | 1 Microprocessor + 2 Steel Bars | 2 |
| Martial Arts | 1 Microprocessor + 2 Armour Plating | 2 |
| Computerized Visor | 1 Microprocessor + 4 Electrical Components | 2 |
| Improved Servos | 1 Microprocessor + 3 Servomotors | 2 |
| Stealth Girl | 1 Microprocessor + 4 Servomotors | 2 |
| Precision Lockpicks | 1 Microprocessor + 2 Servomotors | 2 |
| Sedative | 1 Microprocessor + 3 Electrical Components | 2 |
| Lazarus | 1 Microprocessor + 4 Electrical Components | 2 |
| Silent Servos | 1 Microprocessor + 2 Servomotors | 2 |
| Lightweight Plates | 1 Microprocessor + 2 Reinforced Plates | 2 |

Lazarus uses no medical supplies. Each powered copy adds one point of bandaging every four simulation seconds. It cannot restore health or blood, revive the dead, or repair robotic parts. Switching it off, losing power or removing the cuirass stops further treatment.

Each Silent Servos module adds a processor and two servomotors to your production plan. You can craft all sixteen module types even without an armor mod.

## Optional test kit

The free kit is off by default. For local testing, set `"enableTestKit": true` in the framework's own `powerarmor.json` and restart Meitou. **Claim test kit** grants one of each registered module once per character. Other mod packs cannot enable this option. Switching it off keeps previously claimed items.

## Register content from another mod

Existing `powerarmor.json` files still work. A data-only mod can ship that file alongside its own `.mod` without compiling any C#. For a code mod, reference the installed `PowerArmorFramework.dll` with `Private="false"` and declare the dependency in your API 2 manifest. Do not bundle a private copy of PAF.

```json
"dependencies": [{ "id": "power-armor-framework", "version": ">=0.18.0" }]
```

Implement `IModDataPhase` on your mod entry alongside `IMod`. Call the public API from `EditData` after PAF. Either argument can be omitted when supplying only suits or only modules.

```csharp
using Meitou.Modding;
using PowerArmorFramework;

public sealed class ExampleMod : IMod, IModDataPhase
{
    public void EditData(ModDataContext context)
    {
        PowerArmorMod.Register(context,
            armours: [new("example.suit", "Example Suit", "10-Example.mod",
                          CraftPieces: ["10-Example.mod"])],
            modules: [new("example.boost", "11-Example.mod", "Boost",
                          "Strength", 5, 2, 2, "boost.png", EnergyCost: 2)]);
    }

    public void Initialize(ModContext context) { }
}
```

The torso must exist in the merged data or be created during an ordinary `EditData` pass. PAF creates the module ITEM itself and loads `icons/boost.png` from the calling mod. Submit each definition once, through either JSON or code. Every compatible torso can use modules from any pack, subject to the usual space and power limits.

PAF collects registrations per database, then runs discovery, validation and recipe generation once in `EditLateData`, after all ordinary data passes. Changes made later by other late passes are outside this window. Registration during `Initialize` is too late. Each invalid call or external JSON file is rejected as a unit and logged with its source. Keep IDs unique across providers. The built-in definitions load first, followed by JSON packs in data file order and API calls sorted by mod ID.

## Add a power armor set

Ship the following optional `powerarmor.json` next to your own mod file. Use the body ARMOUR record ID. A separate integration mod can also target an existing suit without editing its original files.

```json
{
  "formatVersion": 1,
  "armours": [{
    "id": "example-suit",
    "name": "Example Suit",
    "torso": "10-Example.mod",
    "gridWidth": 4,
    "gridHeight": 4,
    "energyCapacity": 5,
    "pieceEnergy": { "16-Example.mod": 2 },
    "strengthPercent": 0,
    "craftPieces": ["10-Example.mod", "16-Example.mod"],
    "exclusiveCrafting": true,
    "pieceWeightsKg": { "10-Example.mod": 34, "16-Example.mod": 20 }
  }],
  "modules": []
}
```

Register each torso separately with a unique ID and an ARMOUR record in the body slot (5). The optional integer `energyCapacity` ranges from 0 to 1000 and defaults to 5. The optional `pieceEnergy` map assigns 1 to 1000 power to each matching accessory record when equipped. Each record counts once. Lightweight Plates affect the torso and equipped items registered for this set through crafting, accessory power or legacy pieces. Set `strengthPercent` from 0 to 100 to add a percentage of trained Strength while equipped. It defaults to 0. Each dimension accepts 1 to 8 cells and defaults to 4. The included 2×2 modules need at least two cells on each side. Legacy `pieces` lists with one body record still work. Only successfully loaded mods participate. Dorulak supplies its own armor registry. Keep each suit in its own content pack and avoid copying it into PAF.

`craftPieces` is optional. List each ARMOUR record you want to make at the Power Armor Workbench, including the torso if applicable. Your mod still controls research unlocks. Omit the list to register a torso for modules only.

Set `exclusiveCrafting` to `true` to remove the listed pieces from other stations when the framework loads. It defaults to `false`. Optional `pieceWeightsKg` entries set fixed weights for the torso or its listed craft pieces. Use a positive weight and define each piece only once. Meitou normally calculates graded armor weight from coverage. The framework applies these overrides at runtime to the named records only.

## Add modules

As of 0.18.1, `Assassination` uses the native skill. Each point granted by a PAF `Lockpicking` module also adds 2% to picking progress per second. Use a fixed bonus with zero bonusPercent for Lockpicking. The timer adjustment uses the existing Harmony dependency to patch Meitou’s internal Lockpicking.Roll method. If the signature changes, PAF logs a warning and keeps the skill bonus.

Specialized modules use fixed effects with zero bonusPercent. Visor applies the same bonus to Perception and Crossbows. ImprovedServos adds flat Strength. WeightReduction applies a percentage above 0 and below 100 to equipped suit weight and permits an energy cost of zero.

Use the framework's `powerarmor.json` as a reference. Each module needs a unique `id`, a new ITEM record ID in `record`, a display `name`, an `attribute` (Strength, Dexterity, Toughness, Athletics, Stealth, Perception, MeleeAttack or MartialArts), a positive `bonus` up to 100, `width` and `height` from 1 to 4, and the filename of a PNG in the pack's `icons/` folder. Set `bonusPercent` to an integer from 0 to 100 for the additional percentage of the trained attribute. Existing packs default to zero. Set `energyCost` to an integer from 1 to 1000 (default 1). A generator instead uses `"attribute": "Generator"`, zero for `bonus`, `bonusPercent` and `energyCost`, and a positive `energyGeneration` up to 1000. Keep published IDs and dimensions stable for saved games. The test kit includes all registered modules. With additional packs, equip an empty backpack if the kit exceeds the space in your main inventory. Invalid packs are skipped and logged.

## Translate the interface

Copy `locales/en_GB.json` to the game's locale code, for example `locales/es_ES.json`. Translate values, keep keys and placeholders such as `{0}` unchanged, and restart Meitou. Missing entries use English. To translate an item name, add an entry keyed by its module ID, such as `paf.strength`. Keep gameplay identifiers and the JSON field names unchanged.

## Build and install from source

Requires the .NET 11 SDK, Python 3, Kenshi, Dorulak 2.4 and Meitou 0.31.1. No client rebuild is needed. The scripts default to Fedora paths. On other Linux installations set `DOTNET` to the absolute path of the .NET 11 executable, `KENSHI_ROOT` to the game directory and `MEITOU_DIRECTORY` to the client assembly directory.

```bash
python3 scripts/package.py
python3 scripts/deploy.py
```

Integration tests use the original Dorulak 2.4 as a fixture. Set `DORULAK_MOD` to its absolute .mod path if needed. The loader checks standalone discovery in both a simulated Steam Workshop folder and a local installation, PAF before Dorulak, both load orders in separate Workshop folders when the current Dorulak project is available, and two dependent providers in both orders with a version 1 saved grid. Deployment only updates PAF. To test against Meitou 0.47.1, run `MEITOU_DIRECTORY="$HOME/.local/share/Meitou/versions/0.47.1" python3 scripts/package.py`. Run the default build again before distributing for 0.31.1.

The game assets in `workbench/` are ready to use. The Blender scripts generate `art/Power Armor Workbench.blend`, `art/Power Armor Components.blend` and `art/Power Armor Module.blend` with editable meshes and a packed texture. To regenerate the design, use `python3 art/atlas.py` with NumPy, Pillow and Source Code Pro on Fedora, then `blender -b -noaudio --python-exit-code 1 --python art/station.py` with Kenshi IO Tools enabled. Run the same Blender command with `art/components.py` to rebuild the four part meshes and their inventory icons. Run `python3 scripts/build_icons.py --storage` to rebuild the labelled crates, module chest, collision shapes, shared atlas and editable `art/Power Armor Storage.blend`. Run `python3 scripts/build_icons.py` to export the shared module case and render the first eleven inventory icons. Run the Blender command with `art/silent.py` for the twelfth. Regeneration replaces the corresponding editable file and preview. Save manual edits separately.

Build overrides include `DOTNET`, `MEITOU_DIRECTORY` and `KENSHI_ROOT`. Pass `--mods-dir` to deploy to a different installation. The installer checks package hashes, backs up the previous version and load order outside the mods directory, and preserves customized registries. The checks exercise native inventory controls, paused commands and save/load with the installed Meitou assemblies. Visual verification still requires an in-game session.
