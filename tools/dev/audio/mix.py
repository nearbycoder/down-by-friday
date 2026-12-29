import sys; sys.path.insert(0,'$HOME/Sites/down-by-friday/audio')
from check import *; from PIL import Image, ImageDraw
names=sys.argv[2:]; im=Image.new("RGB",(1360,len(names)*250),(12,12,16)); d=ImageDraw.Draw(im)
L={l.split()[0]:float(l.split()[1]) for l in open(OUT+"/music.txt")}
for i,n in enumerate(names):
    if os.path.exists(f"{OUT}/mus_{n}_bed.ogg"):
        S=[load(f"mus_{n}_{k}") for k in ("bed","rhythm","melody")]; S=[np.repeat(x,2,0) if len(x)==1 else x for x in S]; m=max(x.shape[1] for x in S); x=sum(np.pad(q,((0,0),(0,m-q.shape[1]))) for q in S)
    else: x=load("mus_"+n)
    LL=T(L["mus_"+n]); y=x[:,:LL].copy(); t=x[:,LL:]; y[:,:t.shape[1]]+=t   # as heard from the second time round
    j=np.abs(np.diff(np.concatenate([y[:,-2000:],y[:,:2000]],1),axis=1)).max(0); 
    # octave band balance
    b=[round(band(y,a,c),1) for a,c in ((30,80),(80,160),(160,320),(320,640),(640,1250),(1250,2500),(2500,5000),(5000,12000))]
    corr=np.corrcoef(y)[0,1]
    print(n,"lufs %.1f pk %.1f seamjump %.4f (typ %.4f) corr %.2f bands"%(lufs(y),20*np.log10(np.abs(y).max()),j[1990:2010].max(),np.percentile(j,99),corr),b)
    s=spec(y,1340,200,9000); c=np.stack([np.clip(s*2.2-.2,0,1),np.clip(s*1.8-.75,0,1),np.clip(.35*s+np.clip(s*3-2.2,0,1),0,1)],-1); im.paste(Image.fromarray((c*255).astype(np.uint8)),(0,i*250+16)); d.text((4,i*250+2),n,fill=(230,230,230)); e=np.abs(y).max(0); k=len(e)//1340; e=e[:k*1340].reshape(-1,k).max(1)
    for q,v in enumerate(e): d.line([(q,i*250+232-v*16),(q,i*250+232+v*16)],fill=(120,200,160))
im.save(sys.argv[1])
