#!/usr/bin/env python3
"""Use the existing real-animation fixture in a separate, disposable Unity project."""
from pathlib import Path
import shutil
import json

root = Path(__file__).resolve().parent.parent
base = root / 'Tools/prepare_takedown_validation.py'
project = Path('/private/tmp/lt-ahmed-patrol-investigation-validation')
# Reuse fixture provisioning without touching another task's disposable project.
code = base.read_text().replace('/private/tmp/lt-ahmed-takedown-validation', str(project))
exec(compile(code, str(base), 'exec'), {'__file__': str(base), '__name__': '__main__'})
for name in ('PatrolInvestigationValidation', 'BodyCarryValidation', 'BodyDiscoveryValidation', 'NearbyGuardAlertValidation', 'EvidenceConcealmentValidation', 'NpcScriptImportValidation', 'GuardCoordinationValidation', 'StealthFeedbackValidation'):
    shutil.copy2(root / f'Tools/{name}.cs', project / f'Assets/Editor/{name}.cs')
shutil.copy2(root / 'Assets/Prefabs/Terrorist.prefab', project / 'Assets/Fixtures/Terrorist.prefab.txt')
for name in ('BodyCarrySetup', 'PairedTakedownAlignmentSetup', 'GuardResponseTiming', 'BodyHidingSpotEditor', 'GuardAlertCoordinatorEditor', 'GuardHearingDiagnostics'):
    shutil.copy2(root / f'Assets/Editor/{name}.cs', project / f'Assets/Editor/{name}.cs')
shutil.copy2(root / 'Assets/FOV/Scripts/FieldOfView.cs', project / 'Assets/Scripts/FieldOfView.cs')
shutil.copy2(root / 'ProjectSettings/TagManager.asset', project / 'ProjectSettings/TagManager.asset')
print('Run with -executeMethod PatrolInvestigationValidation.Run')
print('Result: /private/tmp/lt-ahmed-patrol-investigation-result.txt')

# The unchanged carry regression uses real TMP UI assets. Preserve their script GUIDs
# by loading the cached UGUI package, as the existing radial fixture does.
font = Path('Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset')
(project / font).parent.mkdir(parents=True, exist_ok=True)
for suffix in ('', '.meta'):
    shutil.copy2(str(root / font) + suffix, str(project / font) + suffix)
for relative in ('Assets/UltimateTextDamage/TextMesh Pro/Shaders',
                 'Assets/UltimateTextDamage/TextMesh Pro/Resources'):
    shutil.copytree(root / relative, project / relative, dirs_exist_ok=True)
manifest = project / 'Packages/manifest.json'
packages = json.loads(manifest.read_text())
ui_package = next((root / 'Library/PackageCache').glob('com.unity.ugui@*'))
packages['dependencies']['com.unity.ugui'] = 'file:' + str(ui_package)
manifest.write_text(json.dumps(packages, indent=2) + '\n')
for name in ('Unity.TextMeshPro.dll', 'UnityEngine.UI.dll'):
    for suffix in ('', '.meta'):
        (project / 'Assets/Plugins' / (name + suffix)).unlink(missing_ok=True)

# Real main-HUD artwork and hierarchy, also used by body-discovery feedback checks.
objective_base = root / 'Tools/prepare_objective_validation.py'
objective_code = objective_base.read_text().replace('/private/tmp/lt-ahmed-objective-validation', str(project))
exec(compile(objective_code, str(objective_base), 'exec'),
     {'__file__': str(objective_base), '__name__': '__main__', 'reuse_runtime_fixture': True})
