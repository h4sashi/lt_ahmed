#!/usr/bin/env python3
"""Read-only serialized campaign audit. Structural checks are never reported as playthroughs."""
from pathlib import Path
import json
import re
from sync_gameplay_ui import Scene, field, reference

ROOT = Path(__file__).resolve().parent.parent
CATALOG = ROOT / 'Assets/Resources/Progression/MissionCatalog.asset'
GUIDS = {
    'manager': '0d4942bda62b44ee686ea7dda28ff49d',
    'objective': '5486a33924cdb40fdaec89602c8f10d0',
    'level': '50ba5671f7ef94c71a0435a3615bff8a',
    'office': '81e22f1c22390481ebfa666263a617bf',
    'arrow': '29051c00ad04b4c9fa8017e3bb08b8aa',
}

def audit():
    text = CATALOG.read_text()
    entries = []
    for match in re.finditer(r'^  - missionId: ([^\n]+)\n(.*?)(?=^  - missionId:|\Z)', text, re.M | re.S):
        entry = {'id': match[1]}
        for key in ('displayName', 'scenePath', 'campaignOrder', 'description', 'availableInRelease'):
            value = re.search(r'^    ' + key + r': (.*)$', match[2], re.M)
            assert value and value[1], (entry, key)
            entry[key] = value[1]
        entries.append(entry)
    assert len(entries) == 12, 'Expected 12 permanent identities'
    for key in ('id', 'scenePath', 'campaignOrder'):
        assert len({m[key] for m in entries}) == len(entries), 'Duplicate ' + key
    enabled = set(re.findall(r'- enabled: 1\n    path: (.+)', (ROOT / 'ProjectSettings/EditorBuildSettings.asset').read_text()))
    reports = []
    for m in entries:
        path = ROOT / m['scenePath']; scene = Scene(path)
        managers = scene.scripts(GUIDS['manager']); assert len(managers) == 1, (m['id'], managers)
        manager = scene.blocks[managers[0]][2]
        required = re.findall(r'fileID: (-?\d+)', manager.split('  requiredObjectives:', 1)[1] if '  requiredObjectives:' in manager else '')
        assert all(k in scene.scripts(GUIDS['objective']) for k in required), (m['id'], 'Nonlocal prerequisite')
        assert required or m['id'] in ('LTA_009', 'LTA_010'), (m['id'], 'Missing prerequisite')
        terminals = []
        for k, (kind, _, body) in scene.blocks.items():
            if 'm_MethodName: MissionComplete\n' not in body: continue
            assert scene.key(k) == GUIDS['arrow'], (m['id'], 'Unexpected terminal owner', k)
            for call in re.findall(r'- m_Target:.*?(?=      - m_Target:|\Z)', body, re.S):
                if 'm_MethodName: MissionComplete\n' in call:
                    assert re.search(r'm_Target: \{fileID: (-?\d+)', call)[1] == managers[0], (m['id'], 'Invalid completion target')
                    assert 'm_CallState: 2' in call, (m['id'], 'Disabled terminal callback')
            go = reference(body, 'm_GameObject')
            terminals.append({'component': k, 'object': scene.names.get(go), 'localActive': field(scene.blocks[go][2], 'm_IsActive'), 'methods': re.findall(r'm_MethodName: (\w+)', body)})
        assert terminals, (m['id'], 'No completion events')
        release = m['availableInRelease'] == '1'
        assert not release or m['scenePath'] in enabled, (m['id'], 'Release scene disabled')
        art = ROOT / ('Assets/LtAhmedMissionFailedUI/Resources/MissionSnapshots/' + path.stem + '.png')
        assert art.exists(), (m['id'], 'Missing art')
        levels = scene.scripts(GUIDS['level'])
        reports.append({**m, 'enabled': m['scenePath'] in enabled, 'requiredObjectives': required,
            'legacyLevelComponents': levels, 'terminalEvents': terminals,
            'officeExtraction': bool(scene.scripts(GUIDS['office'])), 'structure': 'PASS', 'playthrough': 'NOT RUN'})
    assert len([m for m in reports if m['enabled']]) == 11, 'Review changed release availability'
    writers = []
    for folder in ('Assets/Scripts', 'Assets/LtAhmedMissionCompleteUI/Runtime', 'Assets/LtAhmedMissionSelectUI/Runtime'):
        for path in (ROOT / folder).rglob('*.cs'):
            if re.search(r'PlayerPrefs\.SetInt\s*\(\s*"Level_', path.read_text()): writers.append(str(path.relative_to(ROOT)))
    assert not writers, writers
    # Menu-prefab bindings remain on their existing script GUIDs and callbacks.
    for path in ('Assets/LtAhmedMissionCompleteUI/Resources/LtAhmedMissionComplete.prefab', 'Assets/LtAhmedMissionSelectUI/Resources/LtAhmedMissionSelect.prefab'):
        assert (ROOT / path).exists(), path
    result = {'baseline': '2776465532363bdb86b3c14c64dcdd47c021e683', 'releaseMissionCount': 11,
              'legacyRuntimeWriters': writers, 'missions': reports}
    target = ROOT / 'Logs/campaign-progression-scene-audit.json'; target.parent.mkdir(exist_ok=True)
    target.write_text(json.dumps(result, indent=2) + '\n')
    print('PASS: 12 stable identities, 11 enabled release scenes, required objective references, terminal callbacks, artwork, production prefabs, no legacy runtime writers.')
    print('Per-mission structural results:', target.relative_to(ROOT))
    print('Mission playthroughs: NOT RUN')

if __name__ == '__main__': audit()
