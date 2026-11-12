#!/usr/bin/env python3
"""Install the Unity-authored screen hierarchy without rewriting unrelated scene data.
Run CharacterSelectionSetup.ExportFixture in the isolated fixture before this script.
"""
from pathlib import Path
import re
import sys
from sync_gameplay_ui import Scene, remap, reference
from menu_scene_yaml import field, set_field

ROOT = Path(__file__).resolve().parent.parent
SOURCE = Path('/private/tmp/lt-ahmed-takedown-validation/Assets/Fixtures/CharacterSelection.prefab')
DEST = ROOT / 'Assets/Scenes/Game_Menu.unity'
PREFIX = '193001'


def install():
    source = Scene(SOURCE)
    scene = Scene(DEST)
    guid = re.search(r'^guid: (\w+)', (ROOT/'Assets/Scripts/CharacterSelectionScreen.cs.meta').read_text(), re.M)[1]
    controller = next(k for k in source.blocks if source.key(k) == guid)
    root_go = reference(source.blocks[controller][2], 'm_GameObject')
    root_tr = source.go_transform[root_go]
    mapping = {k: str(1930010000 + i) for i,k in enumerate(source.blocks,1)}
    blocks = {k:v for k,v in scene.blocks.items() if not k.startswith(PREFIX)}
    # Only remove our own previously installed child references.
    for k,(ty,suffix,text) in list(blocks.items()):
        if ty in ('4','224'):
            text = re.sub(r'^  - \{fileID: '+PREFIX+r'\d+\}\n', '', text, flags=re.M)
            blocks[k] = (ty,suffix,text)
    for k,(ty,suffix,text) in source.blocks.items():
        text = "\n".join(line.rstrip() for line in text.splitlines()) + "\n"
        if k == root_tr: text = set_field(text,'m_Father','{fileID: 2126201942}')
        blocks[mapping[k]] = (ty,suffix,remap(text,mapping))
    ty,suffix,text = blocks['2126201942']
    children = re.findall(r'fileID: (\d+)',field(text,'m_Children'))
    children.append(mapping[root_tr])
    blocks['2126201942'] = (ty,suffix,set_field(text,'m_Children','\n'+''.join('  - {fileID: '+k+'}\n' for k in children).rstrip()))
    ty,suffix,text = blocks['162049794']
    blocks['162049794'] = (ty,suffix,set_field(text,'characterScreen','{fileID: '+mapping[controller]+'}'))
    output = scene.prefix + ''.join(f'--- !u!{ty} &{k}{suffix}\n{text.rstrip()}\n' for k,(ty,suffix,text) in blocks.items())
    check = Scene(DEST,text=output)
    # Every local reference in the new hierarchy must resolve; asset references retain GUIDs.
    for k in mapping.values():
        for match in re.finditer(r'\{fileID: (-?\d+)\}', check.blocks[k][2]):
            assert match[1] == '0' or match[1] in check.blocks, (k,match[1])
    DEST.write_text(output)
    print(f'Installed {len(mapping)} authored objects/components; controller {mapping[controller]}.')


if __name__ == '__main__':
    install()
