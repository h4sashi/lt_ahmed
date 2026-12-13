#!/usr/bin/env python3
"""Extract the actual menu UI, scene events and selector data into an isolated Unity fixture.
World meshes, login/network services and legacy Animator clips are excluded.
"""
from pathlib import Path
import json
import re
import shutil
from sync_gameplay_ui import Scene, reference, remap
from menu_scene_yaml import field, set_field

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-takedown-validation')
assert (PROJECT / 'Assets/Plugins/CinemachineRuntime').exists(), 'Run prepare_player_controls_validation.py once first'

def guid(path):
    return re.search(r'^guid: (\w+)', Path(str(path) + '.meta').read_text(), re.M)[1]

scripts = ['PlayableCharacterCatalog', 'PlayerScript', 'PlayerHealth', 'WeaponActivator', 'MenuSelect', 'MissionSelector', 'CharacterSelector', 'CharacterActivator', 'HandWeaponGrip', 'HandWeaponGripCatalog', 'WeaponSelector', 'CurrencyManager', 'SpringBoneRig', 'SpringBoneProfile',
           'GfxSettings', 'SettingsManager', 'SoundManager', 'MenuCampaignProgress', 'TacticalMenuFeedback', 'MenuResponsiveLayout', 'Hanzo/NewMenuManager', 'CharacterSelectionScreen', 'CharacterModelPreview', 'CharacterArtworkMask', 'CharacterScreenVeil']
allowed = set()
for name in scripts:
    source = ROOT / f'Assets/Scripts/{name}.cs'
    allowed.add(guid(source))
    dest = PROJECT / 'Assets/Scripts' / source.name
    for suffix in ('', '.meta'): shutil.copy2(str(source) + suffix, str(dest) + suffix)
for folder in ('LtAhmedSettingsUI', 'LtAhmedControlsUI', 'LtAhmedMainMenuUI', 'LtAhmedPauseUI', 'LtAhmedTakedownsUI'):
    for source in (ROOT / 'Assets' / folder / 'Runtime').glob('*.cs'):
        if source.name == 'MainMenuGameBridge.cs': continue  # Login/rewards SDKs are outside this fixture.
        allowed.add(guid(source))
        dest = PROJECT / source.relative_to(ROOT)
        dest.parent.mkdir(parents=True, exist_ok=True)
        for suffix in ('', '.meta'): shutil.copy2(str(source) + suffix, str(dest) + suffix)
# The shared menu controller and wallet now depend on the account reward runtime.
for source in (ROOT / 'Assets/LtAhmedDailyRewardsUI/Runtime').glob('*.cs'):
    dest = PROJECT / source.relative_to(ROOT); dest.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'): shutil.copy2(str(source) + suffix, str(dest) + suffix)
for source in (ROOT / 'Library/ScriptAssemblies/PlayFab.dll',
               next((ROOT / 'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll'))):
    dest = PROJECT / 'Assets/Plugins' / source.name; dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, dest)
for package in ('com.unity.ugui@*', 'com.unity.cinemachine@*'):
    cache = next((ROOT / 'Library/PackageCache').glob(package))
    for meta in cache.rglob('*.cs.meta'):
        match = re.search(r'^guid: (\w+)', meta.read_text(), re.M)
        if match: allowed.add(match[1])

scene = Scene(ROOT / 'Assets/Scenes/Game_Menu.unity')
ids = {k for k,(ty,suf,t) in scene.blocks.items() if not suf.strip() and
       (ty in ('1','4','224','20','81','222','223') or (ty == '114' and scene.key(k) in allowed))}
ids.update(('563478064','563478065'))
# Character-screen validation also exercises the authored shared rig and outfits.
# Other menu checks keep using the lightweight fixture without world renderers.
if globals().get('INCLUDE_CHARACTER_MODELS', False):
    model_transforms = {'1771241752'}  # PlayerCharacterSelect
    while True:
        children = {k for k, parent in scene.parent.items() if parent in model_transforms} - model_transforms
        if not children: break
        model_transforms.update(children)
    for transform_id in model_transforms:
        go = scene.transforms[transform_id]
        ids.update(c for c in scene.components[go] if scene.blocks[c][0] in ('4', '1', '23', '33', '137', '95'))
    prefab_ids = {k for k, (ty, _, t) in scene.blocks.items() if ty == '1001' and
                  re.search(r'm_TransformParent: \{fileID: (\d+)\}', t)[1] in model_transforms}
    ids.update(prefab_ids)
    ids.update(k for k, (_, suffix, t) in scene.blocks.items() if suffix.strip() and
               reference(t, 'm_PrefabInstance') in prefab_ids)
wrapper_go, wrapper_transform = '1909020001', '1909020002'
blocks = {}
# A disabled placeholder for a third-party daily-reward prefab that the old menu events hide.
go_template = scene.blocks['354864561'][2]
go_template = set_field(go_template, 'm_Name', 'Excluded Daily Reward')
go_template = set_field(go_template, 'm_Component', '\n  - component: {fileID: 563478065}')
go_template = set_field(go_template, 'm_IsActive', '0')
blocks['563478064'] = ('1','',go_template)
tr_template = scene.blocks['354864562'][2]
tr_template = set_field(tr_template, 'm_GameObject', '{fileID: 563478064}')
tr_template = set_field(tr_template, 'm_Children', '[]')
tr_template = set_field(tr_template, 'm_Father', '{fileID: 2126201942}')
blocks['563478065'] = ('224','',tr_template)
# Prefab-backed character accessories retain real GameObject references, without meshes.
for index, (k, (ty, suffix, text)) in enumerate(scene.blocks.items()):
    if ty != '1' or not suffix.strip() or k == '563478064' or k in ids: continue
    transform_id = str(1909030000 + index)
    ids.update((k, transform_id))
    go = set_field(go_template, 'm_Name', 'Character Accessory ' + k)
    go = set_field(go, 'm_Component', '\n  - component: {fileID: ' + transform_id + '}')
    blocks[k] = ('1', '', go)
    tr = set_field(tr_template, 'm_GameObject', '{fileID: ' + k + '}')
    tr = set_field(tr, 'm_Father', '{fileID: ' + wrapper_transform + '}')
    blocks[transform_id] = ('224', '', tr)
redirects = {k: '0' for k in scene.blocks if k not in ids}
for k in ids:
    if k in blocks: continue
    ty,suf,t = scene.blocks[k]
    if suf.strip():
        blocks[k] = (ty,suf,remap(t, redirects))
        continue
    if ty == '1':
        t = set_field(t, 'm_Component', '\n' + ''.join(f'  - component: {{fileID: {c}}}\n' for c in scene.components[k] if c in ids).rstrip())
    if ty in ('4','224'):
        t = re.sub(r'^  - \{fileID: (\d+)\}\n', lambda m: m[0] if m[1] in ids else '',t,flags=re.M)
        if reference(t, 'm_Father') not in ids: t = set_field(t, 'm_Father', '{fileID: ' + wrapper_transform + '}')
    if scene.key(k) == guid(ROOT / 'Assets/Scripts/GfxSettings.cs'):
        for f in ('lowQualityAsset', 'mediumQualityAsset', 'highQualityAsset'): t = set_field(t,f,'{fileID: 0}')
    blocks[k] = (ty,suf,remap(t, redirects))
root_transforms = [k for k,(ty,_,t) in blocks.items() if ty in ('4','224') and reference(t,'m_Father') == wrapper_transform]
blocks[wrapper_go] = ('1','',f'''GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {wrapper_transform}}}
  m_Layer: 0
  m_Name: Actual Menu UI Fixture
  m_TagString: Untagged
  m_IsActive: 0
''')
blocks[wrapper_transform] = ('4','',f'''Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {wrapper_go}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_Children:
'''+ ''.join(f'  - {{fileID: {k}}}\n' for k in root_transforms) + '  m_Father: {fileID: 0}\n')
content = scene.prefix + ''.join(f'--- !u!{ty} &{k}{suf}\n{t.rstrip()}\n' for k,(ty,suf,t) in blocks.items())
dest = PROJECT / 'Assets/Fixtures/TacticalMenu.prefab'
dest.parent.mkdir(parents=True,exist_ok=True); dest.write_text(content)

# Copy the actual font, sliced sprites, atlas metadata and recursive visual dependencies.
guid_paths = {}
for meta in (ROOT/'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)',meta.read_text(errors='replace'),re.M)
    if match: guid_paths[match[1]]=Path(str(meta)[:-5])
pending = re.findall(r'guid: (\w+)',content)
pending.append(guid(ROOT/'Assets/Sprites/All New/Outpost Menu Background.png'))
pending.append(guid(ROOT/'Assets/LtAhmedMainMenuUI/Generated/LtAhmedMainMenu.prefab'))
copied = set()
while pending:
    path = guid_paths.get(pending.pop())
    if path is None or path in copied or path.suffix == '.cs':continue
    copied.add(path)
    target=PROJECT/path.relative_to(ROOT);target.parent.mkdir(parents=True,exist_ok=True)
    for suffix in ('','.meta'):shutil.copy2(str(path)+suffix,str(target)+suffix)
    if path.suffix in ('.asset','.mat','.shader','.controller','.overrideController','.anim','.prefab'):
        pending += re.findall(r'guid: (\w+)',path.read_text(errors='replace'))
    if path.suffix=='.shader':
        for inc in path.parent.glob('*.cginc*'):shutil.copy2(inc,target.parent/inc.name)
shutil.copy2(ROOT/'Tools/TacticalMenuValidation.cs',PROJECT/'Assets/Editor/TacticalMenuValidation.cs')
# Dummy loadable mission scenes exercise the real scene-loading calls without importing a level.
fixture_dir=PROJECT/'Assets/Scenes';fixture_dir.mkdir(exist_ok=True)
for name in ('PAPER TRAIL PROTOCOL','GENESIS OF BREATH'):
    (fixture_dir/(name+'.unity')).write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots: []\n')
print(f'Prepared {len(blocks)} actual menu objects/components; {len(copied)} visual assets.')
