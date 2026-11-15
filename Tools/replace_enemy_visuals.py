#!/usr/bin/env python3
"""Replace the shared terrorist visual and unpacked copies without resaving levels.

First run InsurgentVisualValidation.BuildSource in the isolated Unity fixture.
Then run this tool with --apply (default is a dry run). Enemy prefab GUIDs, root
component IDs, placement, patrols, combat settings and UI references are retained.
"""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile

from sync_gameplay_ui import Scene, MOD, LOCAL, reference, remap
from menu_scene_yaml import set_field

ROOT = Path(__file__).resolve().parent.parent
NPC = '74efb3079a38648ddbbf8b9ab053da22'
PREFAB = ROOT / 'Assets/Prefabs/Terrorist.prefab'
PREFAB_GUID = '9658c9a89bc644bb9814ff76b4d21f70'
AVATAR = '{fileID: 9000000, guid: 4bd73410f1f65ae4da0232970b56b397, type: 3}'


def update(blocks, key, name, value):
    ty, suffix, text = blocks[key]
    blocks[key] = (ty, suffix, set_field(text, name, value))


def vector(value):
    return '{' + ', '.join(f'{k}: {v:.9g}' for k, v in value.items()) + '}'


def local_npcs(scene):
    return [n for n in scene.scripts(NPC)
            if reference(scene.blocks[n][2], 'm_GameObject') not in (None, '0')]


def migrate(scene, source, attachment, id_base):
    blocks = dict(scene.blocks)
    removed = set()
    changed = 0
    for npc in local_npcs(scene):
        go = reference(blocks[npc][2], 'm_GameObject')
        root = scene.go_transform[go]
        children = {scene.names[scene.transforms[c]]: c for c in scene.children(root)}
        if 'DeformationSystem' in children or ('Group' in children and any(
                scene.names.get(scene.transforms.get(c)) == 'DeformationSystem'
                for c in scene.children(children['Group']))):
            continue
        assert 'Root' in children and 'Mesh' in children, (scene.path, children)
        old_transforms = set()
        gun = None

        def collect(transform):
            nonlocal gun
            obj = scene.transforms[transform]
            if scene.names[obj] == 'SM_Wep_Preset_A_Rifle_01':
                assert gun is None
                gun = transform
                return
            old_transforms.add(transform)
            for child in scene.children(transform):
                collect(child)

        collect(children['Root'])
        collect(children['Mesh'])
        assert gun is not None, 'Rifle missing'
        delete = set()
        for transform in old_transforms:
            obj = scene.transforms[transform]
            delete.add(obj)
            delete.update(scene.components[obj])
        removed.update(delete)
        for key in delete:
            del blocks[key]

        source_root = next(k for k in source.transforms if source.parent[k] == '0')
        source_go = source.transforms[source_root]
        excluded = {source_go, *source.components[source_go]}
        keys = [k for k in source.blocks if k not in excluded]
        mapping = {source_root: root, source_go: go}
        for index, key in enumerate(sorted(keys, key=int)):
            mapped = str(id_base + index)
            assert mapped not in blocks
            mapping[key] = mapped
        id_base += 10000
        for key in keys:
            ty, suffix, text = source.blocks[key]
            blocks[mapping[key]] = (ty, suffix, remap(text, mapping))
        hand_source = next(source.go_transform[g] for g, name in source.names.items()
                           if name == attachment['hand'])
        hand = mapping[hand_source]
        hand_children = [mapping[c] for c in source.children(hand_source)] + [gun]
        update(blocks, hand, 'm_Children', '\n' + ''.join(f'  - {{fileID: {c}}}\n' for c in hand_children).rstrip())
        update(blocks, gun, 'm_Father', '{fileID: ' + hand + '}')
        update(blocks, gun, 'm_LocalPosition', vector(attachment['position']))
        update(blocks, gun, 'm_LocalRotation', vector(attachment['rotation']))
        update(blocks, gun, 'm_LocalEulerAnglesHint', '{x: 0, y: 0, z: 0}')
        child_ids = [c for c in scene.children(root) if c not in delete]
        child_ids[:0] = [mapping[c] for c in source.children(source_root)]
        update(blocks, root, 'm_Children', '\n' + ''.join(f'  - {{fileID: {c}}}\n' for c in child_ids).rstrip())
        animator = next(c for c in scene.components[go] if blocks[c][0] == '95')
        update(blocks, animator, 'm_Avatar', AVATAR)
        update(blocks, go, 'm_Name', scene.names[go].replace('Terrorist', 'Insurgent'))
        changed += 1

    # No gameplay field may still reference an object removed with the old rig.
    for key, (_, _, text) in blocks.items():
        dangling = removed.intersection(LOCAL.findall(text))
        assert not dangling, (scene.path, key, dangling)
    return blocks, removed, changed


def clean_instances(blocks, prefab_removed):
    instances = 0
    for key, (ty, suffix, text) in list(blocks.items()):
        if ty != '1001' or not re.search(r'm_SourcePrefab: .*guid: ' + PREFAB_GUID, text):
            continue
        instances += 1

        def clean(match):
            mod = match[0]
            target = re.search(r'target: \{fileID: (-?\d+), guid: (\w+)', mod)
            if target and target[2] == PREFAB_GUID and target[1] in prefab_removed:
                return ''
            if 'propertyPath: m_Name\n' in mod:
                mod = re.sub(r'(^      value: )Terrorist', r'\1Insurgent', mod, flags=re.M)
            return mod

        text = MOD.sub(clean, text)
        blocks[key] = (ty, suffix, text)
    return instances


def render(scene, blocks):
    # Preserve document order and all bytes of untouched objects.
    return scene.prefix + ''.join(f'--- !u!{ty} &{key}{suffix}\n{text}'
                                 for key, (ty, suffix, text) in blocks.items())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, default=Path('/private/tmp/lt-ahmed-insurgent/Assets/InsurgentVisual.prefab'))
    parser.add_argument('--attachment', type=Path, default=Path('/private/tmp/lt-ahmed-insurgent/attachment.json'))
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    source = Scene(args.source)
    attachment = json.loads(args.attachment.read_text())
    prefab = Scene(PREFAB)
    blocks, removed, count = migrate(prefab, source, attachment, 7600000000000000000)
    # Preserve the deletion list for repeatable audits after the migration.
    manifest_path = ROOT / 'Tools/Fixtures/InsurgentMigration.json'
    if not removed:
        removed = set(json.loads(manifest_path.read_text())['removed_prefab_ids'])
    pending = {}
    result = render(prefab, blocks)
    if result != prefab.text:
        pending[PREFAB] = result
    scenes = {}
    standalone = 0
    paths = sorted((ROOT / 'Assets').rglob('*.unity')) + sorted((ROOT / 'Assets').rglob('*.prefab'))
    for path in paths:
        if path == PREFAB:
            continue
        data = path.read_bytes()
        if PREFAB_GUID.encode() not in data and NPC.encode() not in data:
            continue
        original = data.decode('utf-8')
        scene = Scene(path, original)
        blocks, _, local = migrate(scene, source, attachment, 7700000000000000000)
        instances = clean_instances(blocks, removed)
        standalone += local
        if local or instances:
            scenes[str(path.relative_to(ROOT))] = {'instances': instances, 'independent': local}
        result = render(scene, blocks)
        if result != original:
            # Existing missing links are tolerated; the migration may add none.
            migrated = Scene(path, result)
            assert migrated.missing() <= scene.missing(), (path, migrated.missing() - scene.missing())
            pending[path] = result
    print(json.dumps({'files_to_change': len(pending), 'shared_prefab_updated': count,
                      'independent_enemies_updated': standalone,
                      'prefab_instances': sum(s['instances'] for s in scenes.values()),
                      'scenes': len([p for p in scenes if p.endswith('.unity')])}, indent=2))
    if args.apply and pending:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-insurgent-backup-'))
        for path, text in pending.items():
            dest = backup / path.relative_to(ROOT)
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(path, dest)
            path.write_text(text)
        manifest_path.write_text(json.dumps({'removed_prefab_ids': sorted(removed, key=int),
                                              'coverage': scenes}, indent=2) + '\n')
        print('Original files backed up to', backup)


if __name__ == '__main__':
    main()
