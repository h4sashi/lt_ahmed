#!/usr/bin/env python3
"""Align the existing interactive Game_Menu with the supplied 1678x937 Outpost reference.
Uses the existing atlas as independent UI graphics, retains callbacks/account text IDs.
"""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile
from sync_gameplay_ui import Scene, reference
from menu_scene_yaml import field, set_field

ROOT=Path(__file__).resolve().parent.parent
PATH=ROOT/'Assets/Scenes/Game_Menu.unity'
PREFIX='190904'
RAW='1344c3c82d62a2a41a3576d8abb8e3ea'
IMAGE='fe87c0e1cc204ed48ad3b37840f39efc'
TMP='f4688fdb7df04437aeb418b961361dc5'
ATLAS='Assets/Sprites/All New/Grunge Military Game UI Sprite Sheet.png'
BG='Assets/Sprites/All New/Outpost Menu Background.png'

def guid(path):return re.search(r'^guid: (\w+)',(ROOT/(path+'.meta')).read_text(),re.M)[1]
def font(name):
 path='Assets/Sprites/All New/Desktop Fonts/TMP/'+name+' SDF.asset'
 material=re.search(r'^  m_Material: \{fileID: (-?\d+)',(ROOT/path).read_text(),re.M)[1]
 return guid(path),material
BOLD=font('BarlowCondensed-Bold');REGULAR=font('BarlowCondensed-Regular')

def prepare():
 s=Scene(PATH)
 blocks={k:v for k,v in s.blocks.items() if not k.startswith(PREFIX)}
 for k,(ty,suf,body) in list(blocks.items()):
  if ty in ('224','4'):
   body=re.sub(r'^  - \{fileID: '+PREFIX+r'\d+\}\n','',body,flags=re.M)
   blocks[k]=(ty,suf,body)
 serial=1909040000
 def alloc():
  nonlocal serial
  serial+=1
  assert str(serial) not in blocks
  return str(serial)
 def put(k,ty,body):blocks[k]=(str(ty),'',body)
 def update(k,name,value):
  ty,suf,body=blocks[k];blocks[k]=(ty,suf,set_field(body,name,str(value)))
 def rect(k,x,y,w,h,anchor=(0,1),pivot=(0,1),scale=1):
  for n,v in [('m_AnchorMin',f'{{x: {anchor[0]}, y: {anchor[1]}}}'),('m_AnchorMax',f'{{x: {anchor[0]}, y: {anchor[1]}}}'),('m_Pivot',f'{{x: {pivot[0]}, y: {pivot[1]}}}'),('m_AnchoredPosition',f'{{x: {x}, y: {-y}}}'),('m_SizeDelta',f'{{x: {w}, y: {h}}}'),('m_LocalScale',f'{{x: {scale}, y: {scale}, z: 1}}')]:update(k,n,v)
 def stretch(k):
  update(k,'m_AnchorMin','{x: 0, y: 0}');update(k,'m_AnchorMax','{x: 1, y: 1}')
  update(k,'m_AnchoredPosition','{x: 0, y: 0}');update(k,'m_SizeDelta','{x: 0, y: 0}')
 def mono(k,go,script,extra):
  put(k,114,f'''MonoBehaviour:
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
{extra}''')
 def raw(k,go,crop,texture=ATLAS):
  x,y,w,h=crop
  uv=(x/1774,1-(y+h)/887,w/1774,h/887) if texture==ATLAS else (0,0,1,1)
  mono(k,go,RAW,f'''  m_Material: {{fileID: 0}}
  m_Color: {{r: 1, g: 1, b: 1, a: 1}}
  m_RaycastTarget: 0
  m_Maskable: 1
  m_Texture: {{fileID: 2800000, guid: {guid(texture)}, type: 3}}
  m_UVRect:
    serializedVersion: 2
    x: {uv[0]}
    y: {uv[1]}
    width: {uv[2]}
    height: {uv[3]}
''')
 def image(k,go,color):
  mono(k,go,IMAGE,f'''  m_Material: {{fileID: 0}}
  m_Color: {{r: {color[0]}, g: {color[1]}, b: {color[2]}, a: {color[3]}}}
  m_RaycastTarget: 0
  m_Maskable: 1
  m_Sprite: {{fileID: 0}}
  m_Type: 0
  m_FillCenter: 1
''')
 def text(k,go,value,size,bold=False,color=(1,1,1,1),wrap=False):
  put(k,114,s.blocks['982704195'][2])
  for n,v in [('m_Name',''),('m_GameObject','{fileID: '+go+'}'),('m_text',json.dumps(value,ensure_ascii=False)),('m_fontAsset',f'{{fileID: 11400000, guid: {(BOLD if bold else REGULAR)[0]}, type: 2}}'),('m_sharedMaterial',f'{{fileID: {(BOLD if bold else REGULAR)[1]}, guid: {(BOLD if bold else REGULAR)[0]}, type: 2}}'),('m_fontSize',size),('m_fontSizeBase',size),('m_fontSizeMin',size*.75),('m_fontSizeMax',size),('m_enableAutoSizing',1),('m_fontStyle',0),('m_characterSpacing',0),('m_TextWrappingMode',1 if wrap else 0),('m_overflowMode',3),('m_fontColor',f'{{r: {color[0]}, g: {color[1]}, b: {color[2]}, a: {color[3]}}}'),('m_fontColor32','\n    serializedVersion: 2\n    rgba: '+str(sum(int(round(c*255))<<(8*i) for i,c in enumerate(color))))]:update(k,n,v)
 def node(name,parent,x,y,w,h,kind='image',color=(.02,.025,.026,.9),crop=None,value='',size=20,bold=False,texture=ATLAS,first=False):
  go,tr,renderer,graphic=[alloc() for _ in range(4)]
  body=s.blocks['354864561'][2]
  for n,v in [('m_Name',name),('m_Component',f'\n  - component: {{fileID: {tr}}}\n  - component: {{fileID: {renderer}}}\n  - component: {{fileID: {graphic}}}'),('m_IsActive','1')]:body=set_field(body,n,v)
  put(go,1,body)
  body=s.blocks['354864562'][2]
  for n,v in [('m_GameObject','{fileID: '+go+'}'),('m_Children','[]'),('m_Father','{fileID: '+parent+'}')]:body=set_field(body,n,v)
  put(tr,224,body);rect(tr,x,y,w,h)
  put(renderer,222,f'CanvasRenderer:\n  m_ObjectHideFlags: 0\n  m_GameObject: {{fileID: {go}}}\n  m_CullTransparentMesh: 1\n')
  if kind=='raw':raw(graphic,go,crop,texture)
  elif kind=='text':text(graphic,go,value,size,bold,color)
  else:image(graphic,go,color)
  old=field(blocks[parent][2],'m_Children') or '[]'
  refs=re.findall(r'fileID: (\d+)',old)
  refs=([tr]+refs) if first else (refs+[tr])
  update(parent,'m_Children','\n'+''.join('  - {fileID: '+c+'}\n' for c in refs).rstrip())
  return go,tr,graphic
 def border(parent,w,h):
  for name,x,y,bw,bh in [('Top',0,0,w,1),('Bottom',0,h-1,w,1),('Left',0,0,1,h),('Right',w-1,0,1,h)]:
   node('Frame '+name,parent,x,y,bw,bh,color=(.52,.55,.54,.75))
 def simple_panel(go,w,h):
  graphic=next(c for c in s.components[go] if s.key(c)==IMAGE)
  image(graphic,go,(.02,.025,.026,.88));update(graphic,'m_RaycastTarget','1')
  border(s.go_transform[go],w,h)

 # The background is a real scene graphic, outside the safe-area frame.
 backdrop=node('Outpost Menu Backdrop','2126201942',0,0,0,0,kind='raw',crop=(0,0,1,1),texture=BG,first=True)
 stretch(backdrop[1])
 update('162049794','menuBackdrop','{fileID: '+backdrop[2]+'}')
 update('162049794','interfaceFont',f'{{fileID: 11400000, guid: {BOLD[0]}, type: 2}}')
 update('162049794','characterName','{fileID: 350527726}')
 raw('994959603','994959601',(60,18,514,167))
 raw('1468492101','1468492098',(18,188,523,88));update('1468492101','m_RaycastTarget','1')
 raw('1498358929','1498358927',(549,184,376,319));update('1498358929','m_RaycastTarget','1')
 # Keep real mission information on top of the reference card's visual treatment.
 for name,y,height in [('Title',218,34),('Description',256,48)]:
  node('Live '+name+' Backing','1498358928',18,y,366,height,color=(.025,.03,.03,1))
 title=node('Featured Operation Title','1498358928',24,216,350,36,kind='text',value='PAPER TRAIL PROTOCOL',size=23,bold=True,color=(1,1,1,1))
 body=node('Featured Operation Brief','1498358928',24,256,350,48,kind='text',value='Infiltrate the office, gather intel\nand retrieve the documents.',size=16,color=(.8,.82,.8,1))
 update(body[2],'m_TextWrappingMode','1')
 update(body[2],'m_enableAutoSizing','0')
 update('162049794','featuredTitle','{fileID: '+title[2]+'}');update('162049794','featuredBody','{fileID: '+body[2]+'}')

 # Compact profile header. Existing username and downloaded avatar targets keep their IDs.
 update('410527868','m_Enabled','0')
 rect('410527867',88,5,265,33)
 username_go=next(g for g,n in s.names.items() if n=='usernameText')
 username_component=next(c for c in s.components[username_go] if s.key(c)==TMP)
 stretch(s.go_transform[username_go]);text(username_component,username_go,'UNKNOWN',27,True)
 rect('927315055',0,0,72,67)
 image('927315057','927315054',(1,1,1,1));update('927315056','m_ShowMaskGraphic','0')
 stretch(s.go_transform['187554973'])
 raw('187554974','187554973',(592,36,73,68))
 node('Operative Rank','1744724188',88,38,245,22,kind='text',value='Rank 1  •  Recruit',size=16,color=(.9,.9,.88,1))
 node('Rank Progress Track','1744724188',89,63,205,6,color=(.26,.27,.26,1))
 node('Rank Progress','1744724188',89,63,74,6,color=(1,.79,.07,1))
 # Reference currency capsule with a live balance, without a second coin icon.
 raw('315011543','315011541',(949,26,163,71));stretch('315011542')
 update('904864571','m_IsActive','0');update('1725892707','m_IsActive','0')
 backing=node('Live Balance Backing','315011542',48,11,84,36,color=(.025,.032,.035,1),first=True)
 currency_go=next(g for g,n in s.names.items() if n=='currencyText')
 currency_component=next(c for c in s.components[currency_go] if s.key(c)==TMP)
 text(currency_component,currency_go,'3000',29,True);rect(s.go_transform[currency_go],55,9,83,39)

 # Footer retains independent portrait buttons and actual selected-character text.
 simple_panel('354864561',694,115)
 raw('307734933','307734931',(938,478,148,93))
 rect('307734932',1,1,207,113)
 text('982704195','982704193','CHARACTER SELECT',23,True);rect('982704194',222,30,220,30)
 text('350527726','350527724','LT. AHMED',16);rect('350527725',222,62,190,22)
 rect('150643807',409,49,26,38)
 # Move the original three interactive portrait objects into the reference row.
 rect('1145918140',441,17,222,80)
 for i,go in enumerate(['1648347066','1719141787','2123992166']):
  tr=s.go_transform[go];rect(tr,i*78,0,66,80)
  image_component=next(c for c in s.components[go] if s.key(c) in (IMAGE,RAW))
  raw(image_component,go,(1213+i*58,492,56,63));update(image_component,'m_RaycastTarget','1')
  # Original icon images are superseded by the matching atlas portraits.
  for child in s.children(tr):
   child_go=s.transforms[child]
   if s.names.get(child_go)=='icon':update(child_go,'m_IsActive','0')
   else:
    old_image=next((c for c in s.components[child_go] if s.key(c)==IMAGE),None)
    if old_image:
     image(old_image,child_go,(0,0,0,0));stretch(child)
     for edge in [('Top',0,0,66,2),('Bottom',0,78,66,2),('Left',0,0,2,80),('Right',64,0,2,80)]:
      node('Equipped '+edge[0],child,*edge[1:],color=(1,.79,.07,1))
 simple_panel('729850583',321,115)
 node('Armory Artwork','729850584',1,1,148,113,kind='raw',crop=(938,581,164,86))
 node('Armory Title','729850584',158,32,126,28,kind='text',value='SHOP',size=23,bold=True,color=(1,1,1,1))
 node('Armory Subtitle','729850584',158,62,149,23,kind='text',value='SKINS, GEAR & ITEMS',size=14,color=(.8,.82,.8,1))
 node('Armory Arrow','729850584',291,41,24,40,kind='text',value='›',size=36,color=(1,1,1,1))
 for go,icon,head,sub,arrow,crop in [
  ('682084748','966704562','755259926','540303877','645331910',(60,606,40,55)),
  ('1500097768','3256708','1896806740','1363530927','1759915254',(60,685,44,50))]:
  simple_panel(go,281,115)
  icon_component=next(c for c in s.components[icon] if s.key(c) in (IMAGE,RAW))
  raw(icon_component,icon,crop);rect(s.go_transform[icon],25,34,40,46)
  hcomp=next(c for c in s.components[head] if s.key(c)==TMP);subcomp=next(c for c in s.components[sub] if s.key(c)==TMP)
  text(hcomp,head,'CHALLENGES' if go=='682084748' else 'SETTINGS',22,True);rect(s.go_transform[head],84,32,171,28)
  text(subcomp,sub,'COMPLETE OBJECTIVES' if go=='682084748' else 'AUDIO, CONTROLS, GRAPHICS',13,color=(.8,.82,.8,1));rect(s.go_transform[sub],84,62,177,24)
  rect(s.go_transform[arrow],254,41,22,40)

 # Authored landscape placement also reflects the reference before Play mode.
 u=1440/937
 rect('1307162225',60*u,124*u,620,630,scale=u)
 for go,x,y,w,h in [('994959601',5,0,568,193),('1468492098',0,205,620,97),('634229901',0,305,500,75),('1998850781',0,385,500,75),('1422663344',0,465,500,75),('2045864231',0,551,500,75)]:rect(s.go_transform[go],x,y,w,h)
 rect('525193322',-43*u,296*u,405,346,anchor=(1,1),pivot=(1,1),scale=u);stretch('1498358928')
 rect('1218663200',40*u,-38*u,1612*u,115*u,anchor=(0,0),pivot=(0,0))
 for go,x,w in [('354864561',0,694),('729850583',709,321),('682084748',1041,281),('1500097768',1331,281)]:rect(s.go_transform[go],x*u,0,w,115,anchor=(0,.5),pivot=(0,.5),scale=u)
 rect('1744724188',43*u,28*u,365,74,scale=u)
 for go,right,width in [('254159690',40,56),('125977310',118,56),('1874146490',196,56),('845744919',274,141)]:rect(s.go_transform[go],-right*u,30*u,width,56,anchor=(1,1),pivot=(1,1),scale=u)
 output=s.prefix+''.join(f'--- !u!{ty} &{k}{suffix}\n{body.rstrip()}\n' for k,(ty,suffix,body) in blocks.items())
 result=Scene(PATH,output)
 assert not(result.missing()-s.missing()),result.missing()-s.missing()
 for k in s.scripts('4e29b1a8efbd4b44bb3f3716e73f07ff'):
  assert field(s.blocks[k][2],'m_OnClick')==field(result.blocks[k][2],'m_OnClick'),('Changed button callback',k)
 return output

if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--apply',action='store_true');p.add_argument('--check',action='store_true');a=p.parse_args()
 output=prepare();changed=output!=PATH.read_text()
 if a.check and changed:raise SystemExit('Menu needs reference alignment')
 if a.apply and changed:
  backup=Path(tempfile.mkdtemp(prefix='lt-ahmed-menu-reference-before-'))/PATH.name;shutil.copy2(PATH,backup);PATH.write_text(output);print('Backup:',backup)
 print('Menu reference alignment '+('needs update' if changed and not a.apply else 'is current'))
