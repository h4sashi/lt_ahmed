"""Rebuild the editable Grunge UI in Game_Menu 1, preserving all legacy scene objects."""
from pathlib import Path
import json
import re

ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / 'Assets/Scenes/Game_Menu 1.unity'
ATLAS = 'Assets/Sprites/All New/Grunge Military Game UI Sprite Sheet.png'
BACKGROUND = 'Assets/Sprites/All New/Outpost Menu Background.png'
def guid(path):
    return re.search(r'^guid: (\w+)', (ROOT / (path + '.meta')).read_text(), re.M)[1]
ATLAS_GUID = guid(ATLAS)
FONT_BOLD = guid('Assets/Sprites/HONETi/fullscreen_gui/fonts/RobotoCondensed-Bold.ttf')
FONT_REGULAR = guid('Assets/Sprites/HONETi/fullscreen_gui/fonts/RobotoCondensed-Regular.ttf')
SCRIPT_GUID = guid('Assets/Scripts/Hanzo/NewMenuManager.cs')
BG_GUID = guid(BACKGROUND)
base = SCENE.read_text()
base = re.sub(r'--- !u!\d+ &880\d+\n[\s\S]*?(?=--- !u!|\Z)', '', base)
base = re.sub(r'  - \{fileID: 880\d+\}\n', '', base)
nodes = []
serial = 880000000000
chunks = []
def alloc():
    global serial
    serial += 1
    return serial
def block(kind, identity, body):
    chunks.append(f'--- !u!{kind} &{identity}\n{body}')
def mono(identity, go, script, fields):
    block(114, identity, f'''MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
{fields}''')
def node(name, parent, rect, color=None, crop=None, text=None, size=22, bold=False, action=None, texture=ATLAS_GUID, active=1):
    n = dict(name=name, parent=parent, rect=rect, g=alloc(), r=alloc(), color=color, crop=crop,
             text=text, size=size, bold=bold, action=action, texture=texture, active=active)
    n['components'] = [n['r']]
    n['graphic'] = None
    if color is not None or crop is not None or text is not None:
        n['renderer'], n['graphic'] = alloc(), alloc()
        n['components'] += [n['renderer'], n['graphic']]
    if action:
        n['button'] = alloc()
        n['components'].append(n['button'])
    nodes.append(n)
    return n
white=(1,1,1,1); muted=(.64,.65,.64,1); gold=(1,.79,.07,1)
def art(name,parent,rect,crop,action=None):
    return node(name,parent,rect,crop=crop,action=action)
def label(name,parent,rect,text,size=22,bold=False,color=white):
    return node(name,parent,rect,color=color,text=text,size=size,bold=bold)
def panel(name,parent,rect,action=None):
    n=node(name,parent,rect,color=(.38,.39,.38,.9),action=action)
    w,h=rect[2:]
    node('Inset',n,(1,1,w-2,h-2),color=(.025,.029,.03,.94))
    return n
root=node('Grunge Menu UI',None,(0,0,1678,937))
canvas,scaler,raycaster,manager=[alloc() for _ in range(4)]
root['components'] += [canvas,scaler,raycaster,manager]
home=node('Home',root,(0,0,1678,937))
node('Outpost Background',home,(0,0,1678,937),crop=(0,0,1,1),texture=BG_GUID)
# Main artwork. Atlas crops use pixel coordinates from the top-left of the 1774 x 887 PNG.
art('Logo',home,(65,124,568,193),(28,0,546,185))
profile=node('Profile',home,(43,28,365,74),color=(0,0,0,0),action='Profile')
art('Avatar',profile,(0,0,72,67),(592,36,73,68))
profile_name=label('Player Name',profile,(88,5,265,33),'UNKNOWN',27,True)
label('Rank',profile,(88,38,245,22),'Rank 1  •  Recruit',16)
node('Progress Track',profile,(89,63,205,6),color=(.26,.27,.26,1))
node('Progress',profile,(89,63,74,6),color=gold)
coin=node('Currency',home,(1264,29,141,56),color=(0,0,0,0),action='Shop')
art('Currency Background',coin,(0,0,141,56),(949,26,163,71))
# Cover the baked number with a matching panel; the displayed balance is a real Text component.
node('Balance Backing',coin,(48,11,84,36),color=(.025,.032,.035,1))
balance=label('Balance',coin,(55,9,83,39),'3000',29,True)
art('Shop Shortcut',home,(1422,30,55,56),(1133,32,67,65),'Shop')
art('Squad',home,(1500,30,56,56),(1210,30,71,67),'Squad')
art('Settings Shortcut',home,(1581,30,57,56),(1289,31,72,67),'Settings')
art('New Game',home,(60,329,620,97),(18,181,523,95),'NewGame')
for name, y, crop, action in [
    ('Continue',429,(21,281,510,73),'Continue'),
    ('Missions',509,(20,357,517,75),'Missions'),
    ('Character',589,(21,437,516,77),'Character'),
    ('Shop',675,(22,517,516,77),'Shop')]:
    art(name,home,(60,y,500,75),crop,action)
art('Featured Mission',home,(1230,296,405,346),(549,184,376,319),'Missions')
# Bottom tiles: compose separate artwork, live labels and portraits without distorting the source lettering.
character=panel('Character Select',home,(40,784,694,115),'Character')
art('Character Art',character,(1,1,207,113),(938,478,168,93))
label('Title',character,(222,30,220,30),'CHARACTER SELECT',23,True)
label('Subtitle',character,(222,62,190,22),'LT. AHMED',16)
label('Arrow',character,(409,49,26,38),'›',36)
art('Portraits',character,(441,17,222,80),(1213,492,172,63))
shop=panel('Shop Card',home,(749,784,321,115),'Shop')
art('Shop Art',shop,(1,1,148,113),(938,581,172,86))
label('Title',shop,(158,32,126,28),'SHOP',23,True)
label('Subtitle',shop,(158,62,149,23),'SKINS, GEAR & ITEMS',14)
label('Arrow',shop,(291,41,24,40),'›',36)
for name,x,width,title,subtitle,crop,action in [
    ('Challenges',1081,281,'CHALLENGES','COMPLETE OBJECTIVES',(60,606,40,55),'Challenges'),
    ('Settings',1371,281,'SETTINGS','AUDIO, CONTROLS, GRAPHICS',(60,685,44,50),'Settings')]:
    card=panel(name,home,(x,784,width,115),action)
    art('Icon',card,(25,34,40,46),crop)
    label('Title',card,(84,32,171,28),title,22,True)
    label('Subtitle',card,(84,62,177,24),subtitle,13)
    label('Arrow',card,(254,41,22,40),'›',36)
# Back control remains visible while legacy submenus are open.
back=panel('Back to Menu',root,(40,28,166,52),'Back')
back['active']=0
label('Label',back,(15,9,146,35),'‹  MAIN MENU',21,True)
# Explicit feedback for destinations without an existing implementation.
modal=node('Information',root,(0,0,1678,937),color=(0,0,0,.76),active=0)
box=panel('Dialog',modal,(539,335,600,267))
modal_title=label('Title',box,(34,28,532,44),'CHALLENGES',30,True,color=gold)
modal_body=label('Message',box,(34,88,532,87),'Complete missions to unlock new objectives.',22)
close=panel('Close',box,(34,193,170,47),'Close')
label('Label',close,(20,8,145,31),'BACK TO MENU',20,True)

def colorstr(c):
    return '{r: %s, g: %s, b: %s, a: %s}' % tuple(c)
for n in nodes:
    g,r=n['g'],n['r']; parent=n['parent']; x,y,w,h=n['rect']
    block(1,g,f'''GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
'''+''.join(f'  - component: {{fileID: {i}}}\n' for i in n['components'])+f'''  m_Layer: 5
  m_Name: {n['name']}
  m_TagString: Untagged
  m_IsActive: {n['active']}
''')
    children=[c['r'] for c in nodes if c['parent'] is n]
    centered = n is home or n is modal
    anchor = 0.5 if centered else 0
    anchor_y = 0.5 if centered else 1
    if centered: x,y = 0,0
    block(224,r,f'''RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {g}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_Children:'''+ ('\n'+''.join(f'  - {{fileID: {c}}}\n' for c in children) if children else ' []\n')+f'''  m_Father: {{fileID: {parent['r'] if parent else 0}}}
  m_AnchorMin: {{x: {anchor}, y: {anchor_y}}}
  m_AnchorMax: {{x: {anchor}, y: {anchor_y}}}
  m_AnchoredPosition: {{x: {x}, y: {-y}}}
  m_SizeDelta: {{x: {w}, y: {h}}}
  m_Pivot: {{x: {anchor}, y: {anchor_y}}}
''')
    if n['graphic']:
        block(222,n['renderer'],f'''CanvasRenderer:
  m_ObjectHideFlags: 0
  m_GameObject: {{fileID: {g}}}
  m_CullTransparentMesh: 1
''')
        fields=f'''  m_Material: {{fileID: 0}}
  m_Color: {colorstr(n['color'] or white)}
  m_RaycastTarget: {1 if n['action'] or n is modal else 0}
  m_Maskable: 1
'''
        if n['crop'] is not None:
            cx,cy,cw,ch=n['crop']
            if n['texture']==ATLAS_GUID:
                uv=(cx/1774,1-(cy+ch)/887,cw/1774,ch/887)
            else: uv=(0,0,1,1)
            fields+=f'''  m_Texture: {{fileID: 2800000, guid: {n['texture']}, type: 3}}
  m_UVRect: {{x: {uv[0]}, y: {uv[1]}, width: {uv[2]}, height: {uv[3]}}}
'''
            graphic_guid='1344c3c82d62a2a41a3576d8abb8e3ea'
        elif n['text'] is not None:
            graphic_guid='5f7201a12d95ffc409449d95f23cf332'
            fields+=f'''  m_FontData:
    m_Font: {{fileID: 12800000, guid: {FONT_BOLD if n['bold'] else FONT_REGULAR}, type: 3}}
    m_FontSize: {n['size']}
    m_FontStyle: 0
    m_BestFit: 0
    m_MinSize: 10
    m_MaxSize: {n['size']}
    m_Alignment: 0
    m_AlignByGeometry: 0
    m_RichText: 0
    m_HorizontalOverflow: 1
    m_VerticalOverflow: 1
    m_LineSpacing: 1
  m_Text: {json.dumps(n['text'],ensure_ascii=False)}
'''
        else:
            graphic_guid='fe87c0e1cc204ed48ad3b37840f39efc'
            fields+='''  m_Sprite: {fileID: 0}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_PixelsPerUnitMultiplier: 1
'''
        mono(n['graphic'],g,graphic_guid,fields)
    if n['action']:
        mono(n['button'],g,'4e29b1a8efbd4b44bb3f3716e73f07ff',f'''  m_Navigation:
    m_Mode: 3
    m_WrapAround: 0
  m_Transition: 1
  m_Colors:
    m_NormalColor: {{r: 1, g: 1, b: 1, a: 1}}
    m_HighlightedColor: {{r: 1, g: 0.88, b: 0.56, a: 1}}
    m_PressedColor: {{r: 0.7, g: 0.6, b: 0.36, a: 1}}
    m_SelectedColor: {{r: 1, g: 0.91, b: 0.66, a: 1}}
    m_DisabledColor: {{r: 0.5, g: 0.5, b: 0.5, a: 0.5}}
    m_ColorMultiplier: 1
    m_FadeDuration: 0.12
  m_Interactable: 1
  m_TargetGraphic: {{fileID: {n['graphic']}}}
  m_OnClick:
    m_PersistentCalls:
      m_Calls:
      - m_Target: {{fileID: {manager}}}
        m_TargetAssemblyTypeName: NewMenuManager, Assembly-CSharp
        m_MethodName: OnAction
        m_Mode: 5
        m_Arguments:
          m_ObjectArgument: {{fileID: 0}}
          m_ObjectArgumentAssemblyTypeName: UnityEngine.Object, UnityEngine
          m_IntArgument: 0
          m_FloatArgument: 0
          m_StringArgument: {n['action']}
          m_BoolArgument: 0
        m_CallState: 2
''')
block(223,canvas,f'''Canvas:
  m_ObjectHideFlags: 0
  m_GameObject: {{fileID: {root['g']}}}
  m_Enabled: 1
  serializedVersion: 3
  m_RenderMode: 0
  m_Camera: {{fileID: 0}}
  m_PlaneDistance: 100
  m_PixelPerfect: 0
  m_ReceivesEvents: 1
  m_SortingOrder: 50
  m_TargetDisplay: 0
''')
mono(scaler,root['g'],'0cd44c1031e13a943bb63640046fad76','''  m_UiScaleMode: 1
  m_ReferencePixelsPerUnit: 100
  m_ScaleFactor: 1
  m_ReferenceResolution: {x: 1678, y: 937}
  m_ScreenMatchMode: 1
  m_MatchWidthOrHeight: 0.5
''')
mono(raycaster,root['g'],'dc42784cf147c0c48a680349fa168899','''  m_IgnoreReversedGraphics: 1
  m_BlockingObjects: 0
  m_BlockingMask:
    serializedVersion: 2
    m_Bits: 4294967295
''')
mono(manager,root['g'],SCRIPT_GUID,f'''  menu: {{fileID: 162049790}}
  legacyCanvas: {{fileID: 2126201941}}
  home: {{fileID: {home['g']}}}
  backButton: {{fileID: {back['g']}}}
  information: {{fileID: {modal['g']}}}
  informationTitle: {{fileID: {modal_title['graphic']}}}
  informationBody: {{fileID: {modal_body['graphic']}}}
  balanceText: {{fileID: {balance['graphic']}}}
''')
# Hide the old Canvas while leaving its children, scripts and animation events intact for submenus.
start=base.index('--- !u!223 &2126201941\n');end=base.index('--- !u!',start+10)
base=base[:start]+base[start:end].replace('  m_Enabled: 1','  m_Enabled: 0')+base[end:]
marker='--- !u!1660057539 &9223372036854775807'
base=base.replace(marker,''.join(chunks)+marker)
base+=f'  - {{fileID: {root["r"]}}}\n'
SCENE.write_text(base)
print(f'Built {len(nodes)} editable UI objects in {SCENE.relative_to(ROOT)}')
