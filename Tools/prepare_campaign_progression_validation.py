#!/usr/bin/env python3
"""Prepare native progression logic tests with isolated storage and no production scene loads."""
from pathlib import Path
import json
import shutil

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-campaign-validation')
for folder in ('Assets/Progression', 'Assets/Editor', 'Packages', 'ProjectSettings'):
    (PROJECT / folder).mkdir(parents=True, exist_ok=True)
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({'dependencies': {
    'com.unity.modules.jsonserialize': '1.0.0',
}}, indent=2))
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
(PROJECT / 'ProjectSettings/ProjectSettings.asset').write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  companyName: LtAhmedValidation
  productName: CampaignLogicChecks
''')
for source in (ROOT / 'Assets/Scripts/Progression').glob('*.cs'):
    if source.name == 'CampaignProgressionManager.cs': continue  # Native scene/auth facade compiled in full project.
    for suffix in ('', '.meta'):
        shutil.copy2(str(source) + suffix, str(PROJECT / 'Assets/Progression' / source.name) + suffix)
(PROJECT / 'Assets/Resources/Progression').mkdir(parents=True, exist_ok=True)
for suffix in ('', '.meta'):
    shutil.copy2(str(ROOT / 'Assets/Resources/Progression/MissionCatalog.asset') + suffix,
                 str(PROJECT / 'Assets/Resources/Progression/MissionCatalog.asset') + suffix)
# Run the exact production logic tests; full-scene audit is performed separately in the real project.
source = (ROOT / 'Assets/Editor/CampaignProgressionValidation.cs').read_text()
source = source[:source.index('    public static void Audit()')] + '    static void Audit() {}\n}\n'
(PROJECT / 'Assets/Editor/CampaignProgressionValidation.cs').write_text(source)
print('Prepared', PROJECT)
