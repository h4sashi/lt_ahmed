#!/usr/bin/env python3
"""Prepare real roster meshes and clips in the disposable combat project."""
from pathlib import Path
import re
import shutil
import prepare_body_carry_validation

root = Path(__file__).resolve().parent.parent
project = Path('/private/tmp/lt-ahmed-takedown-validation')
for name in ('SpringBoneRig', 'SpringBoneProfile'):
    for suffix in ('.cs', '.cs.meta'):
        path = Path(f'Assets/Scripts/{name}{suffix}')
        shutil.copy2(root / path, project / path)
for path, destination in (
    ('Assets/Editor/CharacterScaleSetup.cs', 'Assets/Editor/CharacterScaleSetup.cs'),
    ('Tools/CharacterScaleValidation.cs', 'Assets/Editor/CharacterScaleValidation.cs'),
):
    shutil.copy2(root / path, project / destination)

guid_paths = {}
for meta in (root / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match:
        guid_paths[match[1]] = Path(str(meta)[:-5])
pending = list((root / 'Assets/Prefabs/EnemyModels').glob('*.prefab'))
pending.extend(root / path for path in (
    'Assets/Resources/PairedTakedownAlignment.asset',
    'Assets/StealthFinishers_Knife_and_Hand/AnimationController/AC_Standing_Idle.controller',
))
copied = set()
while pending:
    path = pending.pop()
    if path in copied or not path.is_file() or path.suffix == '.cs':
        continue
    copied.add(path)
    destination = project / path.relative_to(root)
    destination.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'):
        shutil.copy2(str(path) + suffix, str(destination) + suffix)
    references = Path(str(path) + '.meta').read_text(errors='replace')
    if path.suffix in ('.prefab', '.mat', '.controller', '.anim', '.asset'):
        references += '\n' + path.read_text(errors='replace')
    pending.extend(guid_paths[guid] for guid in re.findall(r'guid: (\w+)', references) if guid in guid_paths)

print('Run -executeMethod CharacterScaleValidation.NormalizeAndValidate for prefab, gameplay and menu sizes.')
print('Run -executeMethod CharacterScaleValidation.ValidateOnly to check the shipped prefabs without rewriting them.')
print('Run -executeMethod CharacterScaleValidation.ValidateContacts for all 11 players × 3 enemies × 8 pairs.')
print('Run -executeMethod CharacterScaleValidation.RunGameplay for 48 kill/pickup/drop sequences with Ahmed and Papyrus.')
print('Run -executeMethod CharacterScaleValidation.RenderContacts without -nographics for native pose previews.')
