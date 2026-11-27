#!/usr/bin/env python3
"""Prepare native character-screen checks without importing the full game world.
Then run Unity -batchmode -projectPath /private/tmp/lt-ahmed-takedown-validation
-executeMethod CharacterSelectionValidation.Run -logFile /private/tmp/lt-ahmed-character-validation.log
"""
from pathlib import Path
import runpy
import shutil
import json
import re

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-takedown-validation')
fixture = runpy.run_path(str(ROOT/'Tools/prepare_menu_validation.py'),run_name='__main__',
                        init_globals={'INCLUDE_CHARACTER_MODELS': True})
# Use the game's URP shaders and renderer, with cached packages for offline checks.
manifest_path = PROJECT/'Packages/manifest.json'
manifest = json.loads(manifest_path.read_text())
pending_packages = ['com.unity.render-pipelines.universal']
seen = set()
while pending_packages:
    name = pending_packages.pop()
    if name in seen: continue
    seen.add(name)
    cache = next((ROOT/'Library/PackageCache').glob(name+'@*'), None)
    if cache is None:
        manifest['dependencies'].setdefault(name, '1.0.0')
        continue
    manifest['dependencies'][name] = 'file:'+str(cache)
    pending_packages.extend(json.loads((cache/'package.json').read_text()).get('dependencies', {}))
manifest_path.write_text(json.dumps(manifest, indent=2)+'\n')
# UI is compiled from the cached package; a combat-fixture refresh may have
# restored precompiled copies, which otherwise produce duplicate TMP types.
for name in ('Unity.TextMeshPro.dll', 'UnityEngine.UI.dll'):
    for suffix in ('', '.meta'):
        (PROJECT / 'Assets/Plugins' / (name + suffix)).unlink(missing_ok=True)
cinemachine_path = PROJECT/'Assets/Plugins/CinemachineRuntime/com.unity.cinemachine.asmdef'
cinemachine = json.loads(cinemachine_path.read_text())
cinemachine['references'] = ['Unity.RenderPipelines.Core.Runtime',
                           'Unity.RenderPipelines.Universal.Runtime',
                           'Unity.RenderPipelines.Universal.2D.Runtime', 'Unity.ugui']
cinemachine_path.write_text(json.dumps(cinemachine, indent=2)+'\n')
# The older fixture used precompiled renderer DLLs. The source packages replace
# those assemblies; keep a backup outside Assets to avoid duplicate definitions.
for plugin in (PROJECT/'Assets/Plugins').glob('Unity.*.dll'):
    if not plugin.name.startswith(('Unity.RenderPipeline', 'Unity.Rendering.LightTransport',
                                   'Unity.Collections', 'Unity.Mathematics', 'Unity.Burst')): continue
    backup = PROJECT/'PrecompiledPluginBackup'
    backup.mkdir(exist_ok=True)
    for suffix in ('', '.meta'):
        source = Path(str(plugin)+suffix)
        if source.exists(): shutil.move(str(source), str(backup/source.name))
pending_assets = []
for name in ('GraphicsSettings.asset', 'QualitySettings.asset'):
    source = ROOT/'ProjectSettings'/name
    shutil.copy2(source, PROJECT/'ProjectSettings'/name)
    pending_assets.extend(re.findall(r'guid: (\w+)', source.read_text()))
copied = set()
while pending_assets:
    source = fixture['guid_paths'].get(pending_assets.pop())
    if source is None or source in copied or source.is_dir(): continue
    copied.add(source)
    dest = PROJECT/source.relative_to(ROOT)
    dest.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'): shutil.copy2(str(source)+suffix, str(dest)+suffix)
    if source.suffix in ('.asset', '.mat', '.shader', '.shadergraph'):
        pending_assets.extend(re.findall(r'guid: (\w+)', source.read_text(errors='replace')))
for name in ('CharacterSelectionSetup.cs', 'CharacterSelectionSetup.cs.meta',
             'NewCharacterRosterSetup.cs', 'NewCharacterRosterSetup.cs.meta',
             'PairedTakedownAlignmentSetup.cs', 'PairedTakedownAlignmentSetup.cs.meta'):
    shutil.copy2(ROOT/'Assets/Editor'/name,PROJECT/'Assets/Editor'/name)
for suffix in ('', '.meta'):
    shutil.copy2(str(ROOT/'Assets/Resources/PairedTakedownAlignment.asset')+suffix,
                 str(PROJECT/'Assets/Resources/PairedTakedownAlignment.asset')+suffix)
shutil.copy2(ROOT/'Tools/CharacterSelectionValidation.cs',PROJECT/'Assets/Editor/CharacterSelectionValidation.cs')
shutil.copy2(ROOT/'Tools/AhmedMenuRegressionValidation.cs',PROJECT/'Assets/Editor/AhmedMenuRegressionValidation.cs')
print('Prepared native character-selection validation.')
