#!/usr/bin/env python3
"""Isolate the production result/carousel views and their authored artwork for native UI checks."""
from pathlib import Path
import json
import re
import shutil
from sync_gameplay_ui import Scene

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-campaign-presentation')
for folder in ('Assets/Editor', 'Assets/Tests', 'Packages', 'ProjectSettings'):
    (PROJECT / folder).mkdir(parents=True, exist_ok=True)
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({'dependencies': {
    'com.unity.modules.' + name: '1.0.0' for name in
    ('animation', 'audio', 'physics', 'physics2d', 'ui', 'imgui', 'jsonserialize', 'unitywebrequest')
}}, indent=2))
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
(PROJECT / 'ProjectSettings/ProjectSettings.asset').write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  companyName: LtAhmedValidation
  productName: CampaignPresentationChecks
''')
ugui = next((ROOT / 'Library/PackageCache').glob('com.unity.ugui@*'))
shutil.copytree(ugui, PROJECT / 'Packages/com.unity.ugui', dirs_exist_ok=True)
shutil.rmtree(PROJECT / 'Packages/com.unity.ugui/Tests', ignore_errors=True)
paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match: paths[match[1]] = Path(str(meta)[:-5])
pending = [ROOT / 'Assets/LtAhmedMissionCompleteUI/Resources/LtAhmedMissionComplete.prefab',
           ROOT / 'Assets/LtAhmedMissionSelectUI/Resources/LtAhmedMissionSelect.prefab',
           ROOT / 'Assets/UltimateTextDamage/TextMesh Pro/Resources/TMP Settings.asset']
# Remove only the gameplay bridge in the fixture copy. Production prefab is unmodified;
# core/catalog tests and the native scene audit cover that integration separately.
bridge = re.search(r'guid: (\w+)', (ROOT / 'Assets/Scripts/MissionSelectScreen.cs.meta').read_text())[1]
copied = set()
while pending:
    path = pending.pop()
    if path in copied or not path.is_file(): continue
    copied.add(path)
    if path.suffix == '.cs' and path.name == 'MissionSelectScreen.cs': continue
    dest = PROJECT / path.relative_to(ROOT); dest.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'): shutil.copy2(str(path) + suffix, str(dest) + suffix)
    if path.suffix in ('.prefab', '.asset', '.mat', '.shader'):
        text = dest.read_text(errors='replace')
        if path.name == 'LtAhmedMissionSelect.prefab':
            scene = Scene(dest)
            for k in scene.scripts(bridge):
                text = re.sub(r'^  - component: \{fileID: ' + k + r'\}\n', '', text, flags=re.M)
                text = re.sub(r'^--- !u!114 &' + k + r'\n.*?(?=^--- !u!|\Z)', '', text, flags=re.M | re.S)
            dest.write_text(text)
        pending.extend(paths[g] for g in re.findall(r'guid: (\w+)', text) if g in paths)
    if path.suffix == '.shader':
        for inc in path.parent.glob('*.cginc*'): shutil.copy2(inc, dest.parent / inc.name)
for folder in ('LtAhmedMissionCompleteUI', 'LtAhmedMissionSelectUI'):
    for source in (ROOT / 'Assets' / folder / 'Runtime').glob('*.cs'):
        if 'Example' in source.name: continue
        dest = PROJECT / source.relative_to(ROOT); dest.parent.mkdir(parents=True, exist_ok=True)
        for suffix in ('', '.meta'): shutil.copy2(str(source) + suffix, str(dest) + suffix)
(PROJECT / 'Assets/Tests/CampaignPresentationDriver.cs').write_text('''using UnityEngine;
public sealed class CampaignPresentationDriver : MonoBehaviour {
 public System.Action tick;
 void Update() { tick?.Invoke(); }
}''')
shutil.copy2(ROOT / 'Tools/CampaignPresentationValidation.cs', PROJECT / 'Assets/Editor/CampaignPresentationValidation.cs')
print('Prepared', PROJECT, '|', len(copied), 'real prefab/art/font dependencies')
