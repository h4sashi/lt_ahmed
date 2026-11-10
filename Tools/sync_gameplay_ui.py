#!/usr/bin/env python3
"""Synchronize the reference HUD into uppercase gameplay scenes without copying a level.

Default: report pending changes. --apply: back up, validate, and write. --check:
require every destination to already match. Unity local references are remapped by
UI role, component type, and hierarchy; asset references retain their GUIDs.
"""
import argparse
from collections import defaultdict
import hashlib
import json
from pathlib import Path
import re
import shutil
import tempfile

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / 'Assets/Scenes/KEYBOARD KAMIKAZE 1.unity'
DOC = re.compile(r'^--- !u!(\d+) &(-?\d+)([^\n]*)\n(.*?)(?=^--- !u!|\Z)', re.M | re.S)
LOCAL = re.compile(r'\{fileID: (-?\d+)\}')
MOD = re.compile(r'^    - target: .*?(?=^    - target:|^    m_RemovedComponents:)', re.M | re.S)
PLAYER = 'ae9f0c9d1f0ce40d9aeaa86d79966d63'
ZOOM = '176f4bea8438b4dfb9a853107dc54980'
ORBIT = '55cdd8772b4944a8910238a16355530d'
MISSION = '5486a33924cdb40fdaec89602c8f10d0'
TMP = 'f4688fdb7df04437aeb418b961361dc5'
RAW_IMAGE = '1344c3c82d62a2a41a3576d8abb8e3ea'
UI_ROOTS = ('Canvas', 'DialogueCanvas', 'MinimapCanvas')
ALIASES = {'BottomContainer': 'AbilityUI', 'fpsText (TMP)': 'FPSText'}
STARTUP_GATES = {'Canvas', 'TopContainer', 'BottomContainer', 'DialogueCanvas',
                 'MinimapCanvas', 'switchCameraButton'}


def field(text, name):
    match = re.search(r'^  ' + re.escape(name) + r': (.*?)(?=^  [A-Za-z_]|\Z)', text, re.M | re.S)
    return match.group(1).rstrip('\n') if match else None


def set_field(text, name, value):
    pattern = re.compile(r'^  ' + re.escape(name) + r': .*?(?=^  [A-Za-z_]|\Z)', re.M | re.S)
    line = '  ' + name + ': ' + value + '\n'
    return pattern.sub(lambda _: line, text, count=1) if pattern.search(text) else text + line


def reference(text, name):
    value = field(text, name)
    return re.search(r'fileID: (-?\d+)', value)[1] if value is not None else None


class Scene:
    def __init__(self, path, text=None):
        self.path = Path(path)
        self.text = self.path.read_text() if text is None else text
        matches = list(DOC.finditer(self.text))
        self.prefix = self.text[:matches[0].start()]
        self.blocks = {m[2]: (m[1], m[3], m[4]) for m in matches}
        assert len(self.blocks) == len(matches), f'Duplicate fileIDs in {path}'
        self.names = {k: field(t, 'm_Name') for k, (ty, _, t) in self.blocks.items() if ty == '1' and field(t, 'm_Name') is not None}
        self.components = {k: re.findall(r'component: \{fileID: (-?\d+)', t) for k, (ty, _, t) in self.blocks.items() if ty == '1'}
        self.transforms = {k: reference(t, 'm_GameObject') for k, (ty, _, t) in self.blocks.items() if ty in ('4', '224') and field(t, 'm_GameObject') is not None}
        self.go_transform = {g: k for k, g in self.transforms.items()}
        self.parent = {k: reference(self.blocks[k][2], 'm_Father') or '0' for k in self.transforms}

    def key(self, k):
        ty, _, text = self.blocks[k]
        guid = re.search(r'm_Script: .*guid: (\w+)', text)
        return guid[1] if guid else ty

    def scripts(self, guid):
        return [k for k in self.blocks if self.key(k) == guid]

    def one_script(self, guid):
        values = self.scripts(guid)
        assert len(values) == 1, (self.path.name, guid, values)
        return values[0]

    def children(self, k):
        text = self.blocks[k][2]
        match = re.search(r'm_Children:(.*?)  m_Father:', text, re.S)
        return re.findall(r'fileID: (-?\d+)', match[1]) if match else []

    def subtree(self, k):
        yield k
        for child in self.children(k):
            assert child in self.transforms, (self.path.name, 'Unsupported UI prefab child', child)
            yield from self.subtree(child)

    def roots(self):
        result = []
        for name in UI_ROOTS:
            candidates = [self.go_transform[g] for g, n in self.names.items() if n == name and
                          any(self.blocks[c][0] == '223' for c in self.components[g])]
            if name == 'Canvas' and len(candidates) > 1:
                candidates = [k for k in candidates if self.names.get(self.transforms.get(self.parent[k])) == 'CANVASES']
            assert len(candidates) == 1, (self.path.name, name, candidates)
            result.append(candidates[0])
        return result

    def ui_ids(self):
        result = set()
        for root in self.roots():
            for k in self.subtree(root):
                go = self.transforms[k]
                result.add(go)
                result.update(self.components[go])
        return result

    def missing(self):
        return {r for _, _, t in self.blocks.values() for r in LOCAL.findall(t) if r != '0' and r not in self.blocks}


def remap(text, mapping):
    return LOCAL.sub(lambda m: '{fileID: ' + mapping.get(m[1], m[1]) + '}', text)


def upsert_mod(text, component, guid, name, value='', object_id='0'):
    replacement = (f'    - target: {{fileID: {component}, guid: {guid}, type: 3}}\n'
                   f'      propertyPath: {name}\n      value: {value}\n'
                   f'      objectReference: {{fileID: {object_id}}}\n')
    for match in MOD.finditer(text):
        block = match[0]
        if re.search(r'- target: \{fileID: ' + re.escape(component) + r',', block) and f'      propertyPath: {name}\n' in block:
            # Retain original formatting if the effective value already agrees.
            old_value = re.search(r'^      value: (.*)$', block, re.M)[1]
            old_ref = re.search(r'^      objectReference: \{fileID: (-?\d+)\}', block, re.M)
            if old_value == str(value) and old_ref is not None and old_ref[1] == object_id:
                return text
            return text[:match.start()] + replacement + text[match.end():]
    marker = '    m_RemovedComponents:'
    assert marker in text
    return text.replace(marker, replacement + marker, 1)


def synchronize(source, target):
    source_ui, target_ui = source.ui_ids(), target.ui_ids()
    mapping, used = {}, set()
    allocated = set(target.blocks)

    def allocate(preferred):
        if preferred not in allocated:
            allocated.add(preferred)
            return preferred
        candidate = int(preferred) + 940000000000000000
        while str(candidate) in allocated:
            candidate += 1
        allocated.add(str(candidate))
        return str(candidate)

    def bind(a, b):
        assert a not in mapping or mapping[a] == b
        assert b not in used, (target.path.name, 'UI mapping collision', a, b)
        mapping[a] = b
        used.add(b)

    for source_root, target_root in zip(source.roots(), target.roots()):
        old_nodes = list(target.subtree(target_root))
        for k in source.subtree(source_root):
            go = source.transforms[k]
            name = source.names[go]
            existing = None
            if k == source_root:
                existing = target_root
            elif k in old_nodes and k not in used and target.names[target.transforms[k]] in (name, ALIASES.get(name)):
                existing = k
            else:
                parent = mapping.get(source.parent[k])
                candidates = [n for n in old_nodes if n not in used and
                              target.names[target.transforms[n]] in (name, ALIASES.get(name))]
                siblings = [n for n in candidates if target.parent[n] == parent]
                candidates = siblings or candidates
                if len(candidates) > 1:
                    labels = [field(source.blocks[c][2], 'm_text') for c in source.components[go] if source.key(c) == TMP]
                    if labels:
                        matching_labels = [n for n in candidates if any(target.key(c) == TMP and
                            field(target.blocks[c][2], 'm_text') == labels[0] for c in target.components[target.transforms[n]])]
                        candidates = matching_labels or candidates
                # A unique name may move to a new parent (the zoom control).
                if len(candidates) == 1:
                    existing = candidates[0]
            if existing is None:
                bind(k, allocate(k))
                bind(go, allocate(go))
                for c in source.components[go]:
                    if c != k:
                        bind(c, allocate(c))
            else:
                target_go = target.transforms[existing]
                bind(k, existing)
                bind(go, target_go)
                available = defaultdict(list)
                for c in target.components[target_go]:
                    if c != existing:
                        available[target.key(c)].append(c)
                for c in source.components[go]:
                    if c == k:
                        continue
                    choices = available[source.key(c)]
                    bind(c, choices.pop(0) if choices else allocate(c))
        # Root parent ownership belongs to the destination level.
        mapping[source.parent[source_root]] = target.parent[target_root]

    # Resolve every external UI binding by its component identity, including the
    # unpacked GHOSTS player and the alternate GENESIS prefab instance.
    external = {r for k in source_ui for r in LOCAL.findall(source.blocks[k][2]) if r != '0' and r not in source_ui}
    for r in external:
        if r in mapping:
            continue
        if r in target.blocks and source.key(r) == target.key(r):
            mapping[r] = r
        else:
            mapping[r] = target.one_script(source.key(r))

    player = target.one_script(PLAYER)
    zoom = target.one_script(ZOOM)
    camera = next(k for k, (ty, _, t) in target.blocks.items() if ty == '20' and
                  field(target.blocks[reference(t, 'm_GameObject')][2], 'm_TagString') == 'MainCamera')
    camera_go = reference(target.blocks[camera][2], 'm_GameObject')
    camera_transform = target.go_transform[camera_go]
    orbit = target.scripts(ORBIT)
    orbit = orbit[0] if orbit else allocate(source.one_script(ORBIT))
    mapping[source.one_script(ORBIT)] = orbit
    mapping[source.one_script(PLAYER)] = player
    mapping[source.one_script(ZOOM)] = zoom
    source_camera_go = reference(source.blocks[source.one_script(ORBIT)][2], 'm_GameObject')
    mapping[source_camera_go] = camera_go
    mapping[source.go_transform[source_camera_go]] = camera_transform

    output = {k: value for k, value in target.blocks.items() if k not in target_ui}
    for k in source_ui:
        ty, suffix, text = source.blocks[k]
        text = remap(text, mapping)
        destination = mapping[k]
        if destination in target.blocks:
            old = target.blocks[destination][2]
            # Keep scene startup gates and scene-authored dynamic copy/bindings.
            if ty == '1' and source.names[k] in STARTUP_GATES:
                text = set_field(text, 'm_IsActive', field(old, 'm_IsActive'))
            if source.key(k) == TMP:
                source_go = reference(source.blocks[k][2], 'm_GameObject')
                if source.names[source_go] in ('KillText', 'ObjectiveText', 'DIALOGUE', 'NPC_Name', 'fpsText (TMP)'):
                    text = set_field(text, 'm_text', field(old, 'm_text'))
            if source.key(k) == RAW_IMAGE:
                text = set_field(text, 'm_Texture', field(old, 'm_Texture'))
        output[destination] = (ty, suffix, text)

    # Old standalone zoom parents become the moved zoom button for intro/tutorial
    # visibility events. All other retired ability visuals lose their references.
    zoom_go = mapping['977705928']
    redirects = {}
    for go, name in target.names.items():
        if name == 'CameraSwitch' and go in target_ui:
            redirects[go] = zoom_go
            redirects[target.go_transform[go]] = mapping['977705929']
            ty, suffix, text = output[zoom_go]
            output[zoom_go] = (ty, suffix, set_field(text, 'm_IsActive', field(target.blocks[go][2], 'm_IsActive')))
    removed = target_ui - set(output)
    redirects.update({k: '0' for k in removed if k not in redirects})
    for k, (ty, suffix, text) in list(output.items()):
        output[k] = (ty, suffix, remap(text, redirects))

    # Add the direct camera driver without copying camera positions, clipping,
    # scene objects, virtual camera targets, or player spawn transforms.
    orbit_text = remap(source.blocks[source.one_script(ORBIT)][2], mapping)
    output[orbit] = ('114', '', orbit_text)
    ty, suffix, text = output[camera_go]
    if orbit not in re.findall(r'component: \{fileID: (-?\d+)', text):
        text = text.replace('  m_Layer:', f'  - component: {{fileID: {orbit}}}\n  m_Layer:', 1)
    output[camera_go] = (ty, suffix, text)

    def configure(component_id, settings):
        ty, suffix, component = output[component_id]
        corresponding = re.search(r'm_CorrespondingSourceObject: \{fileID: (-?\d+), guid: (\w+)', component)
        if corresponding:
            instance_id = reference(component, 'm_PrefabInstance')
            it, isu, instance = output[instance_id]
            for name, (value, obj) in settings.items():
                instance = upsert_mod(instance, corresponding[1], corresponding[2], name, value, obj)
            output[instance_id] = (it, isu, instance)
        else:
            for name, (value, obj) in settings.items():
                component = set_field(component, name, '{fileID: ' + obj + '}' if obj != '0' else str(value))
            output[component_id] = (ty, suffix, component)

    configure(player, {
        'enableClickToMove': ('0', '0'), 'joystick': ('', mapping['1338986395']),
        'movementCamera': ('', camera_transform), 'enablePairedTakedowns': ('1', '0'),
        'manualRearAttackAngle': ('160', '0'), 'manualTakedownExtraReach': ('1.25', '0'),
    })
    configure(zoom, {
        'directOrbit': ('', orbit), 'zoomValue': ('', mapping['627919829']),
        'secondZoom': ('73', '0'), 'zoom1xActivator': ('', mapping['456489348']),
        'zoom2xActivator': ('', mapping['811129672']),
    })
    presenter = mapping['9234681501']
    for k in target.scripts(MISSION):
        ty, suffix, text = output[k]
        output[k] = (ty, suffix, set_field(text, 'presentation', '{fileID: ' + presenter + '}'))

    # Prefab menus share their artwork already. Bring scene-specific layout
    # overrides forward while retaining level labels and all gameplay callbacks.
    visual_property = re.compile(r'^m_(?:AnchoredPosition|AnchorMin|AnchorMax|SizeDelta|Pivot|LocalScale|fontSize|fontSizeBase|fontColor|Color|Sprite)(?:\.|$)')
    for _, (ty, _, text) in source.blocks.items():
        if ty != '1001' or not any(n in text for n in ('value: PauseCanvas\n', 'value: MissionCompleteCanvas\n', 'value: GamOverCanvas\n')):
            continue
        guid = re.search(r'm_SourcePrefab: .*guid: (\w+)', text)[1]
        instances = [k for k, (ct, _, t) in target.blocks.items() if ct == '1001' and re.search(r'm_SourcePrefab: .*guid: ' + guid, t)]
        assert len(instances) == 1, (target.path.name, 'Menu prefab', guid)
        k = instances[0]
        ct, su, old = output[k]
        for match in MOD.finditer(text):
            prop = re.search(r'propertyPath: (.*)', match[0])[1]
            if not visual_property.match(prop):
                continue
            asset_id = re.search(r'target: \{fileID: (-?\d+)', match[0])[1]
            value = re.search(r'^      value: (.*)$', match[0], re.M)[1]
            obj = re.search(r'^      objectReference: \{fileID: (-?\d+)\}', match[0], re.M)
            if obj:
                old = upsert_mod(old, asset_id, guid, prop, value, obj[1])
        output[k] = (ct, su, old)

    tutorials = {
        'Tap-To-MoveTutorial': 'Drag the left joystick to move. Drag an empty area on the right to look around.',
        'Tap-To-MoveTutorial_2': 'Approach an enemy from behind. When TAKEDOWN glows, tap it to perform the selected skill.',
        'AbilityTutorial_Tutorial': 'Hold TAKEDOWN to choose a skill. Drag onto a skill and release to select it.',
        'cameraTutorial': 'Tap 1x / 2x to change the view. Drag an empty area on the right to look around.',
    }
    tutorial_changes = 0
    for k in target.transforms:
        go = target.transforms[k]
        parent_name = target.names.get(target.transforms.get(target.parent[k]))
        if parent_name in tutorials:
            for c in target.components.get(go, []):
                if c in output and target.key(c) == TMP:
                    ty, suffix, text = output[c]
                    updated = set_field(text, 'm_text', tutorials[parent_name])
                    tutorial_changes += updated != text
                    output[c] = (ty, suffix, updated)

    # Keep original document ordering; insert new documents before SceneRoots.
    ordered = []
    new_keys = sorted(set(output) - set(target.blocks), key=int)
    inserted = False
    for k in target.blocks:
        if target.blocks[k][0] == '1660057539':
            ordered.extend(new_keys)
            inserted = True
        if k in output:
            ordered.append(k)
    if not inserted:
        ordered.extend(new_keys)
    result = target.prefix + ''.join(f'--- !u!{output[k][0]} &{k}{output[k][1]}\n{output[k][2]}' for k in ordered)
    migrated = Scene(target.path, result)
    new_missing = migrated.missing() - target.missing()
    assert not new_missing, (target.path.name, 'New dangling references', new_missing,
        [(k, t[:1300]) for k, (_, _, t) in migrated.blocks.items() if new_missing.intersection(LOCAL.findall(t))])
    for source_id in source_ui:
        destination = mapping[source_id]
        assert destination in migrated.blocks
        if source_id in source.transforms:
            assert set(migrated.children(destination)) == {mapping[c] for c in source.children(source_id)}
            for child in migrated.children(destination):
                assert migrated.parent[child] == destination
    # These scene-specific values must survive byte-for-byte.
    for k in target.scripts(MISSION):
        for name in ('Objectives', 'timer', 'onStart', 'onComplete'):
            assert field(target.blocks[k][2], name) == field(migrated.blocks[k][2], name), (target.path.name, k, name)
    for k, (ty, _, t) in target.blocks.items():
        if field(t, 'totalKills') is not None:
            assert field(t, 'totalKills') == field(migrated.blocks[k][2], 'totalKills')
    return result, {'scene': target.path.name, 'changed': result != target.text,
                    'ui_objects': len(source_ui), 'added_documents': len(new_keys),
                    'retired_documents': len(removed), 'tutorial_text_updates': tutorial_changes,
                    'mission_stages': len(target.scripts(MISSION)), 'player': player,
                    'unpacked_player': 'stripped' not in target.blocks[player][1],
                    'sha256_before': hashlib.sha256(target.text.encode()).hexdigest(),
                    'sha256_after': hashlib.sha256(result.encode()).hexdigest()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--check', action='store_true')
    parser.add_argument('--report', default='/private/tmp/lt-ahmed-ui-rollout-report.json')
    args = parser.parse_args()
    assert not (args.apply and args.check)
    source = Scene(SOURCE)
    targets = [p for p in sorted(SOURCE.parent.glob('*.unity')) if p.stem.isupper() and p != SOURCE]
    prepared = []
    for path in targets:
        target = Scene(path)
        updated, report = synchronize(source, target)
        # Reruns must be stable before any destination is written.
        repeated, _ = synchronize(source, Scene(path, updated))
        assert repeated == updated, (path.name, 'Non-idempotent migration')
        prepared.append((path, updated, report))
        print(f"{'UPDATE' if report['changed'] else 'MATCH '} {path.name}", flush=True)
    backup = None
    if args.apply:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-ui-rollout-before-', dir='/private/tmp'))
        for path, updated, report in prepared:
            if report['changed']:
                shutil.copy2(path, backup / path.name)
                path.write_text(updated)
        shutil.copy2(SOURCE, backup / SOURCE.name)
    summary = {'source': str(SOURCE.relative_to(ROOT)), 'matching_scenes': len(targets) + 1,
               'destinations': len(targets), 'changed': sum(r['changed'] for _, _, r in prepared),
               'backup': str(backup) if backup else None,
               'validation': 'No new dangling local references; mission text, timers, events and kill counts preserved; UI hierarchy and idempotence checked.',
               'scenes': [r for _, _, r in prepared]}
    Path(args.report).write_text(json.dumps(summary, indent=2) + '\n')
    print(json.dumps({k: v for k, v in summary.items() if k != 'scenes'}, indent=2))
    if args.check and summary['changed']:
        raise SystemExit(1)


if __name__ == '__main__':
    main()
