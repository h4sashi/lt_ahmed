#!/usr/bin/env python3
"""Prepare isolated native enemy rig, camp animation and gameplay checks."""
import json
from pathlib import Path
import re
import runpy
import shutil
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from sync_gameplay_ui import Scene, reference, LOCAL, remap
from wire_enemy_roster import CAMP_ACTORS

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-takedown-validation')


def prepare():
    runpy.run_path(str(ROOT / 'Tools/prepare_takedown_validation.py'), run_name='__main__')
    guid_paths = {}
    for meta in (ROOT / 'Assets').rglob('*.meta'):
        match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
        if match:
            guid_paths[match[1]] = Path(str(meta)[:-5])
    pending = [ROOT / 'Assets/Prefabs/Terrorist.prefab',
               ROOT / 'Assets/Resources/PairedTakedownAlignment.asset']
    pending.extend((ROOT / 'Assets/Model/Ahmed New Models/Enemies').rglob('*'))
    pending.extend((ROOT / 'Assets/Animation/Menu Anim').glob('*.controller'))
    pending.extend((ROOT / 'Assets/Prefabs/EnemyModels').glob('*.prefab'))
    pending.append(ROOT / 'Assets/Resources/EnemyModels.asset')
    pending.append(ROOT / 'Assets/Materials/EnemySilhoutte.mat')
    # Actual camp hierarchies, including their bone-parented interaction canvases.
    scene = Scene(ROOT / 'Assets/Scenes/Game_Menu.unity')
    for index, go in enumerate(CAMP_ACTORS):
        text = extract_actor(scene, go)
        (PROJECT / f'Assets/CampCompanion{index}.prefab').write_text(text)
        pending.extend(guid_paths[g] for g in re.findall(r'guid: (\w+)', text) if g in guid_paths)
    scene = Scene(ROOT / 'Assets/Scenes/GHOSTS & GEARS.unity')
    npc = next(n for n in scene.scripts('74efb3079a38648ddbbf8b9ab053da22')
               if reference(scene.blocks[n][2], 'm_GameObject') not in (None, '0'))
    text = extract_actor(scene, reference(scene.blocks[npc][2], 'm_GameObject'))
    (PROJECT / 'Assets/StandaloneEnemy.prefab').write_text(text)
    pending.extend(guid_paths[g] for g in re.findall(r'guid: (\w+)', text) if g in guid_paths)
    copied = set()
    while pending:
        source = pending.pop()
        if source in copied or not source.is_file() or source.suffix in ('.meta', '.cs'):
            continue
        copied.add(source)
        dest = PROJECT / source.relative_to(ROOT)
        dest.parent.mkdir(parents=True, exist_ok=True)
        for suffix in ('', '.meta'):
            path = Path(str(source) + suffix)
            if path.exists():
                shutil.copy2(path, str(dest) + suffix)
        text = Path(str(source) + '.meta').read_text()
        if source.suffix in ('.prefab', '.asset', '.controller', '.anim', '.mat'):
            text += source.read_text()
        pending.extend(guid_paths[g] for g in re.findall(r'guid: (\w+)', text) if g in guid_paths)
    for folder, names in [('Scripts', ['EnemyModelCatalog', 'EnemyModelReplacement']),
                          ('Editor', ['EnemyModelSetup'])]:
        for name in names:
            for suffix in ('.cs', '.cs.meta'):
                source = ROOT / 'Assets' / folder / (name + suffix)
                if source.exists():
                    shutil.copy2(source, PROJECT / 'Assets' / folder / source.name)
    shutil.copy2(ROOT / 'Tools/EnemyRosterValidation.cs', PROJECT / 'Assets/Editor/EnemyRosterValidation.cs')
    shutil.copy2(ROOT / 'Tools/EnemySilhouetteValidation.cs', PROJECT / 'Assets/Editor/EnemySilhouetteValidation.cs')
    # Isolate the real enemy passes from unrelated blur/outline plugin features.
    # Keep their serialized settings and the renderer's regular layer masks.
    for source in (ROOT / 'Assets/Settings').glob('*-Renderer.asset'):
        blocks = re.split(r'(?=--- !u!)', source.read_text())
        features = [b for b in blocks[1:] if re.search(r'm_Name: Enemy(?:Hidden|Visible)\n', b)]
        ids = [re.search(r'&(-?\d+)', b)[1] for b in features]
        renderer = next(b for b in blocks[1:] if '&11400000\n' in b)
        ordered = re.findall(r'fileID: (-?\d+)', re.search(r'm_RendererFeatures:\n((?:  - .*\n)*)', renderer)[1])
        ids = [id for id in ordered if id in ids]
        refs = ''.join('  - {fileID: ' + id + '}\n' for id in ids)
        renderer = re.sub(r'  m_RendererFeatures:\n(?:  - .*\n)*', '  m_RendererFeatures:\n' + refs, renderer)
        renderer = re.sub(r'  m_RendererFeatureMap: .*', '  m_RendererFeatureMap: ', renderer)
        dest = PROJECT / source.relative_to(ROOT)
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_text(blocks[0] + renderer + ''.join(features))
        shutil.copy2(str(source) + '.meta', str(dest) + '.meta')
    shutil.copy2(ROOT / 'ProjectSettings/TagManager.asset', PROJECT / 'ProjectSettings/TagManager.asset')
    shutil.copytree(ROOT / 'Assets/UltimateTextDamage/TextMesh Pro',
                    PROJECT / 'Assets/UltimateTextDamage/TextMesh Pro', dirs_exist_ok=True)
    # Cache-only URP packages supply the real Lit shader/materials for previews.
    manifest_path = PROJECT / 'Packages/manifest.json'
    manifest = json.loads(manifest_path.read_text())
    pending_packages = ['com.unity.render-pipelines.universal']
    seen = set()
    while pending_packages:
        name = pending_packages.pop()
        if name in seen:
            continue
        seen.add(name)
        cache = next((ROOT / 'Library/PackageCache').glob(name + '@*'), None)
        if cache:
            manifest['dependencies'][name] = 'file:' + str(cache)
            pending_packages.extend(json.loads((cache / 'package.json').read_text()).get('dependencies', {}))
        else:
            manifest['dependencies'].setdefault(name, '1.0.0')
    manifest_path.write_text(json.dumps(manifest, indent=2) + '\n')
    for plugin in (PROJECT / 'Assets/Plugins').glob('*.dll'):
        if plugin.name.startswith(('Unity.RenderPipeline', 'Unity.Rendering.', 'Unity.Collections', 'Unity.Mathematics', 'Unity.Burst', 'Unity.TextMeshPro', 'UnityEngine.UI')):
            plugin.unlink()
    definition = PROJECT / 'Assets/Plugins/CinemachineRuntime/com.unity.cinemachine.asmdef'
    assembly = json.loads(definition.read_text())
    assembly['references'] = ['Unity.RenderPipelines.Core.Runtime', 'Unity.RenderPipelines.Universal.Runtime',
                              'Unity.RenderPipelines.Universal.2D.Runtime', 'Unity.ugui']
    definition.write_text(json.dumps(assembly, indent=2) + '\n')
    print('Prepared enemy roster fixture with', len(copied), 'real assets.')


def extract_actor(scene, go):
    ids = set()

    def collect(transform):
        ids.add(transform)
        obj = scene.transforms.get(transform)
        if obj:
            ids.add(obj)
            ids.update(scene.components[obj])
        for child in scene.children(transform):
            collect(child)

    collect(scene.go_transform[go])
    instances = {k for k, (ty, _, t) in scene.blocks.items() if ty == '1001' and
                 re.search(r'm_TransformParent: \{fileID: (-?\d+)', t)[1] in ids}
    ids.update(instances)
    ids.update(k for k, (_, _, t) in scene.blocks.items() if reference(t, 'm_PrefabInstance') in instances)
    blocks = {k: v for k, v in scene.blocks.items() if k in ids}
    missing = {r for _, _, t in blocks.values() for r in LOCAL.findall(t)} - ids - {'0'}
    return scene.prefix + ''.join(f'--- !u!{ty} &{k}{suffix}\n{remap(t, {r: "0" for r in missing})}'
                                for k, (ty, suffix, t) in blocks.items())


if __name__ == '__main__':
    prepare()
