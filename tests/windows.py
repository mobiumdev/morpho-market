"""The shared tests on Windows, against the app already started there once.

    python tests/windows.py [mobium test's flags]

The app's name is its program's on Windows, and the steps that put a phone's
on-screen keyboard away are left out: a PC has none. Every other step runs as
written. Run it on the signed-in desktop of the PC the app runs on. Mobium
drives it with the real pointer and keyboard: leave them alone until the
tests end.
"""
import json
import os
import pathlib
import subprocess
import sys
import tempfile

here = pathlib.Path(__file__).resolve().parent
with tempfile.TemporaryDirectory() as work:
    config = pathlib.Path(work, "windows.config.json")
    config.write_text((here / config.name).read_text("utf-8"), "utf-8")
    for name in ("shop.test.json", "checkout.test.json"):
        suite = json.loads((here / name).read_text("utf-8"))
        suite["app"] = "MorphoMarket.exe"
        for test in suite["tests"]:
            test["steps"] = [s for s in test["steps"] if "keyboard" not in s]
        pathlib.Path(work, name).write_text(json.dumps(suite, indent=2), "utf-8")
    mobium = os.environ.get("MOBIUM", "mobium")
    sys.exit(subprocess.run([mobium, "test", "--config", str(config), *sys.argv[1:]]).returncode)
