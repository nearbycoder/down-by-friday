import re,subprocess
src=open('$HOME/Sites/down-by-friday/game/Assets/UI/UiKit.cs').read()+open('$HOME/Sites/down-by-friday/game/Assets/UI/Screens.Yard.cs').read()
it=[]; 
blk=src[src.index('public const string LetGo'):src.index('public static string For(')]
for n,p in re.findall(r'(\w+) = "([^"]+)"',blk): it.append((n,p))
kb=src[src.index('static string KeepIcon'):]
for n,p in re.findall(r'"(\w+)"(?: or "\w+")? => "([^"]+)"',kb): it.append((n,p))
def conv(p):
    p=re.sub(r'O([\d.]+) ([\d.]+) ([\d.]+)',lambda m:(lambda x,y,r:f'M{x+r} {y} A{r} {r} 0 1 1 {x-r} {y} A{r} {r} 0 1 1 {x+r} {y} Z')(*map(float,m.groups())),p)
    dots=[tuple(map(float,m)) for m in re.findall(r'D([\d.]+) ([\d.]+) ([\d.]+)',p)]; p=re.sub(r'D[\d. ]+','',p).replace('X',''); return p,dots
W=9; o=[]
for i,(n,p) in enumerate(it):
    q,d=conv(p); x=i%W*100+14; y=i//W*110+8
    o.append(f'<g transform="translate({x},{y}) scale(3)"><path d="{q}" fill="{"#1E2322" if n=="Hand" else "none"}" stroke="#1E2322" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>'+''.join(f'<circle cx="{a}" cy="{b}" r="{c}"/>' for a,b,c in d)+f'</g><text x="{x+36}" y="{y+90}" font-size="12" text-anchor="middle">{n}</text>')
h=(len(it)+W-1)//W*110+10
open('icons.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W*100}" height="{h}"><rect width="100%" height="100%" fill="#EFE6D0"/>'+''.join(o)+'</svg>')
