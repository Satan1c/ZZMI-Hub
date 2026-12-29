import ctypes
import json
import sys
import tempfile
from pathlib import Path

MISSING_ENDIF = 40014
REQUEST_NOT_JSON = 40042

library = ctypes.CDLL(sys.argv[1])
for name in ("zzmi_version", "zzmi_tools", "zzmi_run", "zzmi_analyze", "zzmi_mods"):
    getattr(library, name).restype = ctypes.c_void_p
library.zzmi_run.argtypes = library.zzmi_analyze.argtypes = library.zzmi_mods.argtypes = [ctypes.c_char_p]
library.zzmi_free.argtypes = [ctypes.c_void_p]


def call(function, *arguments):
    reply = function(*arguments)
    try:
        return ctypes.string_at(reply).decode("utf-8")
    finally:
        library.zzmi_free(reply)


with tempfile.TemporaryDirectory() as folder:
    Path(folder, "mod.ini").write_text("[TextureOverrideA]\nhash = 12345678\nif $x\n")
    request = json.dumps({"path": folder, "identify": False}).encode()

    version = call(library.zzmi_version)
    tools = json.loads(call(library.zzmi_tools))
    analysis = json.loads(call(library.zzmi_analyze, request))
    listed = json.loads(call(library.zzmi_mods, json.dumps({"path": folder}).encode()))
    lint = json.loads(call(library.zzmi_run, json.dumps({"path": folder, "tools": ["lint"]}).encode()))
    broken = json.loads(call(library.zzmi_run, b"{ not json"))

assert version, "empty version"
assert any(tool["id"] == "fix" for tool in tools["presets"]), tools
first = analysis["mods"][0]["diagnostics"][0]["message"]
assert first["code"] == MISSING_ENDIF and first["args"] == ["3"], analysis
assert lint["readOnly"] and lint["mods"][0]["entries"], lint
assert listed["mods"] == ["mod.ini"], listed
assert broken["error"]["code"] == REQUEST_NOT_JSON, broken
print(f"zzmi_hub {version}: {len(tools['tools'])} tools, analysis and run replies OK")
