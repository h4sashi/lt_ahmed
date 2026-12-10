#!/usr/bin/env python3
"""Prepare the isolated real-animation carry, combat, joystick and HUD fixture."""
from pathlib import Path
import re
import shutil
import prepare_radial_validation

source = Path(__file__).resolve().parent
project = Path('/private/tmp/lt-ahmed-takedown-validation')
shutil.copy2(source / 'BodyCarryValidation.cs', project / 'Assets/Editor/BodyCarryValidation.cs')
root = source.parent
shutil.copy2(root / 'Assets/Editor/BodyCarrySetup.cs', project / 'Assets/Editor/BodyCarrySetup.cs')
# Resolve the real roster and insurgent model dependencies for RunRoster, including
# avatar sources, materials and textures. Never copy gameplay scenes or settings.
guid_paths = {}
for meta in (root / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match:
        guid_paths[match[1]] = Path(str(meta)[:-5])
pending = list((root / 'Assets/Prefabs/PlayableCharacters').glob('*.prefab'))
pending.append(root / 'Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx')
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
print('Run Unity on this fixture with -executeMethod BodyCarryValidation.Run')
print('Run -executeMethod BodyCarryValidation.RunAll for integration, full roster, and collision checks.')
print('Run -executeMethod BodyCarryValidation.RunCollision for corpse collision and pickup checks.')
print('Run -executeMethod BodyCarryValidation.RunCamera for cinematic carry-camera integration checks.')
print('Run -executeMethod BodyCarryValidation.RunRoster for all eleven playable models and the insurgent rig.')
print('Omit -nographics to save Kairo and Ahmed carry previews in /private/tmp/lt-ahmed-carry-*.png.')
print('Result: /private/tmp/lt-ahmed-carry-result.txt')
