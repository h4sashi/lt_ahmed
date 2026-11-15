#!/usr/bin/env python3
"""Prepare an isolated native rig/animation validation project (no game editor changes).

Unity -batchmode -nographics -projectPath /private/tmp/lt-ahmed-insurgent
-executeMethod InsurgentVisualValidation.Validate
-logFile /private/tmp/lt-ahmed-insurgent-validation.log

Before the initial migration, use InsurgentVisualValidation.BuildSource instead.
"""
import json
from pathlib import Path
import re
import shutil

from sync_gameplay_ui import Scene, reference, LOCAL, remap

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-insurgent')
NPC = '74efb3079a38648ddbbf8b9ab053da22'


def main():
    for directory in ('Assets/Editor', 'Packages', 'ProjectSettings'):
        (PROJECT / directory).mkdir(parents=True, exist_ok=True)
    shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
    modules = ('animation', 'physics', 'ai', 'particlesystem', 'audio', 'ui')
    (PROJECT / 'Packages/manifest.json').write_text(json.dumps({
        'dependencies': {f'com.unity.modules.{module}': '1.0.0' for module in modules}}, indent=2))
    shutil.copy2(ROOT / 'Tools/InsurgentVisualValidation.cs', PROJECT / 'Assets/Editor/InsurgentVisualValidation.cs')
    guid_paths = {}
    for path in (ROOT / 'Assets').rglob('*.meta'):
        match = re.search(r'^guid: (\w+)', path.read_text(errors='replace'), re.M)
        if match:
            guid_paths[match[1]] = Path(str(path)[:-5])
    pending = [ROOT / path for path in (
        'Assets/Prefabs/Terrorist.prefab',
        'Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx')]
    copied = set()
    while pending:
        path = pending.pop()
        # Combat components are preserved as serialized contracts; native checks
        # exercise the actual meshes, humanoid avatar and animation clips only.
        if path in copied or not path.is_file() or path.suffix == '.cs':
            continue
        copied.add(path)
        dest = PROJECT / path.relative_to(ROOT)
        dest.parent.mkdir(parents=True, exist_ok=True)
        for suffix in ('', '.meta'):
            shutil.copy2(str(path) + suffix, str(dest) + suffix)
        content = Path(str(path) + '.meta').read_text()
        if path.suffix in ('.prefab', '.mat', '.controller', '.anim'):
            content += '\n' + path.read_text()
        pending.extend(guid_paths[g] for g in re.findall(r'guid: (\w+)', content) if g in guid_paths)

    scene = Scene(ROOT / 'Assets/Scenes/GHOSTS & GEARS.unity')
    npc = next(n for n in scene.scripts(NPC) if reference(scene.blocks[n][2], 'm_GameObject') not in (None, '0'))
    root_go = reference(scene.blocks[npc][2], 'm_GameObject')
    root = scene.go_transform[root_go]
    ids = set()

    def collect(transform):
        ids.add(transform)
        obj = scene.transforms.get(transform)
        if obj:
            ids.add(obj)
            ids.update(scene.components[obj])
        for child in scene.children(transform):
            collect(child)

    collect(root)
    # Muzzle flashes are nested particle prefabs; preserve their instance and
    # stripped objects as well as the gameplay hierarchy that owns them.
    instances = {k for k, (ty, _, t) in scene.blocks.items() if ty == '1001' and
                 re.search(r'm_TransformParent: \{fileID: (-?\d+)', t)[1] in ids}
    ids.update(instances)
    ids.update(k for k, (_, _, t) in scene.blocks.items() if reference(t, 'm_PrefabInstance') in instances)
    blocks = {k: v for k, v in scene.blocks.items() if k in ids}
    missing = {r for _, _, t in blocks.values() for r in LOCAL.findall(t)} - ids - {'0'}
    mapping = {r: '0' for r in missing}
    text = scene.prefix + ''.join(f'--- !u!{ty} &{k}{suffix}\n{remap(t, mapping)}'
                                for k, (ty, suffix, t) in blocks.items())
    (PROJECT / 'Assets/StandaloneInsurgent.prefab').write_text(text)
    print(f'Prepared {PROJECT}: {len(copied)} real assets plus the independent scene enemy.')


if __name__ == '__main__':
    main()
