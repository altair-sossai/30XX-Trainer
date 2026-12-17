import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,struct,numpy as np
p=Proc(pid_of()); base,size=module_base(p); pl=p.u64(base+0xA79BE0)
areas=[(pl,0x8000),(base+0xA00000,0x100000),(base+0x4B00000,0x300000)]
snap={}
for a,n in areas:
    d=p.read(a,n); arr=np.frombuffer(d[:len(d)//4*4],dtype=np.int32)
    snap[a]=arr.copy()
if sys.argv[1]=='save':
    np.savez('tri_snap.npz',**{hex(k):v for k,v in snap.items()})
else:
    old=np.load('tri_snap.npz')
    for a,n in areas:
        o=old[hex(a)]; c=snap[a]; idx=np.nonzero(o!=c)[0]
        for i in idx:
            i=int(i); ad=a+4*i
            if 0<=o[i]<=10 or 0<=c[i]<=10:
                lab=f'IMG+{ad-base:x}' if base<=ad<base+size else f'player+{ad-pl:x}'
                print(lab,int(o[i]),'->',int(c[i]))
