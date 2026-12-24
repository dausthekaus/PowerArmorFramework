#!/usr/bin/env python3
"""Build, check and stage the framework against the installed Meitou release."""
from pathlib import Path
import hashlib
import sys
import os
import subprocess
import tempfile
import shutil
import json

repo = Path(__file__).resolve().parents[1]
dotnet = os.environ.get("DOTNET", "/usr/lib64/dotnet/dotnet")
meitou = Path(os.environ.get("MEITOU_DIRECTORY", Path.home()/".local/share/Meitou/versions/0.31.1"))
game = Path(os.environ.get("KENSHI_ROOT", Path.home()/".local/share/Steam/steamapps/common/Kenshi"))
env = dict(os.environ, DOTNET_ROOT=str(Path(dotnet).parent), DOTNET_CLI_HOME="/tmp/paf-dotnet",
           DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1", KENSHI_PATH=str(game))
icons = [(repo/"icons"/m["icon"]).read_bytes() for m in json.loads((repo/"powerarmor.json").read_text())["modules"]]
if len(set(icons)) != len(icons) or any(not i.startswith(b"\x89PNG\r\n\x1a\n") for i in icons):
    raise ValueError("Rebuild the module artwork with scripts/build_icons.py")
(repo/"artifacts/checks.json").unlink(missing_ok=True)
release = repo/"../Dorulak/Dorulak-Linux/Dorulak-2.4"
if "DORULAK_MOD" in os.environ:
    dorulak = Path(os.environ["DORULAK_MOD"]).expanduser().resolve()
elif (release/"build.py").is_file():
    subprocess.run([sys.executable, str(release/"build.py")], check=True)
    dorulak = release/"Package/Dorulak/Dorulak.mod"
else:
    dorulak = game/"mods/Dorulak/Dorulak.mod"
if not dorulak.is_file():
    sys.exit("Install Dorulak 2.4 or set DORULAK_MOD to its Dorulak.mod file before running integration checks.")
env["DORULAK_MOD"] = str(dorulak.resolve())
project = repo/"checks/PowerArmorChecks.csproj"
subprocess.run([dotnet, "build", str(project), "-c", "Release", "-v:minimal", f"-p:MeitouDirectory={meitou}"], env=env, check=True)
try:
    subprocess.run([dotnet, str(repo/"checks/bin/Release/net11.0/PowerArmorChecks.dll"), str(repo), str(game), "--package"], env=env, check=True)
    loader = repo/"checks/loader/Loader.csproj"
    subprocess.run([dotnet, "build", str(loader), "-c", "Release", "-v:minimal", f"-p:MeitouDirectory={meitou}"], env=env, check=True)
    # Exercise discovery against the integration being shipped, even before this update is installed.
    with tempfile.TemporaryDirectory(prefix="paf-loader-") as tmp:
        root = Path(tmp)/"steamapps/common/Kenshi"
        root.mkdir(parents=True)
        (root/"data").symlink_to((game/"data").resolve(), target_is_directory=True)
        shutil.copy2(game/"resources.cfg", root)
        # Discover the numeric Workshop folder first. A local copy would mask it.
        workshop = root.parents[1]/"workshop/content/233860/1234567890"
        shutil.copytree(repo/"artifacts/package/PowerArmorFramework", workshop)
        subprocess.run([dotnet, str(repo/"checks/loader/bin/Release/net11.0/Loader.dll"), str(workshop),
                        str(root)], env=dict(env, KENSHI_PATH=str(root)), check=True)
        full = repo.parent/"Dorulak/mod/Dorulak"
        paired = (full/"powerarmor.json").is_file()
        if paired:
            second = workshop.with_name("1234567891")
            shutil.copytree(full, second)
            for first in ("0", "1"):
                subprocess.run([dotnet, str(repo/"checks/loader/bin/Release/net11.0/Loader.dll"),
                                str(workshop), str(root), str(second/"Dorulak.mod")],
                               env=dict(env, KENSHI_PATH=str(root), PAF_ARMOR_FIRST=first), check=True)
            shutil.rmtree(second)
        package = root/"mods/PowerArmorFramework"
        shutil.copytree(repo/"artifacts/package/PowerArmorFramework", package)
        subprocess.run([dotnet, str(repo/"checks/loader/bin/Release/net11.0/Loader.dll"), str(package),
                        str(root)], env=dict(env, KENSHI_PATH=str(root)), check=True)
        armor = root/"mods/Dorulak"
        armor.mkdir(parents=True)
        shutil.copy2(dorulak, armor)
        shutil.copy2(repo/"checks/fixtures/dorulak-2.4.json", armor/"powerarmor.json")
        subprocess.run([dotnet, str(repo/"checks/loader/bin/Release/net11.0/Loader.dll"), str(package),
                        str(root), str(armor/"Dorulak.mod")], env=dict(env, KENSHI_PATH=str(root)), check=True)
        addon = repo/"checks/addon"
        subprocess.run([dotnet, "build", str(addon/"Addon.csproj"), "-c", "Release", "-v:q",
                        f"-p:MeitouDirectory={meitou}"], env=env, check=True)
        for name in ("Suit", "Booster"):
            folder = root/"mods"/name
            folder.mkdir()
            shutil.copy2(package/"PowerArmorFramework.mod", folder/(name+".mod"))
            shutil.copy2(addon/"bin/Release/net11.0/Addon.dll", folder)
            (folder/"meitou.json").write_text(json.dumps(dict(id="test."+name.lower(), apiVersion=2,
                assemblies=["Addon.dll"], entry=name, dependencies=["power-armor-framework"])))
        booster = root/"mods/Booster"
        (booster/"icons").mkdir()
        shutil.copy2(package/"icons/strength.png", booster/"icons/test.png")
        (booster/"powerarmor.json").write_text(json.dumps(dict(formatVersion=1, armours=[], modules=[
            dict(id="test.json", record="2-Booster.mod", name="JSON", attribute="Strength", bonus=1,
                 width=1, height=1, icon="test.png")])))
        for names in (["Suit", "Booster"], ["Booster", "Suit"]):
            run = subprocess.run([dotnet, str(repo/"checks/loader/bin/Release/net11.0/Loader.dll"),
                                  str(package), str(root), *names], env=dict(env, KENSHI_PATH=str(root)),
                                 stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
            print(run.stdout)
            run.check_returncode()
            if not all(word in run.stdout for word in ("test.booster", "missing-torso", "already in use")):
                raise AssertionError("Missing registration diagnostics")
    report = repo/"artifacts/checks.json"
    checked = json.loads(report.read_text())
    checked["dorulakSha256"] = hashlib.sha256(dorulak.read_bytes()).hexdigest()
    checked["isolatedLoaderChecked"] = True
    checked["pairedWorkshopChecked"] = paired
    checked["checks"] += 12 + (16 if paired else 0)
    report.write_text(json.dumps(checked, indent=2)+"\n")
    print(f"PASS {checked['checks']} total checks; package ready for deployment.")
except BaseException:
    (repo/"artifacts/checks.json").unlink(missing_ok=True)
    raise
