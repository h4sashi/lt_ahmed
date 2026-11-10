#!/usr/bin/env python3
"""Import the repaired camera serialization and per-scene prerequisites into the combat fixture."""
import json
from pathlib import Path
import re
import shutil
import prepare_radial_validation
from repair_takedown_setup import PREFAB, SHOT_TRANSFORM, CAMERA, audit_scene, render, body
from sync_gameplay_ui import ROOT, Scene, PLAYER, field, reference, set_field, remap, MOD

project = Path('/private/tmp/lt-ahmed-takedown-validation')
dest = project / 'Assets/Fixtures/TakedownSetup'
dest.mkdir(parents=True, exist_ok=True)
for name in ('PlayerScript', 'TakedownCamera', 'PlayerCameraOrbit'):
    shutil.copy2(ROOT / f'Assets/Scripts/{name}.cs.meta', project / f'Assets/Scripts/{name}.cs.meta')
shutil.copy2(ROOT / 'Tools/TakedownSetupValidation.cs', project / 'Assets/Editor/TakedownSetupValidation.cs')
prefab = Scene(PREFAB)
pid = prefab.one_script(PLAYER)
camera = prefab.one_script(CAMERA)
go = reference(prefab.blocks[pid][2], 'm_GameObject')
root = prefab.go_transform[go]
virtual = reference(prefab.blocks[camera][2], 'virtualCamera')
child_go = reference(prefab.blocks[virtual][2], 'm_GameObject')
child_transform = prefab.go_transform[child_go]
core = {go, root, pid, camera, virtual, child_go, child_transform}
core.update(c for c in prefab.components[go] if prefab.blocks[c][0] in ('95', '195', '136'))

def extract(include_actor):
    ids = core if include_actor else {go, root, camera, virtual, child_go, child_transform}
    blocks = {k: prefab.blocks[k] for k in ids}
    body(blocks, go, set_field(blocks[go][2], 'm_Component', '\n' + ''.join(
        f'  - component: {{fileID: {c}}}\n' for c in prefab.components[go] if c in ids).rstrip('\n')))
    body(blocks, go, set_field(blocks[go][2], 'm_IsActive', '0'))
    body(blocks, go, set_field(blocks[go][2], 'm_TagString', 'Untagged'))
    body(blocks, root, set_field(blocks[root][2], 'm_Children', '\n  - {fileID: ' + child_transform + '}'))
    for k in blocks:
        body(blocks, k, remap(blocks[k][2], {i: '0' for i in prefab.blocks if i not in ids}))
    if include_actor:
        for name in ('clickEffect', 'linePrefab', 'deathTrailMaterial', 'stabSfx'):
            body(blocks, pid, set_field(blocks[pid][2], name, '{fileID: 0}'))
        animator = next(c for c in prefab.components[go] if prefab.blocks[c][0] == '95')
        body(blocks, animator, set_field(blocks[animator][2], 'm_Avatar', '{fileID: 0}'))
    # Keep the root actor transform neutral; the test supplies the real animated rig.
    body(blocks, root, set_field(blocks[root][2], 'm_LocalPosition', '{x: 0, y: 0, z: 0}'))
    body(blocks, root, set_field(blocks[root][2], 'm_LocalRotation', '{x: 0, y: 0, z: 0, w: 1}'))
    body(blocks, root, set_field(blocks[root][2], 'm_LocalScale', '{x: 1, y: 1, z: 1}'))
    return render(prefab, blocks)

(dest / 'SerializedPlayer.prefab').write_text(extract(True))
(dest / 'CameraRig.prefab').write_text(extract(False))
enemy = Scene(ROOT / 'Assets/Prefabs/Terrorist.prefab')
npc = enemy.one_script('74efb3079a38648ddbbf8b9ab053da22')
enemy_go = reference(enemy.blocks[npc][2], 'm_GameObject')
enemy_animator = next(c for c in enemy.components[enemy_go] if enemy.blocks[c][0] == '95')
controller = field(enemy.blocks[enemy_animator][2], 'm_Controller')
enemy_guid = re.search(r'guid: (\w+)', (ROOT / 'Assets/Prefabs/Terrorist.prefab.meta').read_text())[1]
profiles, enemy_instances = [], 0
for path in sorted((ROOT / 'Assets/Scenes').glob('*.unity')):
    scene = Scene(path)
    if not scene.scripts(PLAYER):
        continue
    profiles.append(audit_scene(scene, prefab))
    for _, (ty, _, text) in scene.blocks.items():
        if ty != '1001' or not re.search(r'm_SourcePrefab: .*guid: ' + enemy_guid, text):
            continue
        for mod in MOD.findall(text):
            if 'propertyPath: m_Controller\n' in mod and f'fileID: {enemy_animator},' in mod:
                assert 'objectReference: ' + controller in mod, (path.name, 'Different victim controller')
        enemy_instances += 1
    for k in scene.scripts('74efb3079a38648ddbbf8b9ab053da22'):
        t = scene.blocks[k][2]
        if reference(t, 'm_PrefabInstance') == '0':
            entity = reference(t, 'm_GameObject')
            anim = next(c for c in scene.components[entity] if scene.blocks[c][0] == '95')
            assert field(scene.blocks[anim][2], 'm_Controller') == controller
            assert any(scene.blocks[c][0] == '195' for c in scene.components[entity])
            enemy_instances += 1
manifest = {'profiles': profiles, 'enemy_instances': enemy_instances}
(dest / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
print(f'Prepared authored camera rig, serialized Player binding, {len(profiles)} scene contracts, and {enemy_instances} enemy contracts.')
