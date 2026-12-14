#!/usr/bin/env python3
"""Create a small native Unity fixture with the real rewards UI, wallet and PlayFab SDK."""
import json
from pathlib import Path
import re
import shutil

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-rewards-validation')
for directory in ('Assets/Editor', 'Assets/Plugins', 'Assets/Scripts', 'Packages', 'ProjectSettings'):
    (PROJECT / directory).mkdir(parents=True, exist_ok=True)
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
  productName: DailyRewardsChecks
''')
shutil.copytree(ROOT / 'Assets/Scripts/Economy', PROJECT / 'Assets/Scripts/Economy', dirs_exist_ok=True)
for folder in ('LtAhmedDailyRewardsUI',):
    shutil.copytree(ROOT / 'Assets' / folder, PROJECT / 'Assets' / folder, dirs_exist_ok=True)
for name in ('CurrencyManager',):
    for suffix in ('.cs', '.cs.meta'):
        shutil.copy2(ROOT / ('Assets/Scripts/' + name + suffix), PROJECT / ('Assets/Scripts/' + name + suffix))
for suffix in ('.cs', '.cs.meta'):
    shutil.copy2(ROOT / ('Assets/LtAhmedMainMenuUI/Runtime/MainMenuSafeArea' + suffix), PROJECT / ('Assets/Scripts/MainMenuSafeArea' + suffix))
# The full real controller is compiled separately against the project's actual references.
# This fixture isolates the panel and network state machine from world/menu dependencies.
(PROJECT / 'Assets/Scripts/NewMenuManager.cs').write_text('''using UnityEngine;
public class NewMenuManager : MonoBehaviour {
 public void BackToOperations() {}
 public static void Stretch(RectTransform rect) {
  rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
  rect.offsetMin=rect.offsetMax=Vector2.zero;
 }
}''')
for name in ('PlayFab.dll',):
    shutil.copy2(ROOT / 'Library/ScriptAssemblies' / name, PROJECT / 'Assets/Plugins' / name)
for name in ('Unity.TextMeshPro.dll', 'UnityEngine.UI.dll'):
    (PROJECT / 'Assets/Plugins' / name).unlink(missing_ok=True)
ugui = next((ROOT / 'Library/PackageCache').glob('com.unity.ugui@*'))
shutil.copytree(ugui, PROJECT / 'Packages/com.unity.ugui', dirs_exist_ok=True)
shutil.rmtree(PROJECT / 'Packages/com.unity.ugui/Tests', ignore_errors=True)
newtonsoft = next((ROOT / 'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll'))
shutil.copy2(newtonsoft, PROJECT / 'Assets/Plugins/Newtonsoft.Json.dll')
# Keep source GUIDs for all native font/shader dependencies so the generated prefab is portable.
paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match: paths[match[1]] = Path(str(meta)[:-5])
pending = list((ROOT / 'Assets/LtAhmedPauseUI/Generated').glob('*SDF.asset'))
pending.append(ROOT / 'Assets/UltimateTextDamage/TextMesh Pro/Resources/TMP Settings.asset')
copied = set()
while pending:
    path = pending.pop()
    if path in copied or not path.exists(): continue
    copied.add(path)
    target = PROJECT / path.relative_to(ROOT); target.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'): shutil.copy2(str(path) + suffix, str(target) + suffix)
    if path.suffix in ('.asset', '.mat', '.shader'):
        pending.extend(paths[g] for g in re.findall(r'guid: (\w+)', path.read_text(errors='replace')) if g in paths)
    if path.suffix == '.shader':
        for inc in path.parent.glob('*.cginc*'): shutil.copy2(inc, target.parent / inc.name)
shutil.copy2(ROOT / 'Tools/DailyRewardsValidation.cs', PROJECT / 'Assets/Editor/DailyRewardsValidation.cs')
print('Prepared', PROJECT)
