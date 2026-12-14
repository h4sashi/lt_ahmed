#!/usr/bin/env python3
"""Prepare isolated shop checks with separate preferences and the real selector/currency code.

Run Unity -batchmode -nographics -projectPath /private/tmp/lt-ahmed-shop-debug-validation
-executeMethod ShopDebugValidation.Run (the harness exits itself).
"""
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-shop-debug-validation')
for directory in ('Assets/Scripts', 'Assets/Editor', 'Assets/Plugins', 'Packages', 'ProjectSettings'):
    (PROJECT / directory).mkdir(parents=True, exist_ok=True)
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
(PROJECT / 'ProjectSettings/ProjectSettings.asset').write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  companyName: LtAhmedValidation
  productName: IsolatedShopDebugChecks
''')
modules = ('animation', 'audio', 'physics', 'physics2d', 'ui', 'imgui', 'jsonserialize', 'unitywebrequest')
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({
    'dependencies': {f'com.unity.modules.{name}': '1.0.0' for name in modules}
}, indent=2) + '\n')
shutil.copytree(ROOT / 'Assets/Scripts/Economy', PROJECT / 'Assets/Scripts/Economy', dirs_exist_ok=True)
for name in ('CharacterSelector', 'PlayableCharacterCatalog', 'CurrencyManager'):
    for suffix in ('.cs', '.cs.meta'):
        shutil.copy2(ROOT / f'Assets/Scripts/{name}{suffix}', PROJECT / f'Assets/Scripts/{name}{suffix}')
for name in ('Unity.TextMeshPro.dll', 'UnityEngine.UI.dll'):
    shutil.copy2(ROOT / 'Library/ScriptAssemblies' / name, PROJECT / 'Assets/Plugins' / name)
for suffix in ('.cs', '.cs.meta'):
    shutil.copy2(ROOT / ('Assets/LtAhmedDailyRewardsUI/Runtime/DailyRewardsService' + suffix),
                 PROJECT / ('Assets/Scripts/DailyRewardsService' + suffix))
shutil.copy2(ROOT / 'Library/ScriptAssemblies/PlayFab.dll', PROJECT / 'Assets/Plugins/PlayFab.dll')
newtonsoft = next((ROOT / 'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll'))
shutil.copy2(newtonsoft, PROJECT / 'Assets/Plugins/Newtonsoft.Json.dll')
shutil.copy2(ROOT / 'Tools/ShopDebugValidation.cs', PROJECT / 'Assets/Editor/ShopDebugValidation.cs')
print(f'Prepared {PROJECT}')
