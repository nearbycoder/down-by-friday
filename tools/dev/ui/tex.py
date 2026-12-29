# Tileable paper grain, enamel and board textures: RGBA overlays, 256 px, pure Python.
import zlib,struct,random,math
def png(fn,w,h,px):
    raw=b''.join(b'\0'+bytes(px[y*w*4:(y+1)*w*4]) for y in range(h))
    def ch(t,d): return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(fn,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw,9))+ch(b'IEND',b''))
def noise(w,h,cx,cy,rng):
    g=[[rng.random() for _ in range(cx)] for _ in range(cy)]; o=[0.0]*(w*h); s=lambda t:t*t*(3-2*t)
    for y in range(h):
        fy=y*cy/h; iy=int(fy); ty=s(fy-iy); a=g[iy%cy]; b=g[(iy+1)%cy]
        for x in range(w):
            fx=x*cx/w; ix=int(fx); tx=s(fx-ix); i0=ix%cx; i1=(ix+1)%cx
            o[y*w+x]=(a[i0]*(1-tx)+a[i1]*tx)*(1-ty)+(b[i0]*(1-tx)+b[i1]*tx)*ty
    return o
def mix(*l):
    n=len(l[0][0]); o=[0.0]*n; t=sum(k for _,k in l)
    for a,k in l:
        for i in range(n): o[i]+=a[i]*k/t
    return o
W=256; r=random.Random(7); D='$HOME/Sites/down-by-friday/game/Assets/UI/Resources/DBFUI/'
def out(fn,v,dark,light,ka,kb,gamma=1.0):
    px=bytearray(W*W*4)
    for i,q in enumerate(v):
        d=(q-.5)*2
        c,a=(dark,-d*ka) if d<0 else (light,d*kb)
        a=max(0,min(1,a)); px[i*4:i*4+4]=bytes((c[0],c[1],c[2],int(a*255)))
    png(D+fn,W,W,px)
def lines(v,n,ln,amp,r,ang=None):
    for _ in range(n):
        x=r.random()*W; y=r.random()*W; a=r.random()*math.pi*2 if ang is None else ang+r.uniform(-.05,.05); c=r.choice((-1,-1,1))*amp*r.uniform(.4,1); l=r.uniform(.4,1)*ln; k=r.uniform(-.05,.05)
        for s in range(int(l)):
            x+=math.cos(a); y+=math.sin(a); a+=k*.3; i=(int(y)%W)*W+int(x)%W; v[i]+=c*math.sin(math.pi*s/l)
# paper: cloudy, fine tooth, fibres, a few specks
v=mix((noise(W,W,3,3,r),1.2),(noise(W,W,9,9,r),.8),(noise(W,W,40,40,r),.6),(noise(W,W,128,128,r),1.5)); lines(v,420,14,.16,r)
for _ in range(60): v[r.randrange(W*W)]-=.5
out('grain.png',v,(74,48,20),(255,252,240),.42,.34)
# enamel: slow waves in the glaze, pinholes, hair scratches, small rust freckles
v=mix((noise(W,W,4,5,r),2.4),(noise(W,W,13,11,r),1.0),(noise(W,W,90,90,r),.35)); lines(v,26,60,.18,r)
for _ in range(26):
    x=r.randrange(W); y=r.randrange(W); q=r.choice((1,1,1,2,2,3))
    for dy in range(-q,q+1):
        for dx in range(-q,q+1):
            if dx*dx+dy*dy<=q*q+r.random()*2-1: v[((y+dy)%W)*W+(x+dx)%W]-=.85
out('enamel.png',v,(66,30,12),(255,255,250),.42,.36)
# board: a workshop back board, long grain
v=mix((noise(W,W,3,40,r),2.2),(noise(W,W,6,110,r),1.4),(noise(W,W,60,128,r),.6),(noise(W,W,3,5,r),1.2)); lines(v,120,90,.12,r,0)
for _ in range(9):
    x=r.randrange(W); y=r.randrange(W)
    for dy in range(-2,3):
        for dx in range(-2,3):
            if dx*dx+dy*dy<=4: v[((y+dy)%W)*W+(x+dx)%W]-=.9
out('board.png',v,(18,10,5),(214,170,116),.75,.3)
