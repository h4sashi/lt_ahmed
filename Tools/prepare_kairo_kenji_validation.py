#!/usr/bin/env python3
"""Prepare an isolated Unity fixture for KairoKenjiReplacementValidation.Run.

Unity -batchmode -projectPath /private/tmp/lt-ahmed-kairo-kenji-validation
-executeMethod KairoKenjiReplacementValidation.Run (the harness exits itself).
The fixture writes both prefabs, Avatar settings, portraits, and calibration.
Transfer only these two characters' outputs after successful validation. With -nographics,
physics checks still run but portrait/preview rendering is skipped.
"""
import json
import re
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-kairo-kenji-validation')
for directory in ('Assets/Editor', 'Packages', 'ProjectSettings'):
    (PROJECT / directory).mkdir(parents=True, exist_ok=True)
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
modules = ('animation', 'audio', 'physics', 'imgui', 'imageconversion', 'jsonserialize', 'ai')
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({
    'dependencies': {f'com.unity.modules.{name}': '1.0.0' for name in modules}
}, indent=2) + '\n')

paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.MULTILINE)
    if match:
        paths[match[1]] = Path(str(meta)[:-5])
pending = [ROOT / path for path in (
    'Assets/Prefabs/PlayableCharacters/Kairo.prefab',
    'Assets/Prefabs/PlayableCharacters/Kenji.prefab',
    'Assets/Sprites/PlayableCharacters/Kairo.png',
    'Assets/Sprites/PlayableCharacters/Kenji.png',
    'Assets/Editor/KairoKenjiHairSetup.cs', 'Assets/Editor/SpringBoneRigEditor.cs',
    'Assets/Scripts/SpringBoneRig.cs', 'Assets/Scripts/SpringBoneProfile.cs',
    'Assets/SecondaryMotion/Profiles/Locs.asset',
    'Assets/Editor/PairedTakedownAlignmentSetup.cs',
    'Assets/Scripts/PairedTakedownAlignment.cs', 'Assets/Scripts/PairedTakedown.cs',
    'Assets/Scripts/EnemyModelCatalog.cs')]
pending.extend(ROOT / path for path in (
    'Assets/Scripts/CharacterActivator.cs', 'Assets/Scripts/HandWeaponGrip.cs', 'Assets/Scripts/HandWeaponGripCatalog.cs', 'Assets/Scripts/PlayerFootPlacement.cs',
    'Assets/Scripts/PlayableCharacterCatalog.cs'))
seen = set()
while pending:
    source = pending.pop()
    if source in seen or not source.is_file():
        continue
    seen.add(source)
    dest = PROJECT / source.relative_to(ROOT)
    dest.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'):
        item = Path(str(source) + suffix)
        if item.exists():
            shutil.copy2(item, Path(str(dest) + suffix))
    if source.suffix in ('.prefab', '.asset', '.controller', '.mat', '.anim', '.overrideController'):
        pending.extend(paths[guid] for guid in re.findall(r'guid: (\w+)', source.read_text()) if guid in paths)
shutil.copy2(ROOT / 'Tools/KairoKenjiReplacementValidation.cs', PROJECT / 'Assets/Editor/KairoKenjiReplacementValidation.cs')
# Exercise the real visual/equipment activation code without unrelated mission scripts.
stubs = PROJECT / 'Assets/Scripts/PlayerScript.cs'
stubs.parent.mkdir(parents=True, exist_ok=True)
stubs.write_text('''using UnityEngine;
public sealed class PlayerScript : MonoBehaviour {
    Animator actor;
    public Animator CharacterAnimator => actor != null ? actor : GetComponent<Animator>();
    public bool IsAttacking => false;
    public void SetCharacterAnimator(Animator value) { actor = value; }
}
[System.Serializable] public class Character {
    public GameObject character; public GameObject[] extraItems;
}
public class WeaponActivator : MonoBehaviour { public WeaponDetails[] weapons; }
[System.Serializable] public class WeaponDetails { public GameObject weapon; }
''')
# Calibrate only Kairo and Kenji in the fixture; other Avatar assets are deliberately omitted.
# Keep the working asset intact when transferring results: merge only Kairo and Kenji entries.
calibration = Path('Assets/Resources/PairedTakedownAlignment.asset')
(PROJECT / calibration).parent.mkdir(parents=True, exist_ok=True)
for suffix in ('', '.meta'):
    shutil.copy2(Path(str(ROOT / calibration) + suffix), Path(str(PROJECT / calibration) + suffix))
print(f'Prepared {len(seen)} source assets in {PROJECT}')
print('Result: /private/tmp/lt-ahmed-kairo-kenji-result.txt')
