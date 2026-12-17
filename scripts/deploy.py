#!/usr/bin/env python3
"""Install the checked framework and Dorulak JSON integration, preserving existing custom files."""
from pathlib import Path
import argparse
import hashlib
import json
import os
import shutil
import tempfile
from datetime import datetime

repo = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--mods-dir", type=Path, default=Path.home()/".local/share/Steam/steamapps/common/Kenshi/mods")
parser.add_argument("--update-dorulak", action="store_true", help="Upgrade stock Dorulak 2.2 or 2.3 to the checked 2.4 build")
args = parser.parse_args()
mods = args.mods_dir.expanduser().resolve(strict=True)
source = repo/"artifacts/package/PowerArmorFramework"
manifest = json.loads((source/"meitou.json").read_text())
assert manifest["id"] == "power-armor-framework" and (source/"PowerArmorFramework.dll").is_file()
assert (mods/"Dorulak/Dorulak.mod").is_file(), "Install the checked Dorulak package first."
check = json.loads((repo/"artifacts/checks.json").read_text())
assert check["isolatedLoaderChecked"], "Run the complete package checks before deploying."
sha = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
assert check["dllSha256"] == sha(source/"PowerArmorFramework.dll"), "Rebuild and check the package before deploying."
assert all(sha(source/name) == digest for name, digest in check["files"].items()), "The staged package changed after checking."
assert check["integrationSha256"] == sha(repo/"integrations/Dorulak/powerarmor.json"), "Recheck the modified integration JSON."
armor_target = mods/"Dorulak/Dorulak.mod"
armor_source = Path(os.environ.get("DORULAK_MOD", repo/"../Dorulak/Dorulak-Linux/Dorulak-2.4/Package/Dorulak/Dorulak.mod")).expanduser()
stock_22 = "74f62fa9f059a63f71153d828c11e60f4bc0cc54fa92e24dde1115391c69a00a"
stock_23 = "8a3c9d09ef9f368438a9e60d52e80189af403ef2ba440d11fc220122c4671b3a"
if args.update_dorulak:
    original_armor = sha(armor_target)
    assert sha(armor_source) == check["dorulakSha256"], "Recheck the standalone build before deploying."
    assert original_armor in (stock_22, stock_23, check["dorulakSha256"]), "Preserving modified Dorulak.mod."
config = mods.parent/"data/mods.cfg"
original = config.read_bytes()
lines = original.decode("utf-8-sig").splitlines()
newline = b"\r\n" if b"\r\n" in original else b"\n"
updated = original
for name in ("Dorulak.mod", "PowerArmorFramework.mod"):
    if name not in [line.strip() for line in lines]:
        updated += (b"" if not updated or updated.endswith(b"\n") else newline) + name.encode() + newline
stamp = datetime.now().strftime("%Y%m%d-%H%M%S-%f")
backups = mods.parent/"mod-backups"/("power-armor-"+stamp)
target = mods/"PowerArmorFramework"
integration = mods/"Dorulak/powerarmor.json"
staging = Path(tempfile.mkdtemp(prefix=".paf-deploy-", dir=mods))
installed = False
integration_added = False
armor_changed = False
previous = False
preserved = []
try:
    stage = staging/"PowerArmorFramework"
    if target.exists(): shutil.copytree(target, stage)
    else: stage.mkdir()
    for item in source.rglob("*"):
        if not item.is_file(): continue
        rel = item.relative_to(source)
        output = stage/rel
        # Only migrate stock registry versions. Never replace locally tuned modules.
        if rel.as_posix() == "powerarmor.json" and output.exists() and sha(output) not in {
                "c6a1ae3208056e67ec8e2ead72a0cb6b6ea050791f8b89eba25bb637af3e8be4",
                "58414b03c5d2f75102350c954e5439851290f549cbf2b6567c7ea327c0671e5b",
                "aa425a6a4741ee19977bd386ab3ddd163939a744a592c90749117b87022847fb",
                "fb9712fddda54002e10c3f392a98f75ad7a7bbf4e332d63cbb68bbd74f610108",
                "316de187e774d8e1df8ce9afa4eac116a7e671597abfcb982a629357f9bc533e",
                "bb3af16dd76ee7e92e579107bbdfcc2988ec7324ebbcb67d0470e2abf853f92f"}:
            preserved.append(str(target/rel))
            continue
        output.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(item, output)
        assert sha(item) == sha(output), f"Staging verification failed: {rel}"
    assert config.read_bytes() == original, "Load order changed during staging."
    backups.mkdir(parents=True)
    shutil.copy2(config, backups/"mods.cfg")
    if args.update_dorulak and sha(armor_target) != check["dorulakSha256"]:
        pending_armor = staging/"Dorulak.mod"
        shutil.copy2(armor_source, pending_armor)
        shutil.copy2(armor_target, backups/"Dorulak.mod")
        assert sha(backups/"Dorulak.mod") == sha(armor_target) == original_armor
        pending_armor.replace(armor_target)
        armor_changed = True
    if target.exists():
        target.rename(backups/"PowerArmorFramework")
        previous = True
    stage.rename(target)
    installed = True
    # Replace only the unmodified legacy set registration. Custom packs retain their settings.
    if integration.exists() and sha(integration) not in {
            "d9342fe26187c452ab4c119d1eaf494ad006b744981d07d04d1428c3a3af1ee0",
            "1260d457b6849edbac995d9c90417732d7da14374762f4815f51b26fcd6eda5b",
            "d489a5cfb9477fbb621295adb73a27f5f9b5151c25ba1f7ffa5b47c0046105e6",
            "57fefc745b0c68967a7b841ff52e96166c6b86edd6e6fad958a57051227be410",
            "533f0264c24752cdcda2d95b62289ad10be7e1f7abf39ffba6cefe663272540e",
            "b889aada76c0726cd56ac28fe2d911f51cbf33453fe5c36872381f767e388500",
            "f276e499a68518acc03544256e219966351c16c87a555620af6beafb433098b6",
            "29db0f53883e934cf3c5548a16c198bbccc61e5984b0e2441931d5d8ebda20af"}:
        preserved.append(str(integration))
    else:
        if integration.exists(): shutil.copy2(integration, backups/"Dorulak-powerarmor.json")
        pending = staging/"powerarmor.json"
        shutil.copy2(repo/"integrations/Dorulak/powerarmor.json", pending)
        pending.rename(integration)
        integration_added = True
    if updated != original:
        assert config.read_bytes() == original, "Load order changed during deployment."
        with tempfile.NamedTemporaryFile(dir=config.parent, prefix=".paf-mods-", delete=False) as stream:
            pending_config = Path(stream.name)
            stream.write(updated)
        try:
            shutil.copymode(config, pending_config)
            pending_config.replace(config)
        finally:
            pending_config.unlink(missing_ok=True)
    verified = []
    for item in source.rglob("*"):
        if not item.is_file(): continue
        dest = target/item.relative_to(source)
        if str(dest) in preserved: continue
        assert sha(item) == sha(dest), f"Installed verification failed: {dest}"
        verified.append({"path": str(dest), "sha256": sha(dest)})
    if args.update_dorulak:
        assert sha(armor_target) == check["dorulakSha256"]
        verified.append({"path": str(armor_target), "sha256": sha(armor_target)})
    if integration_added:
        assert sha(integration) == sha(repo/"integrations/Dorulak/powerarmor.json")
        verified.append({"path": str(integration), "sha256": sha(integration)})
    assert config.read_bytes() == updated
    receipt = {"version": manifest["version"], "destination": str(target), "verified": verified,
               "preserved": preserved, "backup": str(backups), "enabled": True}
    (repo/"artifacts/deployment.json").write_text(json.dumps(receipt, indent=2)+"\n")
except BaseException:
    if armor_changed:
        shutil.copy2(backups/"Dorulak.mod", staging/"original.mod")
        (staging/"original.mod").replace(armor_target)
    if config.read_bytes() == updated and updated != original: config.write_bytes(original)
    if integration_added:
        if (backups/"Dorulak-powerarmor.json").exists(): shutil.copy2(backups/"Dorulak-powerarmor.json", integration)
        else: integration.unlink(missing_ok=True)
    if installed: shutil.rmtree(target)
    if previous: (backups/"PowerArmorFramework").rename(target)
    raise
finally:
    shutil.rmtree(staging)
print(f"Deployed and verified {manifest['version']}: {target}")
print(f"Enabled Dorulak and PowerArmorFramework. Backup: {backups}")
if preserved: print("Preserved existing JSON: "+", ".join(preserved))
print("Restart Meitou to load the framework; select a character and open Inventory > Modules.")
