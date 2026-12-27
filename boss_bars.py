from pathlib import Path
import math

out = Path('MermaidQueenBossBars')
out.mkdir(exist_ok=True)
styles = [
 ('01_Pearl_Queen', '#123c59', '#13d9dd', '#d4fff4', '#d9ba77', '#685030', 'PEARL SOVEREIGN'),
 ('02_Abyss_Queen', '#28143e', '#b74cff', '#f4bcff', '#9878bf', '#443054', 'ABYSSAL QUEEN'),
 ('03_Coral_Queen', '#47253d', '#ff665e', '#ffdc9c', '#e4a477', '#794e47', 'CORAL EMPRESS'),
]
for idx,(name,dark,bright,shine,metal,edge,label) in enumerate(styles):
 def poly(points, fill, stroke='none', sw=1):
  return f'<polygon points="{points}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round"/>'
 s = [f'''<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="250" viewBox="0 0 1200 250">
 <defs>
 <linearGradient id="metal" x2="0" y2="1"><stop stop-color="{shine}"/><stop offset=".28" stop-color="{metal}"/><stop offset=".56" stop-color="{edge}"/><stop offset=".78" stop-color="{metal}"/><stop offset="1" stop-color="{edge}"/></linearGradient>
 <linearGradient id="hp" x2="0" y2="1"><stop stop-color="{shine}"/><stop offset=".24" stop-color="{bright}"/><stop offset=".65" stop-color="{bright}"/><stop offset="1" stop-color="{dark}"/></linearGradient>
 <radialGradient id="gem"><stop stop-color="white"/><stop offset=".24" stop-color="{shine}"/><stop offset=".65" stop-color="{bright}"/><stop offset="1" stop-color="{dark}"/></radialGradient>
 </defs>''']
 # layered silhouette and inset
 s.append(poly('100,91 1092,91 1148,112 1182,125 1148,138 1092,159 100,159 67,125','url(#metal)',edge,3))
 s.append(poly('115,100 1090,100 1136,116 1155,125 1136,134 1090,150 115,150 84,125',dark,edge,2))
 s.append(poly('120,106 1069,106 1112,125 1069,144 120,144 96,125','url(#hp)',metal,1.5))
 s.append('<path d="M125 111 H1060" stroke="white" stroke-opacity=".55" stroke-width="2"/>')
 for x in range(230,1050,105 if idx!=1 else 82):
  s.append(poly(f'{x},106 {x+5},106 {x-8},144 {x-13},144',dark))
 # ornament along frame
 for x in range(230,1090,65):
  s.append(poly(f'{x},92 {x+5},96 {x},99 {x-5},96',metal,edge,0.7))
  s.append(poly(f'{x},151 {x+5},155 {x},158 {x-5},155',metal,edge,0.7))
 # upper nameplate
 s.append(poly('357,55 834,55 865,72 833,87 357,87 329,72','url(#metal)',edge,2))
 s.append(poly('362,59 830,59 852,72 830,82 362,82 342,72',dark))
 s.append(f'<text x="597" y="77" text-anchor="middle" font-family="Georgia,serif" font-weight="bold" font-size="19" letter-spacing="4" fill="{shine}">{label}</text>')
 # left crest, shell / abyss spines / coral fan
 if idx==0:
  for a in range(-65,66,13):
   r=math.radians(a); x=84+57*math.sin(r); y=121-72*math.cos(r)
   s.append(poly(f'84,143 {x-9:.1f},{y+8:.1f} {x:.1f},{y:.1f} {x+9:.1f},{y+8:.1f}','url(#metal)',edge,1.5))
 elif idx==1:
  s.append(poly('23,125 43,108 30,67 64,86 83,31 101,86 139,65 126,108 148,125 119,151 83,184 48,151','url(#metal)',edge,3))
  s.append(poly('37,124 83,49 134,124 83,169',dark,metal,2))
 else:
  for a in range(-65,66,22):
   r=math.radians(a); x=84+59*math.sin(r); y=123-78*math.cos(r)
   s.append(poly(f'74,141 {x-7:.1f},{y+9:.1f} {x:.1f},{y:.1f} {x+8:.1f},{y+14:.1f} 94,141','url(#metal)',edge,1.5))
 s.append(poly('84,84 112,105 119,133 101,158 84,174 65,158 48,133 55,105','url(#metal)',edge,2))
 s.append(poly('84,94 105,111 108,133 84,157 60,133 63,111','url(#gem)',dark,2))
 s.append(poly('84,102 94,120 84,140 74,120',shine,metal,1))
 # small tail fin at right
 s.append(poly('1105,125 1129,103 1159,94 1146,114 1184,125 1146,136 1159,156 1129,147','url(#metal)',edge,2))
 s.append(poly('1118,125 1147,111 1138,125 1147,139','url(#gem)',edge,1))
 s.append('</svg>')
 (out/(name+'.svg')).write_text(''.join(s),encoding='utf-8')
print('Created',out.resolve())
