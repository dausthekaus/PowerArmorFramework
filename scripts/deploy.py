#!/usr/bin/env python3
"""Install the checked framework, preserving existing custom files."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import tempfile
from datetime import datetime

repo = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--mods-dir", type=Path, default=Path.home()/".local/share/Steam/steamapps/common/Kenshi/mods")
args = parser.parse_args()
mods = args.mods_dir.expanduser().resolve(strict=True)
source = repo/"artifacts/package/PowerArmorFramework"
manifest = json.loads((source/"meitou.json").read_text())
assert manifest["id"] == "power-armor-framework" and (source/"PowerArmorFramework.dll").is_file()
check = json.loads((repo/"artifacts/checks.json").read_text())
assert check["isolatedLoaderChecked"], "Run the complete package checks before deploying."
sha = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
assert check["dllSha256"] == sha(source/"PowerArmorFramework.dll"), "Rebuild and check the package before deploying."
assert all(sha(source/name) == digest for name, digest in check["files"].items()), "The staged package changed after checking."
config = mods.parent/"data/mods.cfg"
original = config.read_bytes()
lines = original.decode("utf-8-sig").splitlines()
newline = b"\r\n" if b"\r\n" in original else b"\n"
updated = original
for name in ("PowerArmorFramework.mod",):
    if name not in [line.strip() for line in lines]:
        updated += (b"" if not updated or updated.endswith(b"\n") else newline) + name.encode() + newline
stamp = datetime.now().strftime("%Y%m%d-%H%M%S-%f")
backups = mods.parent/"mod-backups"/("power-armor-"+stamp)
target = mods/"PowerArmorFramework"
staging = Path(tempfile.mkdtemp(prefix=".paf-deploy-", dir=mods))
installed = False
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
                "745104b0c1b3f0aef964c48a4ddc111028487c931bf62d6a2d9afb9f5aa29343",
                "dc773e8abcd611df56c809b2ca1c779b78ab514d3609900dbb4a5d9c1b39abad",
                "5bcd09052f145c64fc51f641d43d4ecde704f2b8fafeab14d594bdd223ffc139",
                "a4bbee4ccae00b60d020a481c92b1747d033b3beb0506f091b8fbc3f550d171f",
                "bee89f5d4de81ee04e7db48ca2a11cbc3fbcb97c990eefdcd6318bec80cbcc4a",
                "510256d83d2caf0558a0faafd31f41ba032a530bceb07a95a5d7315a87c9cadc",
                "a93b15549e944a3721dc5058b480dcb0f8b1f71f4e4b15959c9a0e1e79dc3327",
                "711463c56e274e55ec066b4fd41151cd75bf955c5cc58a5ca58a5d4a9dbb2316",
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
    if target.exists():
        target.rename(backups/"PowerArmorFramework")
        previous = True
    stage.rename(target)
    installed = True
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
    assert config.read_bytes() == updated
    receipt = {"version": manifest["version"], "destination": str(target), "verified": verified,
               "preserved": preserved, "backup": str(backups), "enabled": True}
    (repo/"artifacts/deployment.json").write_text(json.dumps(receipt, indent=2)+"\n")
except BaseException:
    if config.read_bytes() == updated and updated != original: config.write_bytes(original)
    if installed: shutil.rmtree(target)
    if previous: (backups/"PowerArmorFramework").rename(target)
    raise
finally:
    shutil.rmtree(staging)
print(f"Deployed and verified {manifest['version']}: {target}")
print(f"Enabled PowerArmorFramework. Backup: {backups}")
if preserved: print("Preserved existing JSON: "+", ".join(preserved))
print("Restart Meitou to load the framework; select a character and open Inventory > Modules.")
