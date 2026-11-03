#!/usr/bin/env python3
"""Prepare an isolated Unity project for the takedown regression harness.

Uses the real combat scripts, ScoreSystem, controllers and animation assets.
PlayerHealth is real; health-bar, menu, and floating-text UI dependencies are stand-ins.
The open game project and its editor settings are not changed.
"""

import json
import re
import shlex
import shutil
from pathlib import Path


def prepare():
    source_root = Path(__file__).resolve().parent.parent
    project = Path("/private/tmp/lt-ahmed-takedown-validation")
    for directory in ("Assets/Editor", "Assets/Scripts", "Assets/Plugins", "Packages", "ProjectSettings"):
        (project / directory).mkdir(parents=True, exist_ok=True)

    shutil.copy2(source_root / "ProjectSettings/ProjectVersion.txt", project / "ProjectSettings/ProjectVersion.txt")
    modules = ("ai", "animation", "audio", "physics", "particlesystem", "ui", "imgui", "uielements")
    manifest = {"dependencies": {f"com.unity.modules.{module}": "1.0.0" for module in modules}}
    (project / "Packages/manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")

    scripts = ("PlayerScript", "PlayerHealth", "NPCcontroller", "RampageAbility", "Weapon", "Die", "Waypoint", "TriggerSound", "ScoreSystem", "MissionObjective")
    for name in scripts:
        shutil.copy2(source_root / f"Assets/Scripts/{name}.cs", project / f"Assets/Scripts/{name}.cs")
    for name in ("Sound", "Sounds", "IHear"):
        shutil.copy2(source_root / f"Assets/GamePlay/AI Hearing/{name}.cs", project / f"Assets/Scripts/{name}.cs")
    for name in ("Unity.TextMeshPro.dll", "UnityEngine.UI.dll"):
        source = source_root / "Library/ScriptAssemblies" / name
        if not source.is_file():
            raise SystemExit(f"Open the game in Unity once to generate {source}")
        shutil.copy2(source, project / "Assets/Plugins" / name)

    (project / "Assets/Scripts/GameManager.cs").write_text(
        "using UnityEngine; public class GameManager : MonoBehaviour { public GameObject topContainer, minimapCanvas; }\n"
    )
    (project / "Assets/Scripts/TutorialManager.cs").write_text(
        "using UnityEngine; public class TutorialManager : MonoBehaviour { public bool isTutorialEnded; }\n"
    )
    (project / "Assets/Scripts/QuantityBhv.cs").write_text(
        "using UnityEngine; namespace Minimalist.Bar.Quantity { public class QuantityBhv : MonoBehaviour { public float Amount = 100; } }\n"
    )
    (project / "Assets/Scripts/TextDamageStub.cs").write_text(
        "using UnityEngine; namespace Guirao.UltimateTextDamage { "
        "public class UltimateTextDamageManager : MonoBehaviour { "
        "public void Add(string text, Transform target, string key) {} } }\n"
    )

    guid_paths = {}
    for meta in (source_root / "Assets").rglob("*.meta"):
        match = re.search(r"^guid: ([a-f0-9]+)$", meta.read_text(errors="replace"), re.MULTILINE)
        if match:
            guid_paths[match[1]] = Path(str(meta)[:-5])

    pending = [source_root / f"Assets/Animation/{role}Anim.controller" for role in ("player", "enemy")]
    copied = set()
    while pending:
        source = pending.pop()
        if source in copied:
            continue
        copied.add(source)
        destination = project / source.relative_to(source_root)
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, destination)
        shutil.copy2(str(source) + ".meta", str(destination) + ".meta")
        references = Path(str(source) + ".meta").read_text(errors="replace")
        if source.suffix in (".controller", ".anim"):
            references += "\n" + source.read_text()
        for guid in re.findall(r"guid: ([a-f0-9]+)", references):
            dependency = guid_paths.get(guid)
            if dependency is not None and dependency != source:
                pending.append(dependency)

    shutil.copy2(source_root / "Tools/TakedownValidation.cs", project / "Assets/Editor/TakedownValidation.cs")
    version = re.search(r"m_EditorVersion: (\S+)", (source_root / "ProjectSettings/ProjectVersion.txt").read_text())[1]
    unity = f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/MacOS/Unity"
    command = [unity, "-batchmode", "-nographics", "-projectPath", str(project),
               "-executeMethod", "TakedownValidation.Run", "-logFile", "/private/tmp/lt-ahmed-takedown-validation.log"]
    print(f"Prepared {project} with {len(copied)} animation assets.")
    print("Run the following command while this isolated project is closed:")
    print(shlex.join(command))
    print("Result: /private/tmp/lt-ahmed-takedown-result.txt")


if __name__ == "__main__":
    prepare()
