"""Paint a deterministic, padded 4x4 material atlas for the workbench."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
import random, io, struct, sys

storage = '--storage' in sys.argv

out = Path(__file__).resolve().parents[1] / 'workbench'
out.mkdir(exist_ok=True)
rng = np.random.default_rng(432)
random.seed(432)
colors=['394141','1c2425','898679','d58a37','773f2e','56706a','cebda0','a66a38',
        '1c3733','d09a44','434745','313937','333732','a64830','9befc9','ffe3ab']
atlas=Image.new('RGB',(2048,2048))
def label(text,xy,size,color):
    font=ImageFont.truetype('/usr/share/fonts/adobe-source-code-pro-fonts/SourceCodePro-Bold.otf',size)
    d.text(xy,text,font=font,anchor='mm',fill=color)
for i,c in enumerate(colors):
    im=Image.new('RGB',(512,512),'#'+c)
    d=ImageDraw.Draw(im)
    ink='#202629'
    mint='#86ffce'
    if i==8: # diagnostic CRT
        for x in range(16,512,24):
            d.line((x,0,x,512),'#204c42',1)
            d.line((0,x,512,x),'#204c42',1)
        label('PAF    /    DIAGNOSTICS',(256,60),27,mint)
        d.line((40,90,472,90),mint,3)
        for a,b in [(120,150),(330,380)]:
            for y in range(a,b,13): d.line((325,y,random.randint(380,470),y),mint,5)
        for y,l in [(206,122),(251,100),(296,75)]:
            d.rectangle((324,y,465,y+22),outline=mint,width=2)
            d.rectangle((328,y+4,328+l,y+18),mint)
        for side in (-1,1):
            def hull(poly): d.line([(169+side*x,y) for x,y in poly],mint,5)
            hull([(0,162),(38,143),(91,172),(76,233),(63,308),(43,346),(0,358)])
            hull([(0,200),(29,196),(79,181),(109,212),(95,251),(74,245)])
            hull([(0,265),(34,260),(73,232)])
            for y in range(284,340,18): hull([(0,y),(47,y-8)])
        d.line((40,420,472,420),mint,3)
        label('SYS   03       //       READY',(256,449),24,mint)
        for y in range(0,512,5): d.line((0,y,512,y),'#27534b')
    if i==9:
        for x in range(-512,700,126): d.polygon([(x,0),(x+61,0),(x+255,512),(x+194,512)],ink)
    if i==10:
        for x in range(0,530,24):
            for y in range(0,530,24):
                d.ellipse((x-6,y-6,x+6,y+9),'#747468')
                d.ellipse((x-6,y-6,x+6,y+6),ink)
    if i==11:
        for y in range(31,496,41):
            d.rounded_rectangle((32,y,480,y+24),radius=8,fill='#171c1d')
            d.line((42,y+26,468,y+26),'#848173',5)
    if i==12:
        d.rectangle((17,25,495,487),outline='#c3b694',width=11)
        label('PAF',(256,190),182,'#e2d4ac')
        label('S T A .  0 1',(256,363),52,'#e0ab51')
    # Storage uses the same chipped steel and enamel as the station. Replace only
    # tiles that are unused by the storage meshes with stencils for their lids and fronts.
    tags = {8: ('CHIPS', '#74c5b5'), 10: ('SERVOS', '#e6a94c'), 12: ('FRAMES', '#a6bbcc'),
            13: ('PLATES', '#dd7951'), 15: ('MODULES', '#dad0a0')}
    if storage and i in tags:
        name, accent = tags[i]
        d.rectangle((0,0,511,511), '#222b2b')
        d.rectangle((23,23,489,489), outline=accent, width=9)
        d.rectangle((30,302,482,480),accent)
        label(name,(256,383),92 if i != 15 else 84,ink)
        if i==8:
            for a in range(193,323,42):
                d.line((a,52,a,287),accent,14)
                d.line((144,a-88,368,a-88),accent,14)
            d.rectangle((169,76,343,261),ink,accent,16)
            d.rectangle((213,121,299,215),accent)
        if i==10:
            d.rounded_rectangle((141,94,328,246),19,outline=accent,width=18)
            d.rectangle((326,140,401,200),accent)
            for x in (179,211,243): d.line((x,100,x,236),accent,12)
            d.line((140,130,104,130,104,67),accent,14)
            d.line((140,204,104,204,104,272),accent,14)
        if i==12:
            for x in (154,322): d.rectangle((x,62,x+36,279),accent)
            for y in (86,220): d.rectangle((187,y,324,y+30),accent)
            d.line((188,232,324,94),accent,26)
        if i==13:
            for y in (190,132,74):
                pts=[(117,y+50),(180,y),(395,y),(332,y+50)]
                d.polygon(pts,accent)
                d.line(pts+[pts[0]],ink,7)
        if i==15:
            for x in (153,268):
                for y in (65,181): d.rounded_rectangle((x,y,x+90,y+90),9,fill=accent)
    if i not in (8,14,15) or (storage and i in tags):
        for _ in range(310):
            x,y=random.randrange(512),random.randrange(512)
            d.line((x,y,x+random.randrange(-2,22),y+random.randrange(-3,4)),random.choice(['#514239','#b5ab91','#443a31']),1)
        for _ in range(125):
            x,y=random.randrange(512),random.randrange(512)
            if random.random()<.5: x=random.choice([12,498])+random.randint(-6,6)
            else: y=random.choice([12,498])+random.randint(-6,6)
            d.ellipse((x,y,x+random.randint(1,13),y+random.randint(1,6)),random.choice(['#76503b','#b0a991','#383431']))
        def noise(n):
            a=rng.normal(size=(n,n)).astype('float32')
            return np.asarray(Image.fromarray(a).resize((512,512),Image.Resampling.BICUBIC))
        Y,X=np.mgrid[:512,:512]
        edge=np.minimum.reduce([Y,X,511-X,511-Y])
        shade=noise(512)*8+noise(65)*5+noise(14)*7+noise(5)*6
        shade+=np.maximum(0,18-edge)*1.8
        rust=np.clip((noise(9)+noise(76)*.4+noise(512)*.36-1.45)*.65,0,.68)[:,:,None]
        im=Image.fromarray(np.clip((np.array(im)+shade[:,:,None])*(1-rust)+rust*[123,66,41],0,255).astype('uint8'))
    atlas.paste(im,((i%4)*512,(i//4)*512))
# Save a complete BC1 mip chain so distant details are filtered and lower settings can drop levels.
def bc1(im):
    stream=io.BytesIO()
    im.save(stream,format='DDS',pixel_format='DXT1')
    return stream.getvalue()
if storage:
    atlas=atlas.resize((1024,1024),Image.Resampling.LANCZOS)
size=atlas.width
levels=size.bit_length()
data=bytearray(bc1(atlas))
assert data[84:88]==b'DXT1' and len(data)==128+size*size//2
for level in range(1,levels):
    side=size >> level
    mip=atlas.resize((side,side),Image.Resampling.LANCZOS)
    data.extend(bc1(mip)[128:])
struct.pack_into('<I',data,8,struct.unpack_from('<I',data,8)[0]|0x20000)
struct.pack_into('<I',data,28,levels)
struct.pack_into('<I',data,108,0x401008)
name='Storage' if storage else 'Station'
(out/f'PAF_{name}.dds').write_bytes(data)
# Blender's editable source uses a lossless packed copy.
atlas.save(out.parent/f'art/{name}Atlas.png')
