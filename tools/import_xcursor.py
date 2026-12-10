"""Convert local Xcursor theme directories to embedded CursorAura packs. No network or code execution."""
import argparse, io, struct, pathlib
from PIL import Image

ALIASES = [
 ('left_ptr','default','arrow'), ('text','xterm'), ('wait','watch'),
 ('crosshair','cross','tcross'), ('up_arrow','up-arrow','center_ptr','n-resize','top_side'),
 ('nwse-resize','bd_double_arrow','size_fdiag'), ('nesw-resize','fd_double_arrow','size_bdiag'),
 ('ew-resize','sb_h_double_arrow','size_hor'), ('ns-resize','sb_v_double_arrow','size_ver'),
 ('all-resize','fleur','size_all','all-scroll','move'), ('not-allowed','forbidden','crossed_circle','no-drop'),
 ('pointer','hand2','hand'), ('progress','left_ptr_watch','half-busy','appstarting')]

def parse(path):
    b=path.read_bytes()
    if len(b)<16 or b[:4]!=b'Xcur': raise ValueError(f'Not an Xcursor: {path}')
    header,version,count=struct.unpack_from('<III',b,4)
    if header<16 or count>100000 or header+12*count>len(b): raise ValueError(f'Invalid TOC: {path}')
    entries=[struct.unpack_from('<III',b,header+12*i) for i in range(count)]
    entries=[e for e in entries if e[0]==0xfffd0002 and e[2]+36<=len(b)]
    if not entries: raise ValueError(f'No image: {path}')
    # Highest size up to 128, first animation frame. No resampling before embedding.
    _,_,pos=min(entries,key=lambda e:(abs(e[1]-96), -e[1]))
    h,t,s,v,w,hh,x,y,delay=struct.unpack_from('<9I',b,pos)
    if h<36 or not 0<w<=256 or not 0<hh<=256 or x>=w or y>=hh or pos+h+4*w*hh>len(b): raise ValueError(f'Invalid image: {path}')
    data=b[pos+h:pos+h+4*w*hh]; out=bytearray(len(data))
    for i in range(0,len(data),4):
        blue,green,red,a=data[i:i+4]
        # Xcursor stores premultiplied ARGB; convert to straight RGBA for PNG.
        if a: out[i:i+4]=bytes((min(255,(red*255+a//2)//a),min(255,(green*255+a//2)//a),min(255,(blue*255+a//2)//a),a))
    im=Image.frombytes('RGBA',(w,hh),bytes(out))
    if not im.getbbox(): raise ValueError(f'Empty image: {path}')
    return im,x,y

def read_roles(directory):
    directory=pathlib.Path(directory)
    if (directory/'cursors').is_dir(): directory=directory/'cursors'
    result=[]
    for role, aliases in enumerate(ALIASES):
        p=next((directory/n for n in aliases if (directory/n).is_file()),None)
        if p is None: raise ValueError(f'Missing role {role}: {aliases} in {directory}')
        print(f'{role:02}: {p.name}')
        result.append(parse(p))
    return result

def invert(image):
    out=image.copy()
    out.putdata([(255-r,255-g,255-b,a) if a else (0,0,0,0) for r,g,b,a in image.getdata()])
    return out

def build(dark,light,notice,target):
    dark=read_roles(dark)
    light=read_roles(light) if light else [(invert(im),x,y) for im,x,y in dark]
    note=pathlib.Path(notice).read_bytes()
    if not note or len(note)>1000000: raise ValueError('Provide attribution, license text and upstream URL in --notice')
    out=io.BytesIO(); out.write(b'CA01'); out.write(struct.pack('<I',len(note)));out.write(note)
    for im,x,y in dark+light:
        png=io.BytesIO();im.save(png,format='PNG'); b=png.getvalue()
        out.write(struct.pack('<5I',im.width,im.height,x,y,len(b)));out.write(b)
    target=pathlib.Path(target);target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(out.getvalue())
    print(f'Wrote {target} ({len(out.getvalue())} bytes; 26 frames)')

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--slot',choices=['07','08','09','10'],required=True);p.add_argument('--dark',required=True);p.add_argument('--light');p.add_argument('--notice',required=True)
    a=p.parse_args();target=pathlib.Path(__file__).resolve().parents[1]/'assets'/f'{a.slot}.bin';build(a.dark,a.light,a.notice,target)
