# Add a suit to Power Armor Framework

An existing Kenshi armor mod can support PAF with one JSON file. Your mod supplies the armor records and models. PAF supplies the module grid, power management and upgrades. You can keep your original crafting stations and research.

## 1. Find the armor records

Open your mod in the Forgotten Construction Set (FCS). Find the chest piece under **ARMOUR** and copy its full **String ID**, including the file suffix. Check that it uses the body slot (5). A display name or mesh filename will not work.

For a first test, the chest piece alone is enough. If you have greaves, boots or a helmet, copy their IDs too. Use the IDs shown in FCS even if a record comes from a different file.

## 2. Put the file beside your mod

Create a UTF-8 file called `powerarmor.json` in your own mod folder. Keep it beside the .mod file when publishing a separate Workshop item. Leave PAF’s own file in place and register each suit only once. The example folder looks like this.

```text
Ranger/
├── Ranger.mod
└── powerarmor.json
```

Keep this file out of the PAF folder so updates leave your definitions intact. To support someone else's armor, you can ship a separate enabled compatibility mod containing the JSON beside its own `.mod` file. The original armor mod must also be enabled.

## 3. Register the suit

Copy the example below. Replace `myteam.ranger` with a unique, stable ID and `Ranger` with your suit's display name. Replace **each full record ID** with the one from FCS. The example numbers are placeholders.

```json
{
  "formatVersion": 1,
  "armours": [
    {
      "id": "myteam.ranger",
      "name": "Ranger",
      "torso": "10-Ranger.mod",
      "gridWidth": 5,
      "gridHeight": 4,
      "energyCapacity": 3,
      "pieceEnergy": {
        "16-Ranger.mod": 2,
        "19-Ranger.mod": 1,
        "21-Ranger.mod": 1
      }
    }
  ],
  "modules": []
}
```

Here, 10 is the torso, 16 the greaves, 19 the boots and 21 the helmet. The torso opens a **5×4 grid with 3 power**. Equipping the other three pieces adds 2 + 1 + 1 for **7 power** total. A spare in a backpack adds nothing.

For a torso-only suit, replace the entire `pieceEnergy` object with `{}`. Keep `"modules": []` to use existing modules without defining new ones. To add another suit, append a second object inside `armours` with a different ID and torso.

| Optional field | What it controls |
| --- | --- |
| `gridWidth`, `gridHeight` | Each dimension accepts 1–8 cells. The default is 4×4. Allow at least 2×2 for standard modules. |
| `energyCapacity` | Base power from the torso, 0–1000. Defaults to 5. |
| `pieceEnergy` | Extra power per matching non-torso armor record, 1–1000. Each equipped record counts once. |
| `strengthPercent` | Bonus based on trained Strength, 0–100. Defaults to 0. |

## 4. Test before publishing

1. Enable PAF and your mod in Meitou, then restart the client. A JSON pack can load after PAF.
2. Equip the torso. Open the character's main inventory and select **MODULES**. The button is always visible. Check the grid and power to confirm registration.
3. Equip the other pieces one at a time and check the power meter. With the full example set, install a Computerized Visor (4 power) and Silent Servos (2 power). The meter should read **6/7**.
4. Remove the greaves. The budget drops to 5. If you installed the visor first, Silent Servos goes offline. Reequip the greaves to restore it.
5. Save and reload. Check placement, then remove the torso. Modules return to inventory or wait under **Recover** if space runs out.

## Optional workbench recipes

The starter file leaves crafting unchanged. To offer the four pieces at the Power Armor Workbench as well, insert these fields inside the suit object, just before `"torso"`. Replace the sample IDs here too.

```text
"craftPieces": ["10-Ranger.mod", "16-Ranger.mod", "19-Ranger.mod", "21-Ranger.mod"],
"exclusiveCrafting": false,
```

Your mod still controls the research unlocks. Set `exclusiveCrafting` to `true` only if you want PAF to remove those recipes from other stations. The workbench has its own research. Pieces listed in `craftPieces` or `pieceEnergy` count toward the matching set.

## If the grid stays inactive

- Check the Meitou log for `Rejected power armour pack` and the filename. One invalid definition rejects that entire external JSON file.
- Check the spelling of `armours`, the file extension, missing commas and any unrecognized fields. Do not include comments or trailing commas in JSON.
- Check that the torso is an enabled body-slot ARMOUR record and that another mod has not already registered it. Register each suit once, through JSON or the C# API.
- If you have both a local copy and a Workshop subscription with the same mod name, Meitou loads the local copy first. Check which copy you edited.
