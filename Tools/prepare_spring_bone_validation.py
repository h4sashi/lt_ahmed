#!/usr/bin/env python3
"""Build a small native Unity fixture; never opens or writes the working scenes.

Run Unity with -projectPath /private/tmp/lt-ahmed-spring-validation
-executeMethod SpringBoneValidation.Run (omit -quit; the harness exits itself).
Generated prefab output is kept in this fixture until explicitly copied back.
"""
import json
import re
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-spring-validation')
for directory in ('Assets/Editor', 'Assets/Scripts', 'Packages', 'ProjectSettings'):
    (PROJECT / directory).mkdir(parents=True, exist_ok=True)
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
modules = ('animation', 'audio', 'physics', 'imgui', 'jsonserialize', 'imageconversion')
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({
    'dependencies': {f'com.unity.modules.{name}': '1.0.0' for name in modules}
}, indent=2) + '\n')

paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.MULTILINE)
    if match:
        paths[match[1]] = Path(str(meta)[:-5])
pending = [ROOT / path for path in (
    'Assets/Scripts/SpringBoneRig.cs', 'Assets/Scripts/SpringBoneProfile.cs',
    'Assets/Editor/SpringBoneRigEditor.cs', 'Assets/Editor/AhmedSpringBoneSetup.cs',
    'Assets/Editor/PairedTakedownAlignmentSetup.cs', 'Assets/Scripts/PairedTakedownAlignment.cs',
    'Assets/Scripts/PairedTakedown.cs', 'Assets/Scripts/EnemyModelCatalog.cs',
    'Assets/Prefabs/PlayableCharacters/Ahmed.prefab',
    'Assets/Animation/playerAnim.controller', 'Assets/Materials/PlayableCharacters/Ahmed.mat')]
pending.extend((ROOT / 'Assets/SecondaryMotion/Profiles').glob('*.asset'))
seen = set()
while pending:
    source = pending.pop()
    if source in seen or not source.is_file():
        continue
    seen.add(source)
    dest = PROJECT / source.relative_to(ROOT)
    dest.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'):
        meta_source = Path(str(source) + suffix)
        if meta_source.exists():
            shutil.copy2(meta_source, Path(str(dest) + suffix))
    if source.suffix in ('.prefab', '.asset', '.controller', '.mat', '.overrideController', '.anim'):
        pending.extend(paths[guid] for guid in re.findall(r'guid: (\w+)', source.read_text()) if guid in paths)
# The material's package shader is replaced only inside the fixture for headless tests.
shutil.copy2(ROOT / 'Tools/SpringBoneValidation.cs', PROJECT / 'Assets/Editor/SpringBoneValidation.cs')
print(f'Prepared {len(seen)} source assets in {PROJECT}')
