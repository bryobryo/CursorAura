'''Build the three upstream cursor packs from local GitHub source ZIPs.
Requires Python 3.11+, Pillow, Inkscape 1.4 on PATH. No upstream scripts executed.
Usage: python tools/import_upstream.py CAPITAINE.zip BREEZE.zip BIBATA.zip
'''
import argparse, concurrent.futures, hashlib, io, json, pathlib, posixpath, struct, subprocess, tempfile, tomllib, zipfile, re
from PIL import Image, ImageDraw
from import_xcursor import parse
ROOT=pathlib.Path(__file__).resolve().parents[1]
SRC=ROOT/'third_party'; ASSETS=ROOT/'assets'
CAP=['default','text','wait','crosshair','up-arrow','size_fdiag','size_bdiag','size_hor','size_ver','fleur','not-allowed','pointer','progress']
BIB=['left_ptr','xterm','wait','crosshair','right_ptr','bd_double_arrow','fd_double_arrow','sb_h_double_arrow','sb_v_double_arrow','move','circle','hand2','left_ptr_watch']

def archive(path):
    z=zipfile.ZipFile(path); root=z.namelist()[0].split('/')[0]+'/'
    return z,root,hashlib.sha256(pathlib.Path(path).read_bytes()).hexdigest()
def get(z,root,name):return z.read(root+name)
def save(folder,name,data):
    p=folder/name;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(data);return p

def render(data,side):
    # All inputs are local upstream SVGs; reject external references.
    if re.search(rb'(?:href|src)\s*=\s*[\"\'](?!#|data:)',data,re.I):raise ValueError('External SVG reference')
    with tempfile.TemporaryDirectory() as t:
        p=pathlib.Path(t);(p/'in.svg').write_bytes(data)
        subprocess.run(['inkscape',str(p/'in.svg'),'--export-type=png','--export-filename='+str(p/'out.png'),'--export-area-page','--export-width='+str(side),'--export-height='+str(side)],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
        with Image.open(p/'out.png') as im:return im.convert('RGBA')

def pack(slot,frames,notice):
    if slot in ('07','09'):
        notice+='\n\n'+(SRC/'GPL-3.txt').read_text()
    note=notice.encode('utf-8');out=io.BytesIO();out.write(b'CA01'+struct.pack('<I',len(note))+note)
    metadata=[]
    for im,x,y,origin in frames:
        assert im.mode=='RGBA' and im.getbbox() and 0<=x<im.width and 0<=y<im.height
        b=io.BytesIO();im.save(b,format='PNG');raw=b.getvalue();out.write(struct.pack('<5I',im.width,im.height,x,y,len(raw))+raw)
        metadata.append(dict(source=origin,width=im.width,height=im.height,hotspot=[x,y],sha256=hashlib.sha256(raw).hexdigest()))
    assert len(frames)==26
    save(ASSETS,slot+'.bin',out.getvalue());save(ASSETS,slot+'-notice.txt',note)
    save(SRC,slot+'-frames.json',json.dumps(metadata,indent=2).encode())
    return frames

def cap(path):
    z,r,digest=archive(path); folder=SRC/'Capitaine'; license=get(z,r,'COPYING');save(folder,'COPYING',license)
    jobs=[]
    for variant in ['dark','light']:
        for name in CAP:
            anim=name in ('wait','progress');spec='src/config/'+('animated' if anim else 'static')+'/'+name+'.spec';s=get(z,r,spec);save(folder,spec,s)
            x,y=map(int,s.split()[:2]); svg='src/svg/'+variant+'/'+name+('-00' if anim else '')+'.svg'; data=get(z,r,svg);save(folder,svg,data);jobs.append((data,x*4,y*4,svg))
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as ex:frames=list(ex.map(lambda j:(render(j[0],96),*j[1:]),jobs))
    note='Capitaine Cursors — Keefer Rourke and contributors\nhttps://github.com/keeferrourke/capitaine-cursors\nSource ZIP SHA-256: '+digest+'\nLGPL-3.0-or-later. Rasterized upstream dark/light SVGs at 96px; hotspots scaled from upstream 24px specs. First animation frame only. Source files: third_party/Capitaine.\n\n'+license.decode()
    return pack('07',frames,note)

def breeze(path):
    z,r,digest=archive(path);folder=SRC/'Breeze';frames=[];notes=[]
    for variant in ['Breeze','Breeze_Light']:
        base='cursors/'+variant+'/'
        for f in ['AUTHORS','COPYING','COPYING-ICONS']:save(folder,base+f,get(z,r,base+f))
        for name in CAP:
            source=base+variant+'/cursors/'+name;data=get(z,r,source)
            assert data[:4]==b'Xcur';
            # Store the original SVG for corresponding source and the selected Xcursor for exact regeneration.
            svg=base+'src/svg/'+name+('-01' if name in ('wait','progress') else '')+'.svg';save(folder,svg,get(z,r,svg))
            p=save(folder,source,data); im,x,y=parse(p);frames.append((im,x,y,source))
    for f in ['COPYING','COPYING-ICONS','AUTHORS']:notes.append(get(z,r,'cursors/Breeze/'+f).decode())
    note='KDE Breeze / Breeze Light — Ken Vermette and KDE contributors\nhttps://github.com/KDE/breeze/tree/master/cursors\nSource ZIP SHA-256: '+digest+'\nExtracted upstream Xcursor frames without recoloring; first animation frame only. Upstream ships COPYING (GPLv2) and COPYING-ICONS (LGPLv3+ artwork notice); both preserved; confirm exact cursor-specific terms before redistribution. Source files: third_party/Breeze.\n\n'+'\n\n'.join(notes)
    return pack('09',frames,note)

def bib(path):
    z,r,digest=archive(path);folder=SRC/'Bibata';lic=get(z,r,'LICENSE');save(folder,'LICENSE',lic)
    cfg='configs/normal/win_rg.build.toml'; raw=get(z,r,cfg);save(folder,cfg,raw); spec=tomllib.loads(raw.decode())['cursors'];fallback=spec['fallback_settings']
    rc=get(z,r,'render.json');save(folder,'render.json',rc);colors=json.loads(rc)
    jobs=[]
    for variant in ['Bibata-Modern-Classic','Bibata-Modern-Ice']:
        for name in BIB:
            if name in ('wait','left_ptr_watch'):
                alias='svg/modern/'+name;target=get(z,r,alias).decode();svg=posixpath.normpath(posixpath.join(posixpath.dirname(alias),target))+'/'+name+'-01.svg'
            else:
                alias='svg/modern/'+name+'.svg';target=get(z,r,alias).decode();svg=posixpath.normpath(posixpath.join(posixpath.dirname(alias),target))
            data=get(z,r,svg);save(folder,svg,data);save(folder,alias+'.link.txt',target.encode())
            # Use upstream palette, simultaneous substitutions (avoid replacing a replaced color).
            palette={c['match'].upper():c['replace'] for c in colors[variant]['colors']};recolored=re.sub(rb'#[0-9a-fA-F]{6}\b',lambda m:palette.get(m.group().decode().upper(),m.group().decode()).encode(),data)
            # 128px raster: scale upstream 256px Windows hotspot coordinate by 1/2.
            role=spec[name];x=round(role.get('x_hotspot',fallback['x_hotspot'])/2);y=round(role.get('y_hotspot',fallback['y_hotspot'])/2)
            jobs.append((recolored,x,y,variant+': '+svg))
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as ex:frames=list(ex.map(lambda j:(render(j[0],128),*j[1:]),jobs))
    note='Bibata Cursor — ful1e5 and contributors\nhttps://github.com/ful1e5/Bibata_Cursor\nSource ZIP SHA-256: '+digest+'\nGPL-3.0 (upstream LICENSE). Modern Classic/Ice palette from render.json; upstream Windows role mappings and hotspots scaled from 256 to 128px, nearest integer. First animation frame only. Source files: third_party/Bibata.\n\n'+lic.decode()
    return pack('10',frames,note)

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('capitaine');p.add_argument('breeze');p.add_argument('bibata');a=p.parse_args()
    cap(a.capitaine);print('07 Capitaine ready',flush=True);breeze(a.breeze);print('09 Breeze ready',flush=True);bib(a.bibata);print('10 Bibata ready',flush=True)
