#!/usr/bin/env python3
"""Install the native prefab built in the isolated login validation project."""
from pathlib import Path
import re
import shutil
import uuid
from menu_scene_yaml import set_field
from sync_gameplay_ui import Scene

ROOT = Path(__file__).resolve().parent.parent
GENERATED = Path('/private/tmp/lt-ahmed-login-validation/Assets/UI/LoginScreen.prefab')
DEST = ROOT / 'Assets/UI/LoginScreen.prefab'
DEST.parent.mkdir(parents=True, exist_ok=True)
for suffix in ('', '.meta'):
    shutil.copy2(str(GENERATED) + suffix, str(DEST) + suffix)
folder_meta = DEST.parent.with_suffix('.meta')
if not folder_meta.exists():
    folder_meta.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
prefab = Scene(DEST)
prefab_guid = re.search(r'^guid: (\w+)', Path(str(DEST) + '.meta').read_text(), re.M)[1]
root = next(k for k in prefab.transforms if prefab.parent[k] == '0')
scene = Scene(ROOT / 'Assets/Scenes/Login_Screen.unity')
missing_before = scene.missing()

def update(block_id, fields):
    ty, suffix, text = scene.blocks[block_id]
    for field, value in fields.items(): text = set_field(text, field, value)
    scene.blocks[block_id] = (ty, suffix, text)

# The new Google button lives in the same responsive panel as email and guest.
# Keep the GoogleLogin service and retire its old image button and loading overlay.
update('836724824', {'m_IsActive': '0'})
update('1027701415', {'loadingBar': '{fileID: 0}', 'signInWithGoogleButton': '{fileID: 0}'})
instance, transform = '1909200001', '1909200002'
assert instance not in scene.blocks or prefab_guid in scene.blocks[instance][2], 'Reserved login prefab ID is already in use'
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
update(roots, {'m_Roots': re.sub(r'\n  - \{fileID: ' + transform + r'\}', '',
    re.search(r'  m_Roots:(.*)', scene.blocks[roots][2], re.S)[1]).rstrip() + '\n  - {fileID: ' + transform + '}'})
# Keep SceneRoots last, as emitted by Unity.
ordered = [k for k in scene.blocks if k != roots] + [roots]
text = scene.prefix + ''.join(f'--- !u!{scene.blocks[k][0]} &{k}{scene.blocks[k][1]}\n{scene.blocks[k][2].rstrip(chr(10))}\n' for k in ordered)
updated = Scene(scene.path, text=text)
assert not (updated.missing() - missing_before), updated.missing() - missing_before
scene.path.write_text(text)
print('Installed LoginScreen prefab; integrated Google sign-in and disabled the legacy image button.')

# Import the actual scene's auth/UI objects natively without copying its large 3D world.
fixture = GENERATED.parents[2]
keep = {instance, transform, roots}
for game_object in ('113725215', '1027701412', '1327340976', '2126201938', '836724824', '970379035'):
    keep.add(game_object)
    keep.update(updated.components[game_object])
fixture_blocks = {}
for key in keep:
    ty, suffix, body = updated.blocks[key]
    if key == '2126201942': body = set_field(body, 'm_Children', '\n  - {fileID: 836724825}')
    if key == '1027701415': body = set_field(body, 'loadingBar', '{fileID: 0}')
    if key == roots:
        body = set_field(body, 'm_Roots', '\n' + ''.join('  - {fileID: ' + k + '}\n' for k in
            ('113725217', '1027701414', '1327340979', '2126201942', transform)).rstrip())
    fixture_blocks[key] = (ty, suffix, body)
fixture_scene = fixture / 'Assets/Scenes/LoginSceneIntegration.unity'
fixture_scene.write_text(updated.prefix + ''.join(f'--- !u!{ty} &{key}{suffix}\n{body.rstrip(chr(10))}\n'
    for key, (ty, suffix, body) in fixture_blocks.items()))
sprite = ROOT / 'Assets/Sprites/Frame 709 (1).png'
target = fixture / sprite.relative_to(ROOT)
target.parent.mkdir(parents=True, exist_ok=True)
for suffix in ('', '.meta'): shutil.copy2(str(sprite) + suffix, str(target) + suffix)
