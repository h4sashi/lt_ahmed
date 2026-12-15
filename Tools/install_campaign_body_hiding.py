#!/usr/bin/env python3
"""Install Unity-validated prefab placements without reserializing unrelated scene objects.

First request Library/BodyHiding-Plan.request in the idle Unity Editor.
Then run this script and request Library/BodyHiding-Verify.request.
"""
from pathlib import Path
import json
import math
import re

root = Path(__file__).resolve().parent.parent
collect_children = 2  # Unity.AI.Navigation.CollectObjects.Children (Volume is 1).
prefab = root / 'Assets/Prefabs/BodyHidingSpot.prefab'
text = prefab.read_text()
guid = re.search(r'^guid: (\w+)', Path(str(prefab) + '.meta').read_text(), re.M)[1]
blocks = {int(m[1]): m[2] for m in re.finditer(r'^--- !u!\d+ &(\d+)\n(.*?)(?=^--- !u!|\Z)', text, re.M | re.S)}
root_transform = next(key for key, block in blocks.items() if block.startswith('Transform:') and 'm_Father: {fileID: 0}' in block)
root_gameobject = int(re.search(r'm_GameObject: \{fileID: (\d+)\}', blocks[root_transform])[1])
behaviour = next(block for block in blocks.values() if 'Assembly-CSharp::BodyHidingSpot' in block)
removal_transform = int(re.search(r'removalAnchor: \{fileID: (\d+)\}', behaviour)[1])
plan_path = root / 'Library/BodyHidingCampaign/placements.json'
plan = json.loads(plan_path.read_text())
assert (plan_path.parent / 'plan.done').exists(), 'Unity placement planning must finish first.'
assert not (plan_path.parent / 'error.txt').exists(), 'Resolve the native planning error before installing.'

def number(value):
    return format(value, '.9g')

def modification(target, property_path, value):
    return f'''    - target: {{fileID: {target}, guid: {guid}, type: 3}}
      propertyPath: {property_path}
      value: {value}
      objectReference: {{fileID: 0}}
'''

installed = 0
for scene in plan['scenes']:
    path = root / scene['scene']
    original = path.read_text()
    updated = original
    for repair in scene['navigation']:
        pattern = rf'(^--- !u!114 &{repair["component"]}\n.*?m_NavMeshData: )\{{fileID: \d+(?:, guid: [a-f0-9]+, type: 2)?\}}'
        updated, count = re.subn(pattern, lambda m: m[1] + '{fileID: 23800000, guid: ' + repair['guid'] + ', type: 2}', updated, count=1, flags=re.M | re.S)
        assert count == 1, f'Navigation binding absent: {path} / {repair["component"]}'
        pattern = rf'(^--- !u!114 &{repair["component"]}\n.*?m_CollectObjects: )\d+'
        updated, count = re.subn(pattern, lambda m: m[1] + str(collect_children), updated, count=1, flags=re.M | re.S)
        assert count == 1, f'Navigation collection setting absent: {path}'
    for repair in scene.get('anchors', []):
        if repair.get('sourceGuid'):
            instance = repair['instance']
            pattern = rf'(^--- !u!1001 &{instance}\n.*?)(?=^--- !u!|\Z)'
            match = re.search(pattern, updated, re.M | re.S)
            assert match, f'Anchor prefab instance absent: {path} / {instance}'
            block = match[0]
            for axis in 'xyz':
                prop = 'm_LocalPosition.' + axis
                prefix = f"    - target: {{fileID: {repair['transform']}, guid: {repair['sourceGuid']}, type: 3}}\n      propertyPath: {prop}\n      value: "
                replacement = prefix + number(repair['localPosition'][axis]) + '\n      objectReference: {fileID: 0}\n'
                block, count = re.subn(re.escape(prefix) + r'[^\n]*\n      objectReference: \{[^}]+\}\n', lambda _: replacement, block)
                assert count <= 1
                if not count: block = block.replace('    m_RemovedComponents:', replacement + '    m_RemovedComponents:', 1)
            updated = updated[:match.start()] + block + updated[match.end():]
        else:
            pattern = rf'(^--- !u!4 &{repair["transform"]}\n.*?m_LocalPosition: )\{{[^}}]+\}}'
            value = '{' + ', '.join(f'{axis}: {number(repair["localPosition"][axis])}' for axis in 'xyz') + '}'
            updated, count = re.subn(pattern, lambda m: m[1] + value, updated, count=1, flags=re.M | re.S)
            assert count == 1, f'Anchor transform absent: {path} / {repair["transform"]}'
    existing_instances = updated.count('m_SourcePrefab: {fileID: 100100000, guid: ' + guid + ', type: 3}')
    if existing_instances:
        expected = len(scene['placements']) if scene['placements'] else scene['existing']
        assert existing_instances <= expected and (not scene['placements'] or existing_instances == expected), f'Partial installation in {path}; inspect before rerunning.'
    if scene['placements'] and not existing_instances:
        additions, roots = [], []
        used = set(re.findall(r'^--- !u!\d+ &(\d+)', original, re.M))
        for index, placement in enumerate(scene['placements']):
            instance = 800000000000000000 + index * 10
            while str(instance) in used or str(instance + 1) in used:
                instance += 1000
            used.update((str(instance), str(instance + 1)))
            yaw = math.radians(placement['yaw'])
            storage, removal = placement['storage'], placement['removal']
            delta = [removal[axis] - storage[axis] for axis in 'xyz']
            local = (math.cos(yaw) * delta[0] - math.sin(yaw) * delta[2], delta[1], math.sin(yaw) * delta[0] + math.cos(yaw) * delta[2])
            mods = modification(root_gameobject, 'm_Name', f'BodyHide - {index + 1:02d}')
            for axis in 'xyz':
                mods += modification(root_transform, 'm_LocalPosition.' + axis, number(storage[axis]))
                mods += modification(root_transform, 'm_LocalScale.' + axis, '1')
            for axis, value in zip('xyzw', (0, math.sin(yaw / 2), 0, math.cos(yaw / 2))):
                mods += modification(root_transform, 'm_LocalRotation.' + axis, number(value))
            mods += modification(root_transform, 'm_LocalEulerAnglesHint.y', number(placement['yaw']))
            for axis, value in zip('xyz', local):
                mods += modification(removal_transform, 'm_LocalPosition.' + axis, number(value))
            additions.append(f'''--- !u!1001 &{instance}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: 0}}
    m_Modifications:
{mods}    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {guid}, type: 3}}
--- !u!4 &{instance + 1} stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: {root_transform}, guid: {guid}, type: 3}}
  m_PrefabInstance: {{fileID: {instance}}}
  m_PrefabAsset: {{fileID: 0}}
''')
            roots.append(f'  - {{fileID: {instance + 1}}}\n')
        root_header = re.search(r'^--- !u!1660057539 &\d+\nSceneRoots:\n', updated, re.M)
        if root_header:
            updated = updated[:root_header.start()] + ''.join(additions) + updated[root_header.start():]
            updated += ''.join(roots)
        else:
            updated += ''.join(additions)
        installed += len(scene['placements'])
    if updated != original:
        path.write_text(updated)
    print(f'{Path(scene["scene"]).stem}: {scene["existing"] + len(scene["placements"])} spots, {len(scene["navigation"])} navigation repairs')
print(f'Installed {installed} prefab instances. Run native verification before committing.')
