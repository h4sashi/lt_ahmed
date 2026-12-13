#!/usr/bin/env python3
"""Install the profile popup and first-login username modal into Game_Menu."""
from pathlib import Path
import re
import shutil
from sync_gameplay_ui import Scene, reference
from menu_scene_yaml import set_field

ROOT = Path(__file__).resolve().parent.parent
FIXTURE = Path('/private/tmp/lt-ahmed-login-validation')
SOURCE = FIXTURE / 'Assets/UI/PlayerIdentity.prefab'
DEST = ROOT / 'Assets/UI/PlayerIdentity.prefab'
for suffix in ('', '.meta'):
    shutil.copy2(str(SOURCE) + suffix, str(DEST) + suffix)
prefab = Scene(DEST)
prefab_guid = re.search(r'^guid: (\w+)', Path(str(DEST) + '.meta').read_text(), re.M)[1]
root = next(k for k in prefab.transforms if prefab.parent[k] == '0')
scene = Scene(ROOT / 'Assets/Scenes/Game_Menu.unity')
missing_before = scene.missing()
instance, transform = '1909210001', '1909210002'
assert instance not in scene.blocks or prefab_guid in scene.blocks[instance][2], 'Reserved identity UI ID is already in use'
if instance not in scene.blocks:
    scene.blocks[instance] = ('1001', '', f'''PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: 0}}
    m_Modifications: []
    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {prefab_guid}, type: 3}}
''')
scene.blocks[transform] = ('224', ' stripped', f'''RectTransform:
  m_CorrespondingSourceObject: {{fileID: {root}, guid: {prefab_guid}, type: 3}}
  m_PrefabInstance: {{fileID: {instance}}}
  m_PrefabAsset: {{fileID: 0}}
''')
roots = next(k for k, (ty, _, _) in scene.blocks.items() if ty == '1660057539')
ty, suffix, body = scene.blocks[roots]
root_entries = re.search(r'  m_Roots:(.*)', body, re.S)[1]
root_entries = re.sub(r'\n  - \{fileID: ' + transform + r'\}', '', root_entries).rstrip()
scene.blocks[roots] = (ty, suffix, set_field(body, 'm_Roots', root_entries + '\n  - {fileID: ' + transform + '}'))
ordered = [k for k in scene.blocks if k != roots] + [roots]
content = scene.prefix + ''.join(f'--- !u!{scene.blocks[k][0]} &{k}{scene.blocks[k][1]}\n{scene.blocks[k][2].rstrip(chr(10))}\n' for k in ordered)
assert not (Scene(scene.path, text=content).missing() - missing_before), 'Identity installation introduced a broken reference'
scene.path.write_text(content)
# Native import fixture uses the exact instance and stripped root written into the real scene.
root_body = set_field(scene.blocks[roots][2], 'm_Roots', '\n  - {fileID: ' + transform + '}')
fixture_blocks = {instance: scene.blocks[instance], transform: scene.blocks[transform], roots: (ty, suffix, root_body)}
(FIXTURE / 'Assets/Scenes/IdentitySceneIntegration.unity').write_text(scene.prefix + ''.join(
    f'--- !u!{kind} &{key}{suf}\n{text.rstrip(chr(10))}\n' for key, (kind, suf, text) in fixture_blocks.items()))
print('Installed PlayerIdentity prefab into Game_Menu; existing menu objects, overrides and bindings retained.')

# Migrate only registration's username label, hint and limit. Preserve all authored styling and IDs.
login = Scene(ROOT / 'Assets/UI/LoginScreen.prefab')
controller = login.one_script('9fdcf9bd522704e6a9e4f98719072942')
input_id = reference(login.blocks[controller][2], 'registerUsernameInputField')
placeholder = reference(login.blocks[input_id][2], 'm_Placeholder')
caption_go = next(key for key, name in login.names.items() if name == 'Display Name Label')
caption = next(key for key in login.components[caption_go] if login.key(key) == 'f4688fdb7df04437aeb418b961361dc5')
for key, field, value in ((input_id, 'm_CharacterLimit', '20'),
                          (placeholder, 'm_text', '3-20 letters, numbers or _'),
                          (caption, 'm_text', 'USERNAME / PLAYER ID')):
    kind, suffix, body = login.blocks[key]
    login.blocks[key] = (kind, suffix, set_field(body, field, value))
login.path.write_text(login.prefix + ''.join(f'--- !u!{kind} &{key}{suf}\n{body.rstrip(chr(10))}\n'
    for key, (kind, suf, body) in login.blocks.items()))
for suffix in ('', '.meta'):
    shutil.copy2(str(login.path) + suffix, str(FIXTURE / 'Assets/UI/LoginScreen.prefab') + suffix)
