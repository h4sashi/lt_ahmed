#!/usr/bin/env python3
"""Attach runtime visuals without resaving scene geometry, gameplay or UI records."""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile

from sync_gameplay_ui import Scene

ROOT = Path(__file__).resolve().parent.parent
SCRIPT = 'df22f9043fa14efba933ba3e4e4c9109'
CAMP_SCRIPT = '9eb66710a3e24b12b4e066317c9cfea8'
PREFAB = '9658c9a89bc644bb9814ff76b4d21f70'
NPC = '74efb3079a38648ddbbf8b9ab053da22'
CAMP_ACTORS = ['838844100', '1525932508', '1836821222', '292765236851639041', '375917380230515612']


def attach(scene, targets):
    blocks = dict(scene.blocks)
    for go in targets:
        existing = next((c for c in scene.components[go] if SCRIPT in blocks[c][2]), None)
        if existing:
            ty, suffix, text = blocks[existing]
            blocks[existing] = ty, suffix, text.replace('  m_Name: \n', '  m_Name:\n').replace('  m_EditorClassIdentifier: \n', '  m_EditorClassIdentifier:\n')
            continue
        component = str(8200000000000000000 + int(go) % 100000000000000000)
        while component in blocks:
            component = str(int(component) + 1)
        ty, suffix, text = blocks[go]
        text = text.replace('  m_Layer:', f'  - component: {{fileID: {component}}}\n  m_Layer:', 1)
        blocks[go] = ty, suffix, text
        blocks[component] = ('114', '', f'''MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {SCRIPT}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  catalog: {{fileID: 0}}
''')
    return scene.prefix + ''.join(f'--- !u!{ty} &{key}{suffix}\n{text}'
                                 for key, (ty, suffix, text) in blocks.items())


def restore_camp(scene):
    blocks = dict(scene.blocks)
    for go in CAMP_ACTORS:
        replacements = [c for c in scene.components[go]
                        if SCRIPT in blocks[c][2] or CAMP_SCRIPT in blocks[c][2]]
        ty, suffix, text = blocks[go]
        for component in replacements:
            text = text.replace(f'  - component: {{fileID: {component}}}\n', '')
            del blocks[component]
        blocks[go] = ty, suffix, text
    return scene.prefix + ''.join(f'--- !u!{ty} &{key}{suffix}\n{text}'
                                 for key, (ty, suffix, text) in blocks.items())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    pending = {}
    prefab = Scene(ROOT / 'Assets/Prefabs/Terrorist.prefab')
    root = next(prefab.transforms[t] for t, parent in prefab.parent.items() if parent == '0')
    pending[prefab.path] = attach(prefab, [root])
    menu = Scene(ROOT / 'Assets/Scenes/Game_Menu.unity')
    # Keep the original low-poly camp bodies, costumes and seated controllers.
    camp = CAMP_ACTORS
    assert all(menu.names[go] in ('otherCharacterSelect', 'Hostage (2)', 'Hostage', 'Player') for go in camp)
    pending[menu.path] = restore_camp(menu)
    coverage = {}
    for path in sorted((ROOT / 'Assets').rglob('*.unity')):
        text = path.read_text()
        count = len(re.findall(r'm_SourcePrefab: .*guid: ' + PREFAB, text))
        independent = len(re.findall(r'm_Script: .*guid: ' + NPC, text))
        if count or independent:
            coverage[str(path.relative_to(ROOT))] = {'shared_prefab_instances': count, 'local_npc_records': independent}
    for path, text in pending.items():
        old = Scene(path)
        new = Scene(path, text)
        assert new.missing() <= old.missing(), (path, new.missing() - old.missing())
    pending = {p: text for p, text in pending.items() if text != p.read_text()}
    report = {'files_to_change': len(pending), 'camp_companions': len(camp),
              'camp_replacements': 0, 'camp_model_source': 'Authored low-poly soldiers',
              'scenes': len(coverage), 'shared_prefab_instances': sum(v['shared_prefab_instances'] for v in coverage.values()),
              'coverage': coverage}
    print(json.dumps({k: v for k, v in report.items() if k != 'coverage'}, indent=2))
    if args.apply:
        if pending:
            backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-enemy-roster-backup-'))
            for path, text in pending.items():
                dest = backup / path.relative_to(ROOT)
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(path, dest)
                path.write_text(text)
            print('Original files backed up to', backup)
        (ROOT / 'Tools/Fixtures/EnemyRosterCoverage.json').write_text(json.dumps(report, indent=2) + '\n')


if __name__ == '__main__':
    main()
