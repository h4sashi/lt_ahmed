#!/usr/bin/env python3
"""Prepare real carry/hide regression checks, including the campaign prefab's child aura."""
from pathlib import Path
import re
import shutil
import json
import prepare_body_carry_validation  # Prepares the existing real-animation fixture.

root = Path(__file__).resolve().parent.parent
fixture = Path('/private/tmp/lt-ahmed-takedown-validation')
for source in (root / 'Tools/EvidenceConcealmentValidation.cs', root / 'Tools/TakedownLegacyEventValidation.cs', root / 'Assets/Editor/BodyHidingSpotEditor.cs'):
    shutil.copy2(source, fixture / 'Assets/Editor' / source.name)

# Current combat/UI sources reference the shared economy and loadout types.
# Use those real implementations; omit EconomySettings.asset so no network economy boots.
for relative in ('Assets/Scripts/Economy/EconomyClient.cs', 'Assets/Scripts/Economy/EconomySettings.cs',
                 'Assets/Scripts/Economy/GameShop.cs', 'Assets/Scripts/Economy/EquipmentLoadout.cs',
                 'Assets/Scripts/Economy/TakedownLoadout.cs', 'Assets/Scripts/Economy/TakedownFanLayout.cs',
                 'Assets/Scripts/Progression/CampaignSaveData.cs', 'Assets/Scripts/Progression/CampaignSaveStore.cs',
                 'Assets/FOV/Scripts/FieldOfView.cs'):
    destination = fixture / relative
    destination.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'):
        shutil.copy2(str(root / relative) + suffix, str(destination) + suffix)
manifest = fixture / 'Packages/manifest.json'
packages = json.loads(manifest.read_text())
packages['dependencies']['com.unity.modules.unitywebrequest'] = '1.0.0'
manifest.write_text(json.dumps(packages, indent=2))

by_guid = {}
for meta in (root / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match:
        by_guid[match[1]] = Path(str(meta)[:-5])
queue = [root / 'Assets/Prefabs/BodyHidingSpot.prefab']
visited = set()
while queue:
    source = queue.pop()
    if source in visited or not source.is_file() or source.suffix == '.cs':
        continue
    visited.add(source)
    destination = fixture / source.relative_to(root)
    destination.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'):
        shutil.copy2(str(source) + suffix, str(destination) + suffix)
    text = Path(str(source) + '.meta').read_text(errors='replace')
    if source.suffix in ('.prefab', '.mat', '.asset', '.controller', '.anim'):
        text += source.read_text(errors='replace')
    queue.extend(by_guid[guid] for guid in re.findall(r'guid: (\w+)', text) if guid in by_guid)
print('Campaign hiding prefab and particle dependencies copied.')
print('Run Unity with -executeMethod EvidenceConcealmentValidation.Run')
print('Results: /private/tmp/lt-ahmed-evidence-concealment-result.txt')
