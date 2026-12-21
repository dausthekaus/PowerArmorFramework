"""Rebuild the shared OGRE case and its inventory renders with the Kenshi Blender exporter."""
from ctypes.util import find_library
import os
from pathlib import Path
import subprocess
import tempfile


def build(script="modules.py"):
    env = dict(os.environ, ALSOFT_DRIVERS="null")
    art = Path(__file__).resolve().parents[1]/"art"
    with tempfile.TemporaryDirectory(prefix="paf-ocio-") as tmp:
        # Fedora's Blender 5.2 ships a 2.5 profile alongside the 2.4 runtime.
        # Keep its LUTs and use a private compatibility copy for this run only.
        base = Path("/usr/share/blender/5.2/datafiles/colormanagement")
        if ("OCIO" not in env and (base/"config.ocio").is_file()
                and find_library("OpenColorIO") == "libOpenColorIO.so.2.4"):
            config = (base/"config.ocio").read_text()
            config = config.replace("ocio_profile_version: 2.5", "ocio_profile_version: 2.4")
            search = ":".join(str(base/name) for name in ("icc", "luts", "filmic"))
            target = Path(tmp)/"config.ocio"
            target.write_text(config.replace('"icc:luts:filmic"', f'"{search}"'))
            env["OCIO"] = str(target)
        subprocess.run(["blender", "-b", "-noaudio", "-t", "6", "--python-exit-code", "1",
                        "--python", str(art/script)], env=env, check=True)


if __name__ == "__main__":
    import sys
    if "--storage" in sys.argv:
        subprocess.run([sys.executable, str(Path(__file__).resolve().parents[1]/"art/atlas.py"), "--storage"], check=True)
        build("storage.py")
    else:
        build()
        build("silent.py")
        build("specialists.py")
