#!/usr/bin/env python3
"""Prepare the real six-player/insurgent paired-animation regression fixture."""
from pathlib import Path
import re
import shutil
import prepare_takedown_validation

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-takedown-validation')
prepare_takedown_validation.prepare()
for name in ('SpringBoneRig', 'SpringBoneProfile'):
    source = ROOT / f'Assets/Scripts/{name}.cs'
    destination = PROJECT / f'Assets/Scripts/{name}.cs'
    for suffix in ('', '.meta'): shutil.copy2(str(source) + suffix, str(destination) + suffix)
guid_paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match: guid_paths[match[1]] = Path(str(meta)[:-5])
pending = list((ROOT / 'Assets/Prefabs/PlayableCharacters').glob('*.prefab'))
pending += [ROOT / 'Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx',
            ROOT / 'Assets/Resources/PairedTakedownAlignment.asset']
copied = set()
while pending:
    path = pending.pop()
    if path in copied or not path.is_file() or path.suffix == '.cs': continue
    copied.add(path)
    dest = PROJECT / path.relative_to(ROOT)
    dest.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'): shutil.copy2(str(path) + suffix, str(dest) + suffix)
    text = Path(str(path) + '.meta').read_text()
    if path.suffix in ('.prefab', '.controller', '.mat', '.asset', '.anim'): text += '\n' + path.read_text()
    pending.extend(guid_paths[g] for g in re.findall(r'guid: (\w+)', text) if g in guid_paths)
for path in ['Assets/Editor/PairedTakedownAlignmentSetup.cs', 'Tools/PlayerGroundingValidation.cs']:
    destination = PROJECT / ('Assets/Editor/PlayerGroundingValidation.cs' if path.startswith('Tools/') else path)
    shutil.copy2(ROOT / path, destination)
print('Prepared 48 real rig/pair combinations. Run TakedownValidation.RunRosterAlignmentRegression.')
