'''Validate packed PNGs and hotspot metadata; generate contact sheet without Windows.'''
import io, json, hashlib, struct, pathlib
from PIL import Image, ImageDraw, ImageFont
ROOT=pathlib.Path(__file__).resolve().parents[1]
roles=['Arrow','Text','Busy','Precision','Alternate','NW-SE','NE-SW','Horizontal','Vertical','Move','Unavailable','Link','Working']
slots={'07':'Capitaine','08':'Adwaita','09':'Breeze','10':'Bibata Modern'}
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',15) if pathlib.Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf').exists() else ImageFont.load_default()
w=112; h=105; start=164
sheet=Image.new('RGB',(start+w*13,42+h*8),'#e6ebf2');d=ImageDraw.Draw(sheet)
for i,role in enumerate(roles):d.text((start+i*w+5,12),role,font=font,fill='#253348')
for j,(slot,name) in enumerate(slots.items()):
 b=(ROOT/'assets'/f'{slot}.bin').read_bytes();assert b[:4]==b'CA01';n=struct.unpack_from('<I',b,4)[0];assert n>0;pos=8+n
 meta=ROOT/'third_party'/f'{slot}-frames.json'; records=json.loads(meta.read_text()) if meta.exists() else None
 for i in range(26):
  iw,ih,x,y,n=struct.unpack_from('<5I',b,pos);pos+=20;raw=b[pos:pos+n];pos+=n
  im=Image.open(io.BytesIO(raw));im.load();assert im.size==(iw,ih) and im.mode=='RGBA' and im.getbbox() and 0<=x<iw and 0<=y<ih
  if records:assert records[i]['hotspot']==[x,y] and records[i]['sha256']==hashlib.sha256(raw).hexdigest()
  row=j*2+i//13; col=i%13; xx=start+col*w; yy=42+row*h; bg='#20242d' if i<13 else '#f8fafc';d.rectangle((xx+2,yy+2,xx+w-3,yy+h-3),fill=bg)
  # same normalized whole-canvas geometry, no independent crop.
  im.thumbnail((82,82),Image.Resampling.LANCZOS);sheet.paste(im,(xx+(w-im.width)//2,yy+(h-im.height)//2),im)
  if col==0:d.text((10,yy+27),slot+' '+name,font=font,fill='#253348');d.text((10,yy+51),'Dark' if i<13 else 'Light',font=font,fill='#526377')
 assert pos==len(b);print(slot,name,26,'frames OK')
sheet.save(ROOT/'docs'/'upstream-preview.png');print('104 total resource frames validated')
