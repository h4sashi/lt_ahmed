#!/usr/bin/env python3
"""Apply the closer gameplay framing to every mission with a direct camera.

Default: dry run. --apply backs up changed scenes before writing. --check verifies
the saved settings. Changes are limited to the orbit and the player's zoom preset.
"""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile

from sync_gameplay_ui import DOC, ORBIT, ZOOM, Scene, reference, upsert_mod
from menu_scene_yaml import field, set_field

ROOT = Path(__file__).resolve().parent.parent
ORBIT_SETTINGS = {'distance': '15', 'initialFieldOfView': '74.18',
                  'initialPitch': '50', 'focusHeight': '1.5'}
ZOOM_SETTINGS = {'secondZoom': '42'}


def tune(path):
    scene = Scene(path)
    if not scene.scripts(ORBIT):
        return None
    orbit = scene.one_script(ORBIT)
    zoom = scene.one_script(ZOOM)
    updates = {}
    before = {}
    for component, settings in ((orbit, ORBIT_SETTINGS), (zoom, ZOOM_SETTINGS)):
        _, suffix, text = scene.blocks[component]
        corresponding = re.search(r'm_CorrespondingSourceObject: \{fileID: (-?\d+), guid: (\w+)', text)
        for name, value in settings.items():
            before[name] = field(text, name)
            if corresponding:
                instance = reference(text, 'm_PrefabInstance')
                instance_text = updates.get(instance, scene.blocks[instance][2])
                updates[instance] = upsert_mod(instance_text, corresponding[1], corresponding[2], name, value)
            else:
                assert not suffix.strip(), f'{path}: stripped component without a prefab source'
                existing = field(text, name)
                if existing is not None and float(existing) == float(value):
                    continue
                text = set_field(text, name, value)
        if not corresponding:
            updates[component] = text
    # Replace complete component bodies in the original text, leaving all other
    # scene bytes, prefab overrides, mission logic and cinematic lenses intact.
    result = DOC.sub(lambda m: m[0][:m.start(4)-m.start()] + updates.get(m[2], m[4]), scene.text)
    reparsed = Scene(path, result)
    assert reparsed.blocks.keys() == scene.blocks.keys(), f'{path}: scene object IDs changed'
    changed = {key for key in scene.blocks if reparsed.blocks[key] != scene.blocks[key]}
    assert changed <= set(updates), f'{path}: unrelated scene data changed'
    # A second application must be byte-for-byte stable.
    return result, {'scene': str(path.relative_to(ROOT)), 'before': before,
                    'after': {**ORBIT_SETTINGS, **ZOOM_SETTINGS}, 'changed': result != scene.text}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    group = parser.add_mutually_exclusive_group()
    group.add_argument('--apply', action='store_true')
    group.add_argument('--check', action='store_true')
    args = parser.parse_args()
    plans = []
    for path in sorted((ROOT / 'Assets/Scenes').glob('*.unity')):
        plan = tune(path)
        if plan is not None:
            plans.append((path, *plan))
    assert plans, 'No gameplay cameras found'
    changed = [plan for plan in plans if plan[2]['changed']]
    backup = None
    if args.apply and changed:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-camera-before-'))
        for path, _, _ in changed:
            shutil.copy2(path, backup / path.name)
        for path, text, _ in changed:
            path.write_text(text)
        assert all(not tune(path)[1]['changed'] for path, _, _ in plans), 'Camera tuning is not repeatable'
    report = {'scenes': [plan[2] for plan in plans], 'backup': str(backup) if backup else None}
    (ROOT / 'Library/GameplayCamera-Tuning.json').write_text(json.dumps(report, indent=2) + '\n')
    print(f'{len(plans)} gameplay scenes checked; {len(changed)} {"updated" if args.apply else "need updates"}.')
    if backup:
        print('Original scenes:', backup)
    print('Framing: distance 15; pitch 50; focus height 1.5; 1x FOV 74.18; 2x FOV 42.')
    if args.check and changed:
        raise SystemExit(1)


if __name__ == '__main__':
    main()
