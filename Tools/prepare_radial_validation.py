#!/usr/bin/env python3
"""Prepare the existing isolated combat fixture plus the radial HUD and its real art."""
from pathlib import Path
import shutil
import json
from prepare_takedown_validation import prepare

prepare()
source = Path(__file__).resolve().parent.parent
project = Path('/private/tmp/lt-ahmed-takedown-validation')
for relative in ('Assets/Scripts/TakedownRadialWheel.cs',
                 'Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset'):
    destination = project / relative
    destination.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source / relative, destination)
    shutil.copy2(source / (relative + '.meta'), str(destination) + '.meta')
for relative in ('Assets/Sprites/Ahmed/Radial_HUD',
                 'Assets/UltimateTextDamage/TextMesh Pro/Shaders',
                 'Assets/UltimateTextDamage/TextMesh Pro/Resources'):
    shutil.copytree(source / relative, project / relative, dirs_exist_ok=True)
shutil.copy2(source / 'Tools/TakedownRadialValidation.cs', project / 'Assets/Editor/TakedownRadialValidation.cs')
manifest = project / 'Packages/manifest.json'
packages = json.loads(manifest.read_text())
packages['dependencies']['com.unity.modules.screencapture'] = '1.0.0'
# Preserve MonoScript GUIDs so real TMP font/settings assets can load and render.
ui_package = next((source / 'Library/PackageCache').glob('com.unity.ugui@*'))
packages['dependencies']['com.unity.ugui'] = 'file:' + str(ui_package)
for name in ('Unity.TextMeshPro.dll', 'UnityEngine.UI.dll'):
    for suffix in ('', '.meta'):
        (project / 'Assets/Plugins' / (name + suffix)).unlink(missing_ok=True)
manifest.write_text(json.dumps(packages, indent=2))
print('Run Unity on this fixture with -executeMethod TakedownRadialValidation.Run')
print('Result: /private/tmp/lt-ahmed-radial-result.txt')
