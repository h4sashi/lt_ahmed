#!/usr/bin/env python3
"""Connect the authored Game_Menu redesign, preserving legacy submenu events and art."""
import argparse
from pathlib import Path
import re
import shutil
import tempfile
import uuid
from sync_gameplay_ui import Scene, reference
from menu_scene_yaml import field, set_field

ROOT = Path(__file__).resolve().parent.parent
PATH = ROOT / 'Assets/Scenes/Game_Menu.unity'
BUTTON = '4e29b1a8efbd4b44bb3f3716e73f07ff'
MANAGER = '162049794'
NEW_BUTTON = '1909010002'


def prepare():
    for name in ('MenuCampaignProgress', 'TacticalMenuFeedback', 'MenuResponsiveLayout'):
        path = ROOT / f'Assets/Scripts/{name}.cs.meta'
        if not path.exists():
            path.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
    s = Scene(PATH)
    blocks = dict(s.blocks)
    def update(k, name, value):
        ty, suffix, body = blocks[k]
        blocks[k] = (ty, suffix, set_field(body, name, value))
    def calls(action):
        return f'''\n    m_PersistentCalls:
      m_Calls:
      - m_Target: {{fileID: {MANAGER}}}
        m_TargetAssemblyTypeName: NewMenuManager, Assembly-CSharp
        m_MethodName: OnAction
        m_Mode: 5
        m_Arguments:
          m_ObjectArgument: {{fileID: 0}}
          m_ObjectArgumentAssemblyTypeName: UnityEngine.Object, UnityEngine
          m_IntArgument: 0
          m_FloatArgument: 0
          m_StringArgument: {action}
          m_BoolArgument: 0
        m_CallState: 2'''
    actions = {
        '1468492098': 'NewGame', '634229901': 'Continue', '1998850781': 'Missions',
        '1422663344': 'Character', '2045864231': 'Shop', '1498358927': 'FeaturedMission',
        '729850583': 'Shop', '682084748': 'Challenges', '1500097768': 'Settings',
        '1648347066': 'Character0', '1719141787': 'Character1', '2123992166': 'Character2',
        '1874146490': 'Shop', '125977310': 'Character', '254159690': 'Settings',
        '383517123': 'Back', '2080627730': 'Back', '1122974629': 'Back',
        '695448045': 'Back', '1964974238': 'Back', '1337254372': 'SaveSettings',
        '1484192649': 'LoadMission', '181860110': 'Back',
    }
    for go, action in actions.items():
        button = next(k for k in s.components[go] if s.key(k) == BUTTON)
        update(button, 'm_OnClick', calls(action))
    # Make the large Character Select card work as well as its three nested portraits.
    card = '354864561'
    if NEW_BUTTON not in blocks:
        source = blocks['729850585'][2]
        source = set_field(source, 'm_GameObject', '{fileID: ' + card + '}')
        source = set_field(source, 'm_TargetGraphic', '{fileID: ' + next(k for k in s.components[card] if s.key(k) == 'fe87c0e1cc204ed48ad3b37840f39efc') + '}')
        blocks[NEW_BUTTON] = ('114', '', source)
        ty, suf, body = blocks[card]
        body = body.replace('  m_Layer:', f'  - component: {{fileID: {NEW_BUTTON}}}\n  m_Layer:', 1)
        blocks[card] = (ty, suf, body)
    update(NEW_BUTTON, 'm_OnClick', calls('Character'))
    update(NEW_BUTTON, 'm_Name', '')
    # Transparent/decorative graphics must not swallow presses on their parent card.
    for root in ('1307162224', '1218663199', '525193321'):
        for tr in s.subtree(s.go_transform[root]):
            go = s.transforms[tr]
            has_button = any(s.key(c) == BUTTON for c in s.components[go]) or go == card
            for c in s.components[go]:
                if field(blocks[c][2], 'm_RaycastTarget') is not None:
                    update(c, 'm_RaycastTarget', '1' if has_button else '0')
    script_guid = re.search(r'guid: (\w+)', (ROOT / 'Assets/Scripts/Hanzo/NewMenuManager.cs.meta').read_text())[1]
    if MANAGER in s.blocks:
        old_go = reference(s.blocks[MANAGER][2], 'm_GameObject')
        if old_go != '2126201938':
            ty, suffix, body = blocks[old_go]
            blocks[old_go] = (ty, suffix, body.replace(f'  - component: {{fileID: {MANAGER}}}\n', ''))
    blocks[MANAGER] = ('114', '', f'''MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 2126201938}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  menu: {{fileID: 162049790}}
  characters: {{fileID: 162049789}}
  weapons: {{fileID: 162049792}}
  missions: {{fileID: 162049793}}
  leftMenu: {{fileID: 1307162225}}
  bottomCards: {{fileID: 1218663200}}
  featuredMission: {{fileID: 525193322}}
  header: {{fileID: 1279374506}}
  legacyHome:
  - {{fileID: 74833696}}
  - {{fileID: 1642784580}}
  - {{fileID: 563478064}}
  - {{fileID: 5811596311561023922}}
  - {{fileID: 840349167}}
  - {{fileID: 1476172231}}
  legacySections:
  - {{fileID: 1672544248}}
  - {{fileID: 1104223282}}
  - {{fileID: 2023068870}}
  - {{fileID: 1965452380}}
  legacyTitles:
  - {{fileID: 1761408048}}
  - {{fileID: 636794075}}
  - {{fileID: 1164154680}}
  - {{fileID: 766129962}}
  - {{fileID: 2059120942}}
  - {{fileID: 383517123}}
  - {{fileID: 2080627730}}
  - {{fileID: 695448045}}
  - {{fileID: 1122974629}}
  settingsPanel: {{fileID: 2023068871}}
  selectedPortraits:
  - {{fileID: 204652735}}
  - {{fileID: 1344343928}}
  - {{fileID: 609982811}}
  characterName: {{fileID: 350527726}}
  featuredMissionScene: PAPER TRAIL PROTOCOL
  transitionDuration: 0.22
  reducedMotion: 0
''')
    # Retain reference styling and inspector-authored presentation fields.
    for name in ('menuBackdrop', 'interfaceFont', 'featuredTitle', 'featuredBody', 'featuredMissionDescription'):
        value = field(s.blocks[MANAGER][2], name)
        if value is not None:
            ty, suffix, body = blocks[MANAGER]
            blocks[MANAGER] = (ty, suffix, set_field(body, name, value))
    canvas_go = blocks['2126201938']
    if f'component: {{fileID: {MANAGER}}}' not in canvas_go[2]:
        blocks['2126201938'] = (canvas_go[0], canvas_go[1], canvas_go[2].replace('  m_Layer:', f'  - component: {{fileID: {MANAGER}}}\n  m_Layer:', 1))
    scaler = next(k for k in s.components['2126201938'] if s.key(k) == '0cd44c1031e13a943bb63640046fad76')
    update(scaler, 'm_ReferenceResolution', '{x: 2560, y: 1440}')
    update(scaler, 'm_ScreenMatchMode', '0')
    update(scaler, 'm_MatchWidthOrHeight', '1')
    update('2126201942', 'm_LocalScale', '{x: 1, y: 1, z: 1}')
    update('162049790', 'm_Enabled', '0')
    output = s.prefix + ''.join(f'--- !u!{ty} &{k}{suffix}\n{body.rstrip()}\n' for k, (ty, suffix, body) in blocks.items())
    result = Scene(PATH, output)
    assert not (result.missing() - s.missing()), 'New local references are missing'
    assert len(result.scripts(script_guid)) == 1, (script_guid, result.scripts(script_guid), result.blocks.get(MANAGER))
    for k in (MANAGER, NEW_BUTTON, *(next(c for c in s.components[go] if s.key(c) == BUTTON) for go in actions)):
        keys = re.findall(r'^  (\w+):', result.blocks[k][2], re.M)
        assert len(keys) == len(set(keys)), ('Duplicate serialized field', k)
    # Preserve every legacy UnityEvent exactly; adapters only change the button entry points.
    for event in re.findall(r'^  (_trigger\w+):', s.blocks['162049790'][2], re.M):
        assert field(result.blocks['162049790'][2], event) == field(s.blocks['162049790'][2], event)
    for k in s.blocks:
        if k not in blocks: raise AssertionError('Removed existing scene object: ' + k)
    return output, len(actions) + 1

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    output, count = prepare()
    changed = output != PATH.read_text()
    if args.check and changed: raise SystemExit('Scene needs menu wiring')
    if args.apply and changed:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-menu-before-')) / PATH.name
        shutil.copy2(PATH, backup)
        PATH.write_text(output)
        print('Backup:', backup)
    print(f'{count} menu button bindings; scene ' + ('needs update' if changed and not args.apply else 'is wired'))
