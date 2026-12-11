"""Compile every Assets/_Game assembly outside the Unity Editor.

Unity only recompiles when its window has focus, and batch mode cannot run while the
Editor has the project open. This script gives a quick compile check from the terminal:
it reads each .asmdef, builds the assemblies in dependency order with the Roslyn
compiler bundled with Unity, and enforces the asmdef references exactly as declared.

Package assemblies (TextMeshPro, uGUI, test runner) are taken from Library/ScriptAssemblies,
so open the project in Unity at least once first. This does not replace the Editor compile:
it ignores define constraints, version defines and platform-specific code. Like Unity, it
suppresses CS0649 ([SerializeField] fields that look unassigned).

Usage: python tools/compile-check.py [--unity "C:/Program Files/Unity/Hub/Editor/<version>/Editor"]
"""

import argparse
import glob
import json
import os
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAME = os.path.join(ROOT, "Assets", "_Game")
SCRIPT_ASSEMBLIES = os.path.join(ROOT, "Library", "ScriptAssemblies")


def unity_version():
    with open(os.path.join(ROOT, "ProjectSettings", "ProjectVersion.txt"), encoding="utf-8") as f:
        for line in f:
            if line.startswith("m_EditorVersion:"):
                return line.split(":", 1)[1].strip()
    sys.exit("Cannot read the Unity version from ProjectSettings/ProjectVersion.txt")


def load_asmdefs():
    asmdefs = {}
    for path in glob.glob(os.path.join(GAME, "**", "*.asmdef"), recursive=True):
        with open(path, encoding="utf-8-sig") as f:
            data = json.load(f)
        asmdefs[data["name"]] = {"dir": os.path.dirname(path), **data}
    return asmdefs


def sources_for(asm, asmdefs):
    """C# files under the asmdef's folder, excluding folders owned by a nested asmdef."""
    nested = [a["dir"] for a in asmdefs.values() if a["dir"] != asm["dir"] and a["dir"].startswith(asm["dir"] + os.sep)]
    files = glob.glob(os.path.join(asm["dir"], "**", "*.cs"), recursive=True)
    return [f for f in files if not any(f.startswith(d + os.sep) for d in nested)]


def build_order(asmdefs):
    order, done = [], set()

    def visit(name, stack=()):
        if name in done or name not in asmdefs:
            return
        if name in stack:
            sys.exit(f"Assembly reference cycle: {' -> '.join(stack + (name,))}")
        for ref in asmdefs[name]["references"]:
            visit(ref, stack + (name,))
        done.add(name)
        order.append(name)

    for name in sorted(asmdefs):
        visit(name)
    return order


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--unity", default=f"C:/Program Files/Unity/Hub/Editor/{unity_version()}/Editor")
    parser.add_argument("--out", help="Keep the compiled DLLs in this folder instead of a temporary one.")
    parser.add_argument("--define", action="append", default=[],
                        help="Extra preprocessor symbol, e.g. UNITY_STANDALONE_WIN to check Windows-only code. Repeatable.")
    args = parser.parse_args()

    data = os.path.join(args.unity, "Data")
    dotnet = os.path.join(data, "DotNetSdk", "dotnet.exe")
    csc = glob.glob(os.path.join(data, "DotNetSdk", "sdk", "*", "Roslyn", "bincore", "csc.dll"))
    if not os.path.exists(dotnet) or not csc:
        sys.exit(f"Unity's bundled .NET SDK was not found under {data}. Pass --unity.")

    engine_refs = [f for f in glob.glob(os.path.join(data, "Managed", "UnityEngine", "UnityEngine*.dll"))]
    editor_refs = glob.glob(os.path.join(data, "Managed", "UnityEngine", "UnityEditor*.dll"))
    netstandard = os.path.join(data, "NetStandard", "ref", "2.1.0", "netstandard.dll")
    netfx_shim = os.path.join(data, "NetStandard", "compat", "2.1.0", "shims", "netfx", "mscorlib.dll")
    nunit = os.path.join(data, "Resources", "PackageManager", "BuiltInPackages", "com.unity.ext.nunit",
                         "net472", "unity-custom", "nunit.framework.dll")

    asmdefs = load_asmdefs()
    out_dir = os.path.abspath(args.out) if args.out else tempfile.mkdtemp(prefix="marble-rush-compile-")
    os.makedirs(out_dir, exist_ok=True)
    built = {}
    failed = False

    for name in build_order(asmdefs):
        asm = asmdefs[name]
        sources = sources_for(asm, asmdefs)
        if not sources:
            print(f"-- {name}: no sources, skipped")
            continue

        refs = [netstandard] + engine_refs
        if asm.get("includePlatforms") == ["Editor"]:
            refs += editor_refs
        for ref in asm["references"]:
            if ref in built:
                refs.append(built[ref])
            elif ref in asmdefs:
                continue  # A game assembly with no sources produces no DLL.
            else:
                package_dll = os.path.join(SCRIPT_ASSEMBLIES, ref + ".dll")
                if not os.path.exists(package_dll):
                    sys.exit(f"{name}: reference '{ref}' not found in Library/ScriptAssemblies. Open the project in Unity once.")
                refs.append(package_dll)
        if "nunit.framework.dll" in asm.get("precompiledReferences", []):
            refs += [nunit, netfx_shim]

        output = os.path.join(out_dir, name + ".dll")
        rsp = os.path.join(out_dir, name + ".rsp")
        lines = ["-nologo", "-nostdlib", "-t:library", "-langversion:9", "-warn:4", "-nowarn:0649", f'-out:"{output}"']
        if args.define:
            lines.append("-define:" + ";".join(args.define))
        lines += [f'-r:"{r}"' for r in refs] + [f'"{s}"' for s in sources]
        with open(rsp, "w", encoding="utf-8") as f:
            f.write("\n".join(lines))

        env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en", VSLANG="1033")
        result = subprocess.run([dotnet, csc[0], f"@{rsp}", "-preferreduilang:en-US"], capture_output=True,
                                text=True, encoding="utf-8", errors="replace", env=env)
        messages = [l for l in (result.stdout + result.stderr).splitlines() if l.strip()]
        ok = result.returncode == 0
        print(f"{'OK' if ok else 'FAILED'}  {name} ({len(sources)} files)")
        for line in messages:
            print("    " + line)
        if ok:
            built[name] = output
        else:
            failed = True
            break

    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
