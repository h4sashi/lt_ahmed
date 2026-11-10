#!/usr/bin/env python3
"""Audit/repair authored takedown camera prerequisites in Assets/Scenes.

The shared Player owns a serialized, inactive Cinemachine shot. Existing added
scene cameras are promoted to inherited overrides instead of becoming duplicates.
No world transforms, mission wiring, UI or individual skill toggles are copied.
"""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile
from sync_gameplay_ui import ROOT, Scene, MOD, LOCAL, PLAYER, ORBIT, field, reference, set_field, remap, upsert_mod

PREFAB = ROOT / 'Assets/Prefabs/Player.prefab'
CAMERA = '8bc233139907488baa281390083dc5e2'
VCAM = '45e653bab7fb20e499bda25e1b646fea'
BRAIN = '72ece51f2901e7445ab60da3685d6b5f'
NPC = '74efb3079a38648ddbbf8b9ab053da22'
SHOT, SHOT_GO, SHOT_TRANSFORM, VIRTUAL = '1909002001', '1909002002', '1909002003', '1909002004'


def render(scene, blocks):
    added = sorted(set(blocks) - set(scene.blocks), key=int)
    order = []
    for k in scene.blocks:
        if scene.blocks[k][0] == '1660057539':
            order.extend(added)
            added = []
        if k in blocks:
            order.append(k)
    order.extend(added)
    return scene.prefix + ''.join(f'--- !u!{blocks[k][0]} &{k}{blocks[k][1]}\n{blocks[k][2]}' for k in order)


def body(blocks, k, text):
    ty, suffix, _ = blocks[k]
    blocks[k] = (ty, suffix, text)


def effective(scene, pid, name, prefab):
    text = scene.blocks[pid][2]
    corresponding = re.search(r'm_CorrespondingSourceObject: \{fileID: (-?\d+), guid: (\w+)', text)
    if not corresponding:
        return field(text, name)
    value = field(prefab.blocks[corresponding[1]][2], name)
    instance = scene.blocks[reference(text, 'm_PrefabInstance')][2]
    for mod in MOD.findall(instance):
        if re.search(r'- target: \{fileID: ' + re.escape(corresponding[1]) + ',', mod) and f'      propertyPath: {name}\n' in mod:
            obj = re.search(r'^      objectReference: (.*)$', mod, re.M)[1]
            value = obj if obj != '{fileID: 0}' else re.search(r'^      value: (.*)$', mod, re.M)[1]
    return value


def configure(scene, blocks, pid, name, value='', object_id='0'):
    text = blocks[pid][2]
    corresponding = re.search(r'm_CorrespondingSourceObject: \{fileID: (-?\d+), guid: (\w+)', text)
    if corresponding:
        instance = reference(text, 'm_PrefabInstance')
        body(blocks, instance, upsert_mod(blocks[instance][2], corresponding[1], corresponding[2], name, value, object_id))
    else:
        body(blocks, pid, set_field(text, name, '{fileID: ' + object_id + '}' if object_id != '0' else value))


def prepare_shared_camera(original):
    blocks = dict(original.blocks)
    pid = original.one_script(PLAYER)
    player_go = reference(blocks[pid][2], 'm_GameObject')
    player_transform = original.go_transform[player_go]
    if not original.scripts(CAMERA):
        # Preserve the project's already authored shot and virtual-camera format.
        example = Scene(ROOT / 'Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity')
        camera_body = example.blocks[example.one_script(CAMERA)][2]
        camera_body = set_field(camera_body, 'm_GameObject', '{fileID: ' + player_go + '}')
        camera_body = set_field(camera_body, 'virtualCamera', '{fileID: ' + VIRTUAL + '}')
        ghost = Scene(ROOT / 'Assets/Scenes/GHOSTS & GEARS.unity')
        mapping = {'1909001002': SHOT_GO, '1909001003': SHOT_TRANSFORM,
                   '1909001004': VIRTUAL, '1043804257028493606': player_transform}
        assert not {SHOT, SHOT_GO, SHOT_TRANSFORM, VIRTUAL}.intersection(blocks)
        blocks[SHOT] = ('114', '', camera_body)
        for old, new in (('1909001002', SHOT_GO), ('1909001003', SHOT_TRANSFORM), ('1909001004', VIRTUAL)):
            ty, suffix, text = ghost.blocks[old]
            blocks[new] = (ty, suffix, remap(text, mapping))
        go = blocks[player_go][2].replace('  m_Layer:', f'  - component: {{fileID: {SHOT}}}\n  m_Layer:', 1)
        body(blocks, player_go, go)
        transform = blocks[player_transform][2].replace('  m_Father:', f'  - {{fileID: {SHOT_TRANSFORM}}}\n  m_Father:', 1)
        body(blocks, player_transform, transform)
        body(blocks, pid, set_field(blocks[pid][2], 'takedownCamera', '{fileID: ' + SHOT + '}'))
    for key in (SHOT, SHOT_GO, SHOT_TRANSFORM, VIRTUAL):
        if key in blocks:
            body(blocks, key, '\n'.join(line.rstrip() for line in blocks[key][2].splitlines()) + '\n')
    result = Scene(original.path, render(original, blocks))
    shot = result.one_script(CAMERA)
    assert reference(result.blocks[pid][2], 'takedownCamera') == shot
    assert field(result.blocks[pid][2], 'enableTakedownCamera') == '1'
    vcam = reference(result.blocks[shot][2], 'virtualCamera')
    assert result.key(vcam) == VCAM
    go = reference(result.blocks[vcam][2], 'm_GameObject')
    assert field(result.blocks[go][2], 'm_IsActive') == '0'
    assert not (result.missing() - original.missing())
    return result


def prepare_scene(scene, prefab):
    blocks = dict(scene.blocks)
    pid = scene.one_script(PLAYER)
    player_go = reference(blocks[pid][2], 'm_GameObject')
    cameras = [k for k in scene.scripts(CAMERA) if reference(blocks[k][2], 'm_GameObject') == player_go]
    notes = []
    # A scene-added camera would duplicate the newly inherited camera. Promote
    # its identity and retain any custom settings as prefab property overrides.
    if reference(blocks[pid][2], 'm_PrefabInstance') != '0' and cameras:
        camera_id = cameras[0]
        old = blocks[camera_id][2]
        if reference(old, 'm_CorrespondingSourceObject') == '0':
            instance = reference(blocks[pid][2], 'm_PrefabInstance')
            guid = re.search(r'm_CorrespondingSourceObject: .*?guid: (\w+)', blocks[pid][2], re.S)[1]
            stripped = f'''MonoBehaviour:
  m_CorrespondingSourceObject: {{fileID: {prefab.one_script(CAMERA)}, guid: {guid}, type: 3}}
  m_PrefabInstance: {{fileID: {instance}}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {player_go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {CAMERA}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
'''
            blocks[camera_id] = ('114', ' stripped', stripped)
            data = blocks[instance][2]
            added = re.search(r'^    m_AddedComponents:\n(.*?)(?=^  m_SourcePrefab:)', data, re.M | re.S)
            assert added is not None
            entries = re.findall(r'^    - targetCorrespondingSourceObject: .*?(?=^    - targetCorrespondingSourceObject:|\Z)', added[1], re.M | re.S)
            keep = [entry for entry in entries if '{fileID: ' + camera_id + '}' not in entry]
            replacement = '    m_AddedComponents:\n' + ''.join(keep) if keep else '    m_AddedComponents: []\n'
            data = data[:added.start()] + replacement + data[added.end():]
            body(blocks, instance, data)
            for name in re.findall(r'^  ([a-z]\w*):', old, re.M):
                previous = field(old, name)
                if name == 'virtualCamera' and previous == '{fileID: 0}':
                    continue
                if previous == field(prefab.blocks[prefab.one_script(CAMERA)][2], name):
                    continue
                if name == 'obstructionLayers':
                    configure(scene, blocks, camera_id, 'obstructionLayers.m_Bits', re.search(r'm_Bits: (\d+)', previous)[1])
                elif previous.startswith('{fileID: '):
                    configure(scene, blocks, camera_id, name, object_id=re.search(r'fileID: (-?\d+)', previous)[1])
                else:
                    configure(scene, blocks, camera_id, name, previous)
            configure(scene, blocks, pid, 'takedownCamera', object_id=camera_id)
            notes.append('promoted the existing added camera to an inherited camera override')
    for flag in ('enablePairedTakedowns', 'enableTakedownCamera'):
        if effective(Scene(scene.path, render(scene, blocks)), pid, flag, prefab) != '1':
            configure(scene, blocks, pid, flag, '1')
            notes.append('enabled ' + flag)
    main = [g for g, name in scene.names.items() if field(blocks[g][2], 'm_TagString') == 'MainCamera']
    assert len(main) == 1, (scene.path.name, 'MainCamera tag')
    brains = [c for c in scene.components[main[0]] if scene.key(c) == BRAIN]
    assert len(brains) == 1, (scene.path.name, 'Main camera needs one Cinemachine Brain')
    if field(blocks[brains[0]][2], 'm_Enabled') != '1':
        body(blocks, brains[0], set_field(blocks[brains[0]][2], 'm_Enabled', '1'))
        notes.append('enabled the disabled Cinemachine Brain')
    result = Scene(scene.path, render(scene, blocks))
    assert not (result.missing() - scene.missing()), (scene.path.name, result.missing() - scene.missing())
    for k, (ty, _, text) in scene.blocks.items():
        if ty in ('4', '224', '20', '195'):
            assert result.blocks[k] == scene.blocks[k], (scene.path.name, 'World/UI/camera/navigation changed', k)
        if scene.key(k) == '5486a33924cdb40fdaec89602c8f10d0':
            assert result.blocks[k] == scene.blocks[k], (scene.path.name, 'Mission changed', k)
    return result, notes


def audit_scene(scene, prefab):
    pid = scene.one_script(PLAYER)
    actor = scene.blocks[pid][2]
    is_prefab = reference(actor, 'm_PrefabInstance') != '0'
    actor_data = prefab.blocks[prefab.one_script(PLAYER)][2] if is_prefab else actor
    assert effective(scene, pid, 'enableTakedownCamera', prefab) == '1'
    assert effective(scene, pid, 'enablePairedTakedowns', prefab) == '1'
    if is_prefab:
        corresponding = re.search(r'm_CorrespondingSourceObject: \{fileID: (-?\d+), guid: (\w+)', actor)
        assert corresponding[1] == prefab.one_script(PLAYER)
        camera = prefab.one_script(CAMERA)
    else:
        camera = scene.one_script(CAMERA)
        assert reference(actor, 'takedownCamera') == camera
    assert field((prefab if is_prefab else scene).blocks[camera][2], 'm_Enabled') == '1'
    base = prefab if is_prefab else scene
    go = reference(base.blocks[base.one_script(PLAYER)][2], 'm_GameObject')
    components = base.components[go]
    assert any(base.blocks[c][0] == '95' for c in components)
    assert any(base.blocks[c][0] == '195' for c in components)
    assert any(base.blocks[c][0] in ('136', '65', '135') for c in components)
    virtual = reference(base.blocks[camera][2], 'virtualCamera')
    assert base.key(virtual) == VCAM
    assert field(base.blocks[reference(base.blocks[virtual][2], 'm_GameObject')][2], 'm_IsActive') == '0'
    nav_data = re.findall(r'm_NavMeshData: \{fileID: 23800000, guid: (\w+)', scene.text)
    assert nav_data, (scene.path.name, 'Missing baked NavMesh')
    chunks = re.findall(r'^  - displayName: .*?(?=^  - displayName:|^  meleeContactTolerance:)', actor_data, re.M | re.S)
    pairs = []
    for chunk in chunks:
        def option(name, default=''):
            match = re.search(r'^    ' + name + r': (.*)$', chunk, re.M)
            return match[1] if match else default
        pairs.append({'id': int(option('animatorId')), 'enabled': option('enabled') == '1',
                      'attacker': option('attackerState'), 'victim': option('victimState'),
                      'angle': int(option('cameraAngle', '0'))})
    if is_prefab:
        corresponding = re.search(r'm_CorrespondingSourceObject: \{fileID: (-?\d+)', actor)[1]
        instance = scene.blocks[reference(actor, 'm_PrefabInstance')][2]
        for mod in MOD.findall(instance):
            if not re.search(r'- target: \{fileID: ' + corresponding + ',', mod):
                continue
            prop = re.search(r'propertyPath: takedowns.Array.data\[(\d+)\].(\w+)', mod)
            if not prop:
                continue
            value = re.search(r'^      value: (.*)$', mod, re.M)[1]
            index = int(prop[1])
            assert index < len(pairs)
            key = {'animatorId': 'id', 'attackerState': 'attacker', 'victimState': 'victim', 'cameraAngle': 'angle'}.get(prop[2], prop[2])
            if key in ('id', 'angle'): value = int(value)
            if key == 'enabled': value = value == '1'
            pairs[index][key] = value
    assert pairs and any(pair['enabled'] for pair in pairs)
    return {'scene': scene.path.stem, 'prefab_player': is_prefab,
            'paired_takedowns': True, 'cinematic_enabled': True,
            'authored_camera': camera, 'virtual_camera': virtual, 'navmesh_guids': nav_data,
            'direct_orbit': bool(scene.scripts(ORBIT)), 'pairs': pairs}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    original = Scene(PREFAB)
    shared = prepare_shared_camera(original)
    pending, profiles, updates = [(PREFAB, shared.text)], [], []
    for path in sorted((ROOT / 'Assets/Scenes').glob('*.unity')):
        scene = Scene(path)
        if not scene.scripts(PLAYER):
            continue
        result, notes = prepare_scene(scene, shared)
        repeated, _ = prepare_scene(result, shared)
        assert repeated.text == result.text, (path.name, 'Repair is not repeatable')
        profiles.append(audit_scene(result, shared))
        if result.text != scene.text:
            pending.append((path, result.text))
            updates.append({'scene': path.stem, 'repairs': notes})
        print(('REPAIR ' if result.text != scene.text else 'OK     ') + path.name, flush=True)
    backup = None
    if args.apply:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-takedown-setup-before-', dir='/private/tmp'))
        for path, text in pending:
            if text != path.read_text():
                shutil.copy2(path, backup / path.name)
                path.write_text(text)
    report = {'gameplay_scenes': len(profiles), 'shared_camera_added': original.text != shared.text,
              'scene_repairs': updates, 'backup': str(backup) if backup else None, 'profiles': profiles}
    Path('/private/tmp/lt-ahmed-takedown-setup-report.json').write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps({k: v for k, v in report.items() if k != 'profiles'}, indent=2))


if __name__ == '__main__':
    main()
