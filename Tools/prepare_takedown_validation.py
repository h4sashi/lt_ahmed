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
    # Other validation suites share this directory. Combat checks intentionally
    # instantiate the original root Animator; roster checks apply a catalog
    # explicitly. Do not inherit a menu fixture's automatic character selection.
    for suffix in ("", ".meta"):
        (project / ("Assets/Resources/PlayableCharacters.asset" + suffix)).unlink(missing_ok=True)

    shutil.copy2(source_root / "ProjectSettings/ProjectVersion.txt", project / "ProjectSettings/ProjectVersion.txt")
    shutil.copy2(source_root / "ProjectSettings/TagManager.asset", project / "ProjectSettings/TagManager.asset")
    modules = ("ai", "animation", "audio", "director", "physics", "particlesystem", "ui", "imgui", "uielements")
    manifest = {"dependencies": {f"com.unity.modules.{module}": "1.0.0" for module in modules}}
    (project / "Packages/manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")

    scripts = ("EnemyModelCatalog", "EnemyModelReplacement", "StoneThrow", "StoneThrowButton", "StoneFlight", "PairedTakedownAlignment", "TakedownContact", "CharacterVisualScale", "CharacterActivator", "HandWeaponGrip", "HandWeaponGripCatalog", "PlayerFootPlacement", "PlayableCharacterCatalog", "WeaponActivator", "CharacterSelector", "WeaponSelector", "CurrencyManager", "PlayerScript", "PlayerAnimationEvents", "BodyCarry", "BodyCollision", "BodyHidingSpot", "PlayerJoystick", "PlayerCameraOrbit", "CameraZoom", "PauseScript", "PairedTakedown", "TakedownCamera", "TakedownCameraPlacement", "TakedownSilhouettes", "TakedownUI", "TriggerEvent", "PlayerHealth", "NPCcontroller", "GuardAlertCoordinator", "GuardAlertPresentation", "GuardIncident", "RampageAbility", "Weapon", "Die", "Waypoint", "TriggerSound", "ScoreSystem", "MissionObjective", "ObjectivePresentation")
    for name in scripts:
        for suffix in (".cs", ".cs.meta"):
            shutil.copy2(source_root / f"Assets/Scripts/{name}{suffix}", project / f"Assets/Scripts/{name}{suffix}")
    # Compile the actual loadout/ownership adapters without starting network economy.
    for relative in ("Economy/EconomyClient", "Economy/EconomySettings", "Economy/GameShop",
                     "Economy/EquipmentLoadout", "Economy/TakedownLoadout", "Economy/TakedownFanLayout",
                     "Progression/CampaignSaveData", "Progression/CampaignSaveStore"):
        for suffix in (".cs", ".cs.meta"):
            origin = source_root / ("Assets/Scripts/" + relative + suffix)
            target = project / ("Assets/Scripts/" + relative + suffix)
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(origin, target)
    manifest["dependencies"]["com.unity.modules.unitywebrequest"] = "1.0.0"
    (project / "Packages/manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    # Combat checks drive pause through PlayerScript directly. The menu's scene
    # navigation, blur and campaign presentation are outside this fixture.
    for suffix in (".cs", ".cs.meta"):
        (project / f"Assets/Scripts/PauseScript{suffix}").unlink(missing_ok=True)
    for source in (source_root / "Assets/LtAhmedControlsUI/Runtime").glob("*.cs"):
        destination = project / source.relative_to(source_root)
        destination.parent.mkdir(parents=True, exist_ok=True)
        for suffix in ("", ".meta"):
            shutil.copy2(str(source) + suffix, str(destination) + suffix)
    for source in (source_root / "Assets/ZDomain/Ultimate Joystick/Scripts").glob("*.cs"):
        for suffix in ("", ".meta"):
            shutil.copy2(str(source) + suffix, str(project / "Assets/Scripts" / source.name) + suffix)
    for source in (source_root / "Assets/LtAhmedSettingsUI/Runtime").glob("*.cs"):
        destination = project / source.relative_to(source_root)
        destination.parent.mkdir(parents=True, exist_ok=True)
        for suffix in ("", ".meta"):
            shutil.copy2(str(source) + suffix, str(destination) + suffix)
    for suffix in (".cs", ".cs.meta"):
        shutil.copy2(source_root / f"Assets/Scripts/UICanvasScaling{suffix}", project / f"Assets/Scripts/UICanvasScaling{suffix}")
    source = source_root / "Assets/LtAhmedDailyRewardsUI/Runtime/DailyRewardsService.cs"
    for suffix in ("", ".meta"):
        shutil.copy2(str(source) + suffix, str(project / "Assets/Scripts/DailyRewardsService.cs") + suffix)
    for source in (source_root / "Library/ScriptAssemblies/PlayFab.dll",
                   next((source_root / "Library/PackageCache").glob("com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll"))):
        shutil.copy2(source, project / "Assets/Plugins" / source.name)
    (project / "Assets/LtAhmedTakedownsUI/Runtime").mkdir(parents=True, exist_ok=True)
    for suffix in (".cs", ".cs.meta"):
        shutil.copy2(source_root / f"Assets/LtAhmedTakedownsUI/Runtime/TakedownShopCatalog{suffix}",
                     project / f"Assets/LtAhmedTakedownsUI/Runtime/TakedownShopCatalog{suffix}")
    for name in ("Sound", "Sounds", "IHear"):
        shutil.copy2(source_root / f"Assets/GamePlay/AI Hearing/{name}.cs", project / f"Assets/Scripts/{name}.cs")
    for name in ("Unity.TextMeshPro.dll", "UnityEngine.UI.dll"):
        source = source_root / "Library/ScriptAssemblies" / name
        if not source.is_file():
            raise SystemExit(f"Open the game in Unity once to generate {source}")
        shutil.copy2(source, project / "Assets/Plugins" / name)

    # Use the real URP runtime types for silhouette feature/lifecycle checks.
    # No render pipeline is activated across frames in this headless fixture.
    assemblies = source_root / "Library/ScriptAssemblies"
    for pattern in ("Unity.RenderPipeline*.dll", "Unity.Rendering.*.dll", "Unity.VisualEffectGraph.Runtime.dll", "Unity.Timeline.dll", "Unity.Burst.dll", "Unity.Collections.dll", "Unity.Mathematics.dll"):
        for source in assemblies.glob(pattern):
            if ".Editor" not in source.name:
                shutil.copy2(source, project / "Assets/Plugins" / source.name)
    for name in ("Unity.Burst.Unsafe.dll", "Unity.Collections.LowLevel.ILSupport.dll"):
        candidates = list((source_root / "Library/PackageCache").rglob(name))
        if len(candidates) != 1:
            raise SystemExit(f"Expected one cached dependency: {name}")
        shutil.copy2(candidates[0], project / "Assets/Plugins" / name)

    # Compile the project's exact Cinemachine sources without optional rendering
    # integrations; the fixture only exercises camera positioning and blending.
    candidates = list((source_root / "Library/PackageCache").glob("com.unity.cinemachine@*/Runtime"))
    if len(candidates) != 1:
        raise SystemExit("Expected one cached Cinemachine package; open the game in Unity to resolve it.")
    camera_runtime = project / "Assets/Plugins/CinemachineRuntime"
    shutil.copytree(candidates[0], camera_runtime, dirs_exist_ok=True)
    assembly = camera_runtime / "com.unity.cinemachine.asmdef"
    definition = json.loads(assembly.read_text())
    definition["references"] = []
    assembly.write_text(json.dumps(definition, indent=2) + "\n")
    for name in ("Cinemachine.dll",):
        for suffix in ("", ".meta"):
            (project / "Assets/Plugins" / (name + suffix)).unlink(missing_ok=True)

    (project / "Assets/Scripts/GameManager.cs").write_text(
        "using UnityEngine; using UnityEngine.SceneManagement; public class GameManager : MonoBehaviour { "
        "public GameObject topContainer, minimapCanvas; public bool MissionEnded => false; "
        "public static GameManager ForScene(Scene scene) => null; "
        "public static bool CanProgressInScene(Scene scene) => true; "
        "public void TryFailMission(string reason, string[] details, float delay) {} }\n"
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
    pending.extend(source_root / f"Assets/Resources/CarryBody{role}.controller" for role in ("Player", "Enemy"))
    pending.append(source_root / "Assets/PolygonMilitary/Models/Characters.fbx")
    office = source_root / "Assets/Scenes/PAPER TRAIL PROTOCOL/NavMesh-Office.asset"
    if not office.exists():
        office = source_root / "Assets/Scenes/PAPER TRAIL PROTOCOL 1/NavMesh-Office.asset"
    pending.append(office)
    fixture_path = source_root / "Tools/Fixtures/AorticArsenalCamera.json"
    fixture = json.loads(fixture_path.read_text())
    (project / "Assets/Fixtures").mkdir(exist_ok=True)
    shutil.copy2(fixture_path, project / "Assets/Fixtures/AorticArsenal.json")
    pending.extend(source_root / path for path in sorted({shape["mesh"] for shape in fixture["colliders"]
                                                        if shape["mesh"].startswith("Assets/")}))
    pending.append(source_root / "Assets/Scenes/AORTIC ARSENAL/NavMesh-Environment.asset")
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

    legacy_office = project / "Assets/Scenes/PAPER TRAIL PROTOCOL/NavMesh-Office.asset"
    if office.relative_to(source_root) != legacy_office.relative_to(project):
        legacy_office.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(office, legacy_office)

    shutil.copy2(source_root / "Tools/TakedownValidation.cs", project / "Assets/Editor/TakedownValidation.cs")
    shutil.copy2(source_root / "Tools/AorticCameraValidation.cs", project / "Assets/Editor/AorticCameraValidation.cs")
    shutil.copy2(source_root / "Assets/Editor/PairedTakedownSetupEditor.cs", project / "Assets/Editor/PairedTakedownSetupEditor.cs")
    shutil.copy2(source_root / "Assets/Editor/PairedTakedownAlignmentSetup.cs", project / "Assets/Editor/PairedTakedownAlignmentSetup.cs")
    shutil.copy2(source_root / "Assets/Editor/PairedTakedownGraphUpgrade.cs", project / "Assets/Editor/PairedTakedownGraphUpgrade.cs")
    version = re.search(r"m_EditorVersion: (\S+)", (source_root / "ProjectSettings/ProjectVersion.txt").read_text())[1]
    unity = f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/MacOS/Unity"
    command = [unity, "-batchmode", "-nographics", "-projectPath", str(project),
               "-executeMethod", "TakedownValidation.Run", "-logFile", "/private/tmp/lt-ahmed-takedown-validation.log"]
    print(f"Prepared {project} with {len(copied)} animation and collision assets.")
    print("Run the following command while this isolated project is closed:")
    print(shlex.join(command))
    print("Result: /private/tmp/lt-ahmed-takedown-result.txt")
    scene_command = command.copy()
    scene_command[scene_command.index("TakedownValidation.Run")] = "AorticCameraValidation.Run"
    scene_command[-1] = "/private/tmp/lt-ahmed-aortic-camera.log"
    print("Actual AORTIC ARSENAL collider regression:")
    print(shlex.join(scene_command))
    print("Result: /private/tmp/lt-ahmed-aortic-camera-result.txt")


if __name__ == "__main__":
    prepare()
