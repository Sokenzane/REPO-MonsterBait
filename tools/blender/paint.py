"""Painted enamel, printed transfers and AO ramps. PIL coordinates run down."""
import sys
from pathlib import Path
import numpy as np
try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:
    sys.path.append(str(Path(sys.base_prefix)/'Lib/site-packages'))
    from PIL import Image, ImageDraw, ImageFont

SIZE,PAD=512,4
tiles=dict(back=(0,0,244,192),crown=(244,0,268,192),glass=(0,192,234,160),
           bib=(234,192,168,160),ear=(402,192,110,110),screw=(402,302,50,50),
           lens=(0,352,96,160),toe=(96,352,96,160))
palette=dict(orange='ff781c',edge='ff9a37',rust='943e20',ivory='e4cbaa',
             cream='fff1d2',ink='1a1924',iron='373944',steel='87838a',
             gold='ffdb75',brass='ecac43',bronze='a86023')
for i,name in enumerate(palette):
    tiles[name]=(192+80*(i%4),352+53*(i//4),80,53)


def uv(key,u,v):
    x,y,w,h=tiles[key]
    return ((x+PAD+.5+min(1,max(0,u))*(w-2*PAD-1))/SIZE,
            1-(y+PAD+.5+min(1,max(0,v))*(h-2*PAD-1))/SIZE)


def transfer(key,p):
    x,y,z=p
    if key=='back': return .5+x/184,.5-(z-230)/140
    if key=='crown': return .5-x/184,.5+y/136
    if key=='glass': return .5-x/140,.5-(z-227)/92
    if key=='bib': return .5-x/70,.5-(z-109)/60
    if key=='ear': return .5+np.sign(x)*y/34,.5-(z-229)/34
    if key=='screw': return .5+np.sign(x)*(y-15)/22,.5-(z-130)/22
    if key=='lens': return .5-(x-np.sign(x)*31)/30,.5-(z-229)/46
    if key=='toe': return .5-(x-np.sign(x)*26)/46,.5+(y-9)/66
    raise KeyError(key)


def atlas():
    rng=np.random.default_rng(707)
    sheet=np.full((SIZE,SIZE,3),40,dtype='u1')
    paper,shadow,orange='#fff0cd','#282331','#ff7719'
    for k,(i,j,w,h) in tiles.items():
        w,h=w-2*PAD,h-2*PAD
        y,x=np.mgrid[0:h,0:w]/np.array([h-1,w-1])[:,None,None]
        r=((2*x-1)**2+(2*y-1)**2)**.5
        base=bytes.fromhex(palette.get(k,'ff7a1a'))
        color=np.array(list(base),float)
        if k in palette:
            value=(1.08-.69*y)*(1+.046*np.sin(10*x))
        else:
            value=1.07-.14*y-.07*r
        if k=='glass':
            color=np.array([38,44,64])
            value=.33+1.25*np.exp(-((y+.22*(x-.5)**2-.15)*7)**2)+.32*r
        if k=='lens':
            color=np.full(3,249)
            value=.99-.28*r**3+.035*np.cos(6*y)
        if k=='bib':
            color=np.array([255,242,212])
        if k=='screw':
            color=np.array([164,165,168])
        im=Image.fromarray(np.clip(color*value[...,None],0,255).astype('u1'))
        d=ImageDraw.Draw(im)
        def label(pos,text,size,fill):
            d.text(pos,text,font=ImageFont.truetype('arialbd.ttf',size),anchor='mm',fill=fill)
        def bolt(cx,cy,a):
            for t,fill in [(a,shadow),(a-1,'#afa9a1')]:
                d.ellipse((cx-t,cy-t,cx+t,cy+t),fill)
            t=a*.54
            d.line((cx-t,cy+t,cx+t,cy-t),shadow,max(1,a//4))
        if k=='glass':
            d.arc((10,12,w-10,134),208,292,'#555f76',3)
            d.arc((15,18,w-15,129),212,240,'#81889b',2)
            for a in [28,36,184,192]:
                d.line((a,102,a+4,95),'#f77b38',4)
            d.line((101,102,107,102,112,107,116,107,121,102,126,102),'#ecbb87',3)
        if k=='lens':
            d.ellipse((20,22,36,42),'white')
        if k=='crown':
            for a,b in [(161,175),(180,183)]:
                d.rectangle((a,0,b,h),paper)
        if k=='back':
            for a,b in [(76,79),(84,97)]:
                d.rectangle((a,0,b,33),paper)
            for a in (41,194):
                for b in (46,137): bolt(a,b,6)
            for a in range(5):
                wid=42-abs(a-2)*4
                yy=53+10*a
                d.rounded_rectangle((118-wid,yy,118+wid,yy+7),4,'#ffb342')
                d.rounded_rectangle((118-wid,yy,118+wid,yy+5),3,shadow)
            d.rounded_rectangle((76,112,160,140),4,'#a54416')
            d.rounded_rectangle((76,110,160,138),4,paper)
            label((118,124),'MB-07',21,shadow)
        if k=='bib':
            for a in (18,141):
                for b in (22,129): bolt(a,b,6)
            d.rounded_rectangle((32,18,127,81),24,shadow)
            for a in range(7):
                t=[5,12,17,24,17,12,5][a]
                d.rounded_rectangle((41+a*12,49-t,46+a*12,49+t),3,orange if a==3 else paper)
            d.rounded_rectangle((32,92,127,129),6,'#cfbda1')
            d.rounded_rectangle((33,94,126,129),6,shadow)
            label((80,111),'MB-07',25,paper)
        if k=='ear':
            d.ellipse((5,5,96,96),shadow)
            d.ellipse((11,11,90,90),'#403948')
            d.polygon([(49,20),(70,20),(53,44),(68,44),(35,82),(44,55),(30,55)],paper)
        if k=='screw': bolt(21,21,20)
        if k=='toe':
            d.rectangle((0,21,w,27),paper)
            d.rectangle((0,31,w,33),paper)
        if k in ('crown','toe','bib','back','ear','orange','edge','brass'):
            for _ in range(w*h//255):
                a,b=rng.integers([w,h])
                length=int(rng.choice([1,1,1,2,2,4,7]))
                if k=='bib' and 28<a<132: continue
                d.line((a,b+1,a+length,b-length//2+1),'#ffc576')
                d.line((a,b,a+length,b-length//2),'#a35432' if k!='bib' else '#958373')
        pixels=np.asarray(im).astype(float)
        if k!='lens':
            pixels+=rng.normal(0,2.7,(h,w,1))
        sheet[j:j+h+2*PAD,i:i+w+2*PAD]=np.pad(pixels.clip(0,255).astype('u1'),
                                               ((PAD,PAD),(PAD,PAD),(0,0)),mode='edge')
    return sheet
