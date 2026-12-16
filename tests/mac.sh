#!/bin/sh
# The shared tests on a Mac, against the app already installed there.
#
#   tests/mac.sh [mobium test's flags]
#
# The steps that put a phone's on-screen keyboard away are left out: a Mac
# has none, and Mobium refuses them there. Every other step runs as written.
# Run it in a macOS virtual machine: Mobium refuses any other Mac unless
# MOBIUM_DESKTOP_HOST=1 is set, because it moves the real pointer.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
cp "$HERE/mac.config.json" "$WORK/"
python3 -I - "$HERE" "$WORK" <<'PY'
import json, sys
src, dst = sys.argv[1:]
for name in ("shop.test.json", "checkout.test.json"):
    suite = json.load(open(f"{src}/{name}"))
    for test in suite["tests"]:
        test["steps"] = [s for s in test["steps"] if "keyboard" not in s]
    json.dump(suite, open(f"{dst}/{name}", "w"), indent=2)
PY
mobium test --config "$WORK/mac.config.json" "$@"
