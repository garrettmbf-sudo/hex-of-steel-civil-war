"""Offline design rendering of the shipped panel palette over real terrain tiles."""
import json, re, math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
P=Path(__file__).parent
theme={k:int(v,0) for k,v in re.findall(r'([A-Z][A-Za-z]+)=(0x[0-9A-F]+|[0-9]+)',(P/'Orders/DispatchPalette.cs').read_text())}
def t(k):
 return '#%06x'%theme[k]
def ft(n,face=''):
 return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu'+(face or 'Sans')+'.ttf',n)
SS=2; W=1100; H=650
im=Image.new('RGB',(W*SS,H*SS),'#F0E7D2'); dr=ImageDraw.Draw(im)
def box(x,y,w,h,col):
 dr.rectangle(tuple(round(v*SS) for v in (x,y,x+w-1,y+h-1)),fill=col)
def txt(x,y,s,n,color,face='',anchor='lt'):
 dr.text((round(x*SS),round(y*SS)),s,font=ft(n*SS,face),fill=color,anchor=anchor)
def track(x,y,s,k=1):
 for i,c in enumerate(s):
  txt(x,y,c,10,t('Muted'))
  x+=ft(10).getlength(c)+k

track(38,24,'H E X  O F  I R O N    /    H O O D  S T R I K E S  N O R T H',.20)
txt(38,47,'The Field Orders desk',38,t('Ink'),'Serif')
txt(39,100,'SPRING HILL, TENNESSEE   /   29 NOVEMBER 1864',11,t('Rust'))
MX,MY,MW,MH=38,132,1024,444
root=P/'../manpower/Package/Hood-Strikes-North-Columbia/Graphics/Tiles/Summer'
s=json.loads((P/'../manpower/Inputs/pilot.json').read_text())[0]
board=Image.new('RGBA',(MW*SS,MH*SS),'#A99872')
tilew=102; r=tilew*.491; pitch=r*math.sqrt(3)
for k in s['cells']:
 x,y=k['x'],k['y']
 cx=(x-9)*r*1.5+15;cy=(y-13+.5*(1-x%2))*pitch-15
 if cx<-54 or cx>MW+54 or cy<-54 or cy>MH+54:continue
 a=Image.open(root/(k['art']+'.png')).convert('RGBA')
 # Tile bitmap is square; the transparent corners supply the hex.
 a=a.resize((tilew*SS,tilew*SS),Image.Resampling.LANCZOS)
 board.alpha_composite(a,(round((cx-tilew/2)*SS),round((cy-tilew/2)*SS)))
# Preview uses a drawn panel, not a captured game client.
im.paste(board.convert('RGB'),(MX*SS,MY*SS))
dr.rectangle((MX*SS,MY*SS,(MX+MW)*SS,(MY+MH)*SS),outline=t('Gold'),width=SS)
X=MX+MW-theme['Width']-34; Y=MY+25; PW=theme['Width']
box(X+4,Y+5,PW,44,'#807552')
box(X,Y,PW,theme['HeaderHeight'],t('Frame'))
for y in (Y+2,Y+41):box(X+4,y,PW-8,1,t('Gold'))
for x in (X+4,X+PW-4):box(x,Y+3,1,38,t('Gold'))
txt(X+20,Y+11,'−  Field Orders',21,t('Parchment'),'Serif')
txt(X+359,Y+16,'2 CP  /  4 reserve ammo',13,t('PaleGold'),anchor='rt')
T=Y+48; count=4; report=theme['FirstRow']+theme['RowPitch']*count+5
replacement=report+theme['ReportHeight']+7
body=replacement+theme['ReplacementHeight']+theme['Footer']
box(X+4,T+5,PW,body,'#807552')
box(X,T,PW,body,t('Frame'));box(X+2,T+2,PW-4,body-4,t('Parchment'))
txt(X+PW/2,T+13,'SPRING HILL   /   HEADQUARTERS',14,t('Rust'),'Serif',anchor='mt')
box(X+18,T+32,PW-36,1,t('Gold'))
for i,(name,detail,enabled) in enumerate([
 ('Reserve ammunition','1 CP',True),('Scout South Approach','Select fresh cavalry',False),
 ('Scout Rally Hill Approach','Select fresh cavalry',False),('File wagon arrival','Select the Army Wagon Train',False)]):
 y=T+theme['FirstRow']+i*theme['RowPitch']; rh=theme['RowHeight']
 box(X+16,y,PW-32,rh,t('Ready' if enabled else 'Dormant'))
 box(X+16,y+rh-1,PW-32,1,t('Gold'))
 txt(X+25,y+7,name,14,t('Ink'),'Serif')
 txt(X+PW-25,y+9,detail,12,t('Green' if enabled else 'Muted'),anchor='rt')

def card(name,body,y,h):
 box(X+16,y,PW-32,h,t('Ledger'))
 box(X+16,y,PW-32,1,t('Gold'))
 txt(X+25,y+7,name,12,t('Rust'),'Serif')
 for i,line in enumerate(body):
  txt(X+25,y+23+15*i,line,12,t('Ink'))
card('FIELD REPORT',['South Approach decides at the close of round 10.'],T+report,theme['ReportHeight'])
card('REPLACEMENTS',['Replacements: 120 available','+2 HP for 36 manpower and 2 cash · Use HP resupply'],T+replacement,theme['ReplacementHeight'])

box(58,460,404,93,t('Frame'));box(61,463,398,87,t('Parchment'))
track(74,475,'F I E L D   E D I T I O N',.55)
txt(74,499,'Orders up top, reports below.',20,t('Ink'),'Serif')
txt(74,529,'The replacement quote never takes a command point.',12,t('Muted'))
box(38,599,1024,1,t('Gold'))
txt(38,614,'OFFLINE DESIGN PREVIEW   /   ACTUAL SPRING HILL TERRAIN ART',11,t('Muted'))
txt(1062,614,'FIELD EDITION 0.7.4',11,t('Muted'),anchor='rt')
im.resize((W,H),Image.Resampling.LANCZOS).save(P/'Hood-Strikes-North-Field-Desk-Preview.jpg',quality=88,optimize=True)
