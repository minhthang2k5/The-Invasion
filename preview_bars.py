from PIL import Image, ImageDraw, ImageFont, ImageColor
from pathlib import Path
import xml.etree.ElementTree as ET
import re

folder=Path('MermaidQueenBossBars')
for file in sorted(folder.glob('*.svg')):
 root=ET.parse(file).getroot()
 im=Image.new('RGBA',(1200,250),(0,0,0,0))
 gradients={}
 for el in root.iter():
  if el.tag.endswith('Gradient'):
   gradients[el.attrib['id']]=[(float(t.get('offset','0')),ImageColor.getrgb(t.get('stop-color'))) for t in el]
 for el in root:
  tag=el.tag.split('}')[-1]; a=el.attrib; draw=ImageDraw.Draw(im)
  if tag=='polygon':
   pts=[tuple(map(float,p.split(','))) for p in a['points'].split()]; fill=a['fill']
   if fill.startswith('url'):
    key=fill[5:-1]; stops=gradients[key]; mask=Image.new('L',im.size); ImageDraw.Draw(mask).polygon(pts,fill=255)
    layer=Image.new('RGBA',im.size); d=ImageDraw.Draw(layer); ys=[p[1] for p in pts]; lo=int(min(ys)); hi=int(max(ys))
    for y in range(lo,hi+1):
     t=(y-lo)/max(1,hi-lo); j=next((i for i in range(1,len(stops)) if stops[i][0]>=t),len(stops)-1); v,c=stops[j-1]; w,e=stops[j]; f=max(0,min(1,(t-v)/max(.0001,w-v))); color=tuple(round(c[k]+(e[k]-c[k])*f) for k in range(3)); d.line((0,y,1200,y),fill=color+(255,))
    im.paste(layer,(0,0),mask)
   else: draw.polygon(pts,fill=fill)
   if a.get('stroke','none')!='none': ImageDraw.Draw(im).line(pts+[pts[0]],fill=a['stroke'],width=max(1,round(float(a.get('stroke-width',1)))),joint='curve')
  elif tag=='text':
   try: font=ImageFont.truetype('georgiab.ttf',19)
   except OSError: font=ImageFont.truetype('arial.ttf',19)
   draw.text((597,72),el.text,font=font,fill=a['fill'],anchor='mm')
  elif tag=='path': draw.line((125,111,1060,111),fill=(255,255,255,130),width=2)
 im.save(file.with_suffix('.png'))
