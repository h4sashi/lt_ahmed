#!/usr/bin/env python3
"""Apply the Unity footprint plan without serializing or saving the open editing scene."""
import json
import re
import shutil
import tempfile
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FOLDER = ROOT / 'Library/CampaignConcealers'

def number(value):
    return format(value, '.9g')

def block_map(text):
    return {m[1]: m[0] for m in re.finditer(r'^--- !u!\d+ &(-?\d+).*?(?=^--- !u!|\Z)', text, re.M | re.S)}

def apply():
    assert (FOLDER / 'done.txt').exists() and not (FOLDER / 'error.txt').exists(), 'Complete Unity planning first.'
    scenes = defaultdict(list)
    for entry in json.loads((FOLDER / 'placements.json').read_text())['placements']:
        scenes[entry['scene']].append(entry)
    total = 0
    staged = {}
    for scene, entries in scenes.items():
        path = ROOT / scene
        text = path.read_text()
        if 'Concealment for ' in text:
            raise RuntimeError(f'Concealers already installed in {scene}; run native verification instead.')
        blocks = block_map(text)
        additions, roots = [], []
        for index, entry in enumerate(entries):
            instance = 810000000000000000 + index * 10
            assert str(instance) not in blocks
            transform = instance + 1
            guid = entry['prefabGuid']
            def modification(target, prop, value='', ref=0):
                return f'''    - target: {{fileID: {target}, guid: {guid}, type: 3}}
      propertyPath: {prop}
      value: {value}
      objectReference: {{fileID: {ref}}}
'''
            mods = modification(entry['prefabObject'], 'm_Name', 'Concealment for ' + entry['name'])
            for axis in 'xyz':
                mods += modification(entry['prefabRoot'], 'm_LocalPosition.' + axis, number(entry['position'][axis]))
                mods += modification(entry['prefabRoot'], 'm_LocalScale.' + axis, '1')
            for axis in 'xyzw':
                mods += modification(entry['prefabRoot'], 'm_LocalRotation.' + axis, number(entry['rotation'][axis]))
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
--- !u!4 &{transform} stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: {entry['prefabRoot']}, guid: {guid}, type: 3}}
  m_PrefabInstance: {{fileID: {instance}}}
  m_PrefabAsset: {{fileID: 0}}
''')
            roots.append(f'  - {{fileID: {transform}}}\n')
            if entry['sourceGuid']:
                key = str(entry['instance'])
                assert key in blocks, f'No prefab instance {key} for {scene}/{entry["name"]}'
                block = blocks[key]
                def override(target, prop, value='', ref=0):
                    nonlocal block
                    sg = entry['sourceGuid']
                    pattern = rf'(    - target: \{{fileID: {target}, guid: {sg}, type: 3\}}\n      propertyPath: {re.escape(prop)}\n      value: )[^\n]*\n      objectReference: \{{[^}}]+\}}\n'
                    replacement = f'    - target: {{fileID: {target}, guid: {sg}, type: 3}}\n      propertyPath: {prop}\n      value: {value}\n      objectReference: {{fileID: {ref}}}\n'
                    block, count = re.subn(pattern, lambda _: replacement, block)
                    assert count <= 1
                    if not count:
                        block = block.replace('    m_RemovedComponents:', replacement + '    m_RemovedComponents:', 1)
                override(entry['component'], 'concealer', ref=transform)
                for target, position in [(entry['rootTransform'], entry['rootLocal']), (entry['removalTransform'], entry['removalLocal'])]:
                    for axis in 'xyz': override(target, 'm_LocalPosition.' + axis, number(position[axis]))
                blocks[key] = block
            else:
                key = str(entry['component'])
                assert key in blocks
                blocks[key] += f'  concealer: {{fileID: {transform}}}\n'
                for target, position in [(entry['rootTransform'], entry['rootLocal']), (entry['removalTransform'], entry['removalLocal'])]:
                    key = str(target)
                    value = '{' + ', '.join(f'{a}: {number(position[a])}' for a in 'xyz') + '}'
                    blocks[key], count = re.subn(r'  m_LocalPosition: \{[^}]+\}', '  m_LocalPosition: ' + value, blocks[key])
                    assert count == 1
            total += 1
        text = re.sub(r'^--- !u!\d+ &(-?\d+).*?(?=^--- !u!|\Z)', lambda m: blocks[m[1]], text, flags=re.M | re.S)
        marker = re.search(r'^--- !u!1660057539 &\d+\nSceneRoots:\n', text, re.M)
        assert marker
        text = text[:marker.start()] + ''.join(additions) + text[marker.start():] + ''.join(roots)
        staged[path] = text
    backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-concealers-before-'))
    for path, text in staged.items():
        saved = backup / path.relative_to(ROOT)
        saved.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(path, saved)
        path.write_text(text)
    print(f'Original scenes: {backup}')
    print(f'Installed {total} physical containers in {len(scenes)} mission scenes.')

if __name__ == '__main__':
    apply()
