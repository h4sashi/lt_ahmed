"""Prepare account-binding tests in an isolated Unity project, without PlayFab or live credentials."""
from pathlib import Path
import json
import shutil

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-player-xp-validation')
for folder in ('Assets/PlayerXP', 'Assets/Editor', 'Assets/Plugins', 'Packages', 'ProjectSettings'):
    (PROJECT / folder).mkdir(parents=True, exist_ok=True)
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({'dependencies': {'com.unity.modules.jsonserialize': '1.0.0'}}))
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
(PROJECT / 'ProjectSettings/ProjectSettings.asset').write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  companyName: LtAhmedValidation
  productName: PlayerXPChecks
''')
for source, destination in (
    ('Assets/Scripts/PlayerProgression/PlayerXPAccount.cs', 'Assets/PlayerXP/PlayerXPAccount.cs'),
    ('Assets/Editor/PlayerXPValidation.cs', 'Assets/Editor/PlayerXPValidation.cs'),
):
    shutil.copy2(ROOT / source, PROJECT / destination)
for source in (ROOT / 'Assets/Scripts/Progression').glob('*.cs'):
    if source.name == 'CampaignProgressionManager.cs': continue
    shutil.copy2(source, PROJECT / 'Assets/PlayerXP' / source.name)
# Reuse the already-installed project dependency; do not fetch or install a package.
newtonsoft = next((ROOT / 'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll'))
shutil.copy2(newtonsoft, PROJECT / 'Assets/Plugins/Newtonsoft.Json.dll')
print('Prepared', PROJECT)
