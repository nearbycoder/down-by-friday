import struct,sys,os
def read(p):
    d=open(p,'rb').read(); o=0
    def s():
        nonlocal o
        n=struct.unpack_from('<I',d,o)[0]; o+=4; r=d[o:o+n].decode(); o+=n; return r
    def u():
        nonlocal o
        r=struct.unpack_from('<I',d,o)[0]; o+=4; return r
    assert s()=='BSM2'; parts=[]
    for i in range(u()):
        node=s(); mat=s(); n=u(); vs=[struct.unpack_from('<6fI',d,o+28*k) for k in range(n)]; o+=28*n; m=u(); idx=struct.unpack_from('<%dI'%m,d,o); o+=4*m; parts.append((node,mat,vs,idx))
    return parts
if __name__=='__main__':
    R='$HOME/Sites/down-by-friday/models/out/'
    detail='-v' in sys.argv
    for n in [a for a in sys.argv[1:] if a[0]!='-']:
        ps=read(R+n+'.bsm'); P=[v for q in ps for v in q[2]]
        lo=[min(v[k] for v in P) for k in range(3)]; hi=[max(v[k] for v in P) for k in range(3)]
        bad=sum(1 for v in P if any(x!=x or abs(x)>50 for x in v[:6]))
        print('%-16s %5d tris %5d verts  x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f  W %.3f H %.3f D %.3f bad %d'%(n,sum(len(q[3])//3 for q in ps),len(P),lo[0],hi[0],lo[1],hi[1],lo[2],hi[2],hi[0]-lo[0],hi[1]-lo[1],hi[2]-lo[2],bad))
        if detail:
            for q in ps: print('     %-28s %5d'%(q[1],len(q[3])//3))
