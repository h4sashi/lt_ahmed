#!/usr/bin/env python3
"""Prepare the real combat fixture and extract each uppercase level's migrated HUD."""
import json
from pathlib import Path
import re
import shutil
import prepare_player_controls_validation  # Prepares actual runtime/animation dependencies.
from sync_gameplay_ui import ROOT, Scene, MISSION, field, set_field, remap

project = Path('/private/tmp/lt-ahmed-takedown-validation')
fixtures = project / 'Assets/Fixtures/GameplayUI'
fixtures.mkdir(parents=True, exist_ok=True)
shutil.copy2(ROOT / 'Tools/GameplayUiRolloutValidation.cs', project / 'Assets/Editor/GameplayUiRolloutValidation.cs')
for name in ('PlayerJoystick', 'PlayerCameraOrbit', 'CameraZoom', 'ObjectivePresentation'):
    for suffix in ('.cs', '.cs.meta'):
        shutil.copy2(ROOT / f'Assets/Scripts/{name}{suffix}', project / f'Assets/Scripts/{name}{suffix}')

guid_paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match:
        guid_paths[match[1]] = Path(str(meta)[:-5])
pending, manifest = [], []

def scalar(value):
    if value.startswith("'"):
        return value[1:-1].replace("''", "'")
    if value.startswith('"'):
        return json.loads(value)
    return re.sub(r'\s*\n\s*', ' ', value)

for path in sorted((ROOT / 'Assets/Scenes').glob('*.unity')):
    if not path.stem.isupper():
        continue
    scene = Scene(path)
    ids = scene.ui_ids()
    wrapper_go, wrapper_transform = '909090909090909001', '909090909090909002'
    assert wrapper_go not in ids and wrapper_transform not in ids
    wrapper = f'''--- !u!1 &{wrapper_go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {wrapper_transform}}}
  m_Layer: 0
  m_Name: Gameplay UI Fixture
  m_TagString: Untagged
  m_IsActive: 0
--- !u!4 &{wrapper_transform}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {wrapper_go}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_Children:
'''
    wrapper += ''.join(f'  - {{fileID: {k}}}\n' for k in scene.roots())
    wrapper += '  m_Father: {fileID: 0}\n'
    redirects = {k: '0' for k in scene.blocks if k not in ids}
    content = scene.prefix + wrapper
    for k in sorted(ids, key=int):
        ty, suffix, text = scene.blocks[k]
        text = remap(text, redirects)
        if k in scene.roots():
            text = set_field(text, 'm_Father', '{fileID: ' + wrapper_transform + '}')
        content += f'--- !u!{ty} &{k}{suffix}\n{text}'
    destination = fixtures / (path.stem + '.prefab')
    destination.write_text(content)
    pending.extend(re.findall(r'guid: (\w+)', content))
    objectives = [scalar(field(scene.blocks[k][2], 'Objectives')) for k in scene.scripts(MISSION)]
    objectives.sort(key=lambda text: '1/' not in text)
    manifest.append({'name': path.stem, 'prefab': str(destination.relative_to(project)), 'objectives': objectives})

copied = set()
while pending:
    source = guid_paths.get(pending.pop())
    if source is None or source in copied or source.suffix == '.cs':
        continue
    copied.add(source)
    dest = project / source.relative_to(ROOT)
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, dest)
    shutil.copy2(str(source) + '.meta', str(dest) + '.meta')
    if source.suffix in ('.asset', '.mat', '.shader', '.renderTexture'):
        pending.extend(re.findall(r'guid: (\w+)', source.read_text(errors='replace')))
    if source.suffix == '.shader':
        for include in source.parent.glob('*.cginc*'):
            shutil.copy2(include, dest.parent / include.name)
(fixtures / 'manifest.json').write_text(json.dumps({'scenes': manifest}, indent=2))
print(f'Prepared {len(manifest)} actual scene HUDs with {len(copied)} visual dependencies.')
