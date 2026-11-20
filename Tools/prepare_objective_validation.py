#!/usr/bin/env python3
"""Extract the current scene's actual objective panel into an isolated Unity fixture."""
import json
from pathlib import Path
import re
import shutil

root = Path(__file__).resolve().parent.parent
project = Path('/private/tmp/lt-ahmed-objective-validation')
# Use the real coordinator/guard dependencies now shared by the objective HUD.
base = root / 'Tools/prepare_takedown_validation.py'
if not globals().get('reuse_runtime_fixture', False):
    code = base.read_text().replace('/private/tmp/lt-ahmed-takedown-validation', str(project))
    exec(compile(code, str(base), 'exec'), {'__file__': str(base), '__name__': '__main__'})
for name in ('Unity.TextMeshPro.dll', 'UnityEngine.UI.dll'):
    for suffix in ('', '.meta'):
        (project / 'Assets/Plugins' / (name + suffix)).unlink(missing_ok=True)
for folder in ('Assets/Editor', 'Assets/Scripts', 'Assets/Fixtures', 'Packages', 'ProjectSettings'):
    (project / folder).mkdir(parents=True, exist_ok=True)
shutil.copy2(root / 'ProjectSettings/ProjectVersion.txt', project / 'ProjectSettings/ProjectVersion.txt')
ugui = next((root / 'Library/PackageCache').glob('com.unity.ugui@*'))
dependencies = {f'com.unity.modules.{name}': '1.0.0' for name in
                ('ui', 'imgui', 'audio', 'physics', 'animation', 'imageconversion', 'ai', 'director', 'particlesystem', 'uielements')}
dependencies['com.unity.ugui'] = 'file:' + str(ugui)
(project / 'Packages/manifest.json').write_text(json.dumps({'dependencies': dependencies}, indent=2))
for name in ('MissionObjective', 'ObjectivePresentation'):
    for suffix in ('.cs', '.cs.meta'):
        shutil.copy2(root / f'Assets/Scripts/{name}{suffix}', project / f'Assets/Scripts/{name}{suffix}')
shutil.copy2(root / 'Tools/ObjectivePresentationValidation.cs', project / 'Assets/Editor/ObjectivePresentationValidation.cs')
essentials = Path('Assets/UltimateTextDamage/TextMesh Pro')
shutil.copytree(root / essentials, project / essentials, dirs_exist_ok=True)

scene = (root / 'Assets/Scenes/KEYBOARD KAMIKAZE 1.unity').read_text()
blocks = {m[2]: m[0] for m in re.findall(r'(^--- !u!(\d+) &(\d+)\n(.*?))(?=^--- !u!|\Z)', scene, re.M | re.S)}
selected = []

def visit(transform_id):
    transform = blocks[transform_id]
    game_id = re.search(r'm_GameObject: \{fileID: (\d+)', transform)[1]
    game = blocks[game_id]
    selected.append(game)
    selected.extend(blocks[c] for c in re.findall(r'component: \{fileID: (\d+)', game))
    for child in re.findall(r'fileID: (\d+)', re.search(r'm_Children:(.*?)m_Father', transform, re.S)[1]):
        visit(child)

visit('1876825504')
prefab = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n' + ''.join(selected)
prefab = prefab.replace('  m_Father: {fileID: 1907681005}', '  m_Father: {fileID: 0}')
prefab = prefab.replace('  m_IsActive: 1', '  m_IsActive: 0', 1)
(project / 'Assets/Fixtures/Objective.prefab').write_text(prefab)

# Preserve PAPER TRAIL PROTOCOL 1's actual parent Canvas and CanvasScaler too.
# Reconstructing a different scaler around the panel misses off-screen notices.
paper_scene = (root / 'Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity').read_text()
blocks = {m[2]: m[0] for m in re.findall(r'(^--- !u!(\d+) &(\d+)\n(.*?))(?=^--- !u!|\Z)', paper_scene, re.M | re.S)}
selected = []
visit('1876825504')
canvas_game = blocks['1907681001'].replace('  m_IsActive: 1', '  m_IsActive: 0', 1)
canvas_components = []
for component in re.findall(r'component: \{fileID: (\d+)', canvas_game):
    block = blocks[component]
    if component == '1907681005':
        block = re.sub(r'  m_Children:.*?  m_Father: \{fileID: \d+\}',
                       '  m_Children:\n  - {fileID: 1876825504}\n  m_Father: {fileID: 0}', block, flags=re.S)
    canvas_components.append(block)
paper_prefab = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n' + canvas_game + ''.join(canvas_components + selected)
(project / 'Assets/Fixtures/PaperTrailHud.prefab').write_text(paper_prefab)

guid_paths = {}
for meta in (root / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match:
        guid_paths[match[1]] = Path(str(meta)[:-5])
pending = re.findall(r'guid: (\w+)', prefab + paper_prefab)
copied = set()
while pending:
    guid = pending.pop()
    source = guid_paths.get(guid)
    if source is None or source in copied or source.suffix == '.cs':
        continue
    copied.add(source)
    dest = project / source.relative_to(root)
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, dest)
    shutil.copy2(str(source) + '.meta', str(dest) + '.meta')
    if source.suffix == '.shader':
        for include in source.parent.glob('*.cginc*'):
            shutil.copy2(include, dest.parent / include.name)
    if source.suffix in ('.asset', '.mat', '.shader'):
        pending.extend(re.findall(r'guid: (\w+)', source.read_text(errors='replace')))
print(f'Prepared {project} with the scene panel and {len(copied)} real visual dependencies.')
