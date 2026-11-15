#!/usr/bin/env python3
"""Fit the optimized FBX skins to existing enemies, preserving gameplay and bones.

First export OptimizedInsurgentVisual.prefab with InsurgentLodSurvey.Run in the
isolated Unity project. Default audits; --apply backs up and writes changes.
"""
import argparse
import math
import json
from pathlib import Path
import re
import shutil
import tempfile

from sync_gameplay_ui import Scene, reference, LOCAL, remap
from menu_scene_yaml import field, set_field

ROOT = Path(__file__).resolve().parent.parent
NPC = '74efb3079a38648ddbbf8b9ab053da22'
HEIGHTS = (.16, .055, .003)


def update(blocks, key, name, value):
    ty, suffix, text = blocks[key]
    blocks[key] = (ty, suffix, set_field(text, name, value))


def reference_list(ids, prefix='  - '):
    return '\n' + '\n'.join(prefix + '{fileID: ' + k + '}' for k in ids)


def walk(scene, transform):
    yield transform
    for child in scene.children(transform):
        if child in scene.transforms:
            yield from walk(scene, child)


def tree_ids(scene, transform):
    result = set()
    for child in walk(scene, transform):
        go = scene.transforms[child]
        result.add(go)
        result.update(scene.components[go])
    return result


def skeleton(scene, root):
    def path(t):
        names = []
        while t != root:
            names.append(scene.names[scene.transforms[t]])
            t = scene.parent[t]
        return '/'.join(reversed(names))
    return {path(t): t for t in walk(scene, root)}


def vector(text):
    return [float(v) for v in re.findall(r'[xyzw]: ([^,}]+)', text)]


def migrate(scene, source, attachment, base):
    blocks = dict(scene.blocks)
    changes = 0
    source_deform = next(source.go_transform[g] for g, n in source.names.items() if n == 'DeformationSystem')
    source_bones = skeleton(source, source_deform)
    source_skins = [k for k, (ty, _, _) in source.blocks.items() if ty == '137']
    assert len(source_skins) == 9
    source_lod = next(k for k, (ty, _, _) in source.blocks.items() if ty == '205')
    for npc in scene.scripts(NPC):
        go = reference(blocks[npc][2], 'm_GameObject')
        if go in (None, '0'): continue
        root = scene.go_transform[go]
        if any(blocks[c][0] == '205' for c in scene.components[go]): continue
        descendants = list(walk(scene, root))
        by_name = {scene.names[scene.transforms[t]]: t for t in descendants}
        deform, geometry = by_name['DeformationSystem'], by_name['Geometry']
        target_bones = skeleton(scene, deform)
        extras = source_bones.keys() - target_bones.keys()
        assert all(p.endswith('_end') for p in extras), ('Skeleton hierarchy changed', extras)
        source_bones = {p: t for p, t in source_bones.items() if p in target_bones}
        used_bones = {reference(source.blocks[k][2], 'm_RootBone') for k in source_skins}
        used_bones.update(r for k in source_skins for r in LOCAL.findall(field(source.blocks[k][2], 'm_Bones')))
        assert used_bones <= set(source_bones.values()), 'New weighted bones need matching transforms'
        # Keep bone IDs and proportions. The export changed rest rotations, so
        # adopt its bind pose under the rebuilt humanoid avatar.
        for name, src in source_bones.items():
            dst = target_bones[name]
            for prop in ('m_LocalPosition', 'm_LocalScale'):
                a, b = vector(field(source.blocks[src][2], prop)), vector(field(blocks[dst][2], prop))
                assert math.dist(a, b) < .00002, (name, prop, a, b)
            # Preserve IDs and gameplay attachments, but adopt the export's
            # actual rest transforms; its bone axes differ from the old FBX.
            for prop in ('m_LocalPosition', 'm_LocalRotation', 'm_LocalScale'):
                update(blocks, dst, prop, field(source.blocks[src][2], prop))
        removed = tree_ids(scene, geometry) - {geometry, scene.transforms[geometry]}
        for k in removed: del blocks[k]
        wanted = {source_lod}
        for skin in source_skins:
            obj = reference(source.blocks[skin][2], 'm_GameObject')
            wanted.add(obj)
            wanted.update(source.components[obj])
        mapping = {source_bones[p]: target_bones[p] for p in source_bones}
        for i, key in enumerate(sorted(wanted, key=int)):
            mapping[key] = str(base + i)
            assert mapping[key] not in blocks
        source_group = source.parent[source_deform]
        group_ids = {source_group, source.transforms[source_group]}
        for i, key in enumerate(sorted(group_ids, key=int)):
            mapping[key] = str(base + 100 + i)
        group = mapping[source_group]
        for key in wanted | group_ids:
            ty, suffix, text = source.blocks[key]
            blocks[mapping[key]] = (ty, suffix, remap(text, mapping))
        for skin in source_skins:
            obj = reference(source.blocks[skin][2], 'm_GameObject')
            transform = mapping[source.go_transform[obj]]
            update(blocks, transform, 'm_Father', '{fileID: ' + geometry + '}')
            update(blocks, mapping[obj], 'm_Layer', '6')
        update(blocks, group, 'm_Father', '{fileID: ' + root + '}')
        update(blocks, group, 'm_Children', reference_list([deform]))
        update(blocks, mapping[source.transforms[source_group]], 'm_Layer', '6')
        update(blocks, deform, 'm_Father', '{fileID: ' + group + '}')
        update(blocks, root, 'm_Children', reference_list([group if c == deform else c for c in scene.children(root)]))
        update(blocks, geometry, 'm_Children', reference_list([mapping[source.go_transform[reference(source.blocks[k][2], 'm_GameObject')]] for k in source_skins]))
        lod = mapping[source_lod]
        update(blocks, lod, 'm_GameObject', '{fileID: ' + go + '}')
        update(blocks, go, 'm_Component', '\n' + '\n'.join('  - component: {fileID: ' + c + '}' for c in scene.components[go] + [lod]))
        gun = by_name['SM_Wep_Preset_A_Rifle_01']
        def vtext(values):
            return '{' + ', '.join(f'{k}: {v:.9g}' for k, v in values.items()) + '}'
        update(blocks, gun, 'm_LocalPosition', vtext(attachment['position']))
        update(blocks, gun, 'm_LocalRotation', vtext(attachment['rotation']))
        weapon_renderers = [c for t in walk(scene, gun) for c in scene.components[scene.transforms[t]] if scene.blocks[c][0] == '23']
        levels = []
        for level, height in enumerate(HEIGHTS):
            renderers = [mapping[k] for k in source_skins if scene_name(source, k).endswith('_LOD' + str(level))]
            assert len(renderers) == 3
            renderers += weapon_renderers
            levels.append('  - screenRelativeHeight: ' + str(height) + '\n    fadeTransitionWidth: 0\n    renderers:\n' +
                          '\n'.join('    - renderer: {fileID: ' + k + '}' for k in renderers))
        update(blocks, lod, 'm_LODs', '\n' + '\n'.join(levels))
        # Keep the rifle in every tier so the body and equipment cull together.
        update(blocks, lod, 'm_FadeMode', '0')
        update(blocks, lod, 'm_AnimateCrossFading', '0')
        for key, (_, _, text) in blocks.items():
            assert not removed.intersection(LOCAL.findall(text)), (scene.path, key, 'Old visual reference')
        changes += 1
        base += 1000
    return blocks, changes


def scene_name(scene, component):
    return scene.names[reference(scene.blocks[component][2], 'm_GameObject')]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, default=Path('/private/tmp/lt-ahmed-insurgent/Assets/OptimizedInsurgentVisual.prefab'))
    parser.add_argument('--attachment', type=Path, default=Path('/private/tmp/lt-ahmed-insurgent/lod-attachment.json'))
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    source = Scene(args.source)
    attachment = json.loads(args.attachment.read_text())
    pending = {}
    for i, relative in enumerate(('Assets/Prefabs/Terrorist.prefab', 'Assets/Scenes/GHOSTS & GEARS.unity')):
        path = ROOT / relative
        scene = Scene(path)
        blocks, changes = migrate(scene, source, attachment, 7800000000000000000 + i * 10000)
        result = scene.prefix + ''.join(f'--- !u!{ty} &{k}{suffix}\n{text}' for k, (ty, suffix, text) in blocks.items())
        assert Scene(path, result).missing() <= scene.missing(), relative
        if result != scene.text: pending[path] = result
        print(relative, ':', changes, 'LOD setups')
    if args.apply and pending:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-insurgent-lod-'))
        for path, text in pending.items():
            dest = backup / path.relative_to(ROOT); dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(path, dest); path.write_text(text)
        print('Backups:', backup)
    print('Files to change:', len(pending))


if __name__ == '__main__': main()
