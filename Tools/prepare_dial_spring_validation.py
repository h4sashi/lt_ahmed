#!/usr/bin/env python3
"""Prepare an isolated Unity fixture for DialSpringBoneValidation.Run.

Unity -batchmode -projectPath /private/tmp/lt-ahmed-dial-hair-validation
-executeMethod DialSpringBoneValidation.Run (the harness exits itself).
The fixture writes its prefab, Avatar settings, portrait, and Dial calibration.
Transfer only Dial's outputs after successful validation. With -nographics,
physics checks still run but portrait/preview rendering is skipped.
"""
import json
import re
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-dial-hair-validation')
for directory in ('Assets/Editor', 'Packages', 'ProjectSettings'):
    (PROJECT / directory).mkdir(parents=True, exist_ok=True)
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
modules = ('animation', 'audio', 'physics', 'imgui', 'imageconversion', 'jsonserialize')
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({
    'dependencies': {f'com.unity.modules.{name}': '1.0.0' for name in modules}
}, indent=2) + '\n')

paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.MULTILINE)
    if match:
        paths[match[1]] = Path(str(meta)[:-5])
pending = [ROOT / path for path in (
    'Assets/Prefabs/PlayableCharacters/Dial.prefab',
    'Assets/Sprites/PlayableCharacters/Dial.png',
    'Assets/Editor/DialSpringBoneSetup.cs', 'Assets/Editor/SpringBoneRigEditor.cs',
    'Assets/Scripts/SpringBoneRig.cs', 'Assets/Scripts/SpringBoneProfile.cs',
    'Assets/SecondaryMotion/Profiles/Locs.asset',
    'Assets/Editor/PairedTakedownAlignmentSetup.cs',
    'Assets/Scripts/PairedTakedownAlignment.cs', 'Assets/Scripts/PairedTakedown.cs',
    'Assets/Scripts/EnemyModelCatalog.cs')]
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
shutil.copy2(ROOT / 'Tools/DialSpringBoneValidation.cs', PROJECT / 'Assets/Editor/DialSpringBoneValidation.cs')
# Calibrate only Dial in the fixture; other Avatar assets are deliberately omitted.
# Keep the working asset intact when transferring results: merge only Dial entries.
calibration = Path('Assets/Resources/PairedTakedownAlignment.asset')
(PROJECT / calibration).parent.mkdir(parents=True, exist_ok=True)
for suffix in ('', '.meta'):
    shutil.copy2(Path(str(ROOT / calibration) + suffix), Path(str(PROJECT / calibration) + suffix))
print(f'Prepared {len(seen)} source assets in {PROJECT}')
print('Result: /private/tmp/lt-ahmed-dial-hair-result.txt')
