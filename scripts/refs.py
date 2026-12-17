import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json,numpy as np
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
vt=json.load(open('vtables.json')); inv={base+r:n for n,l in vt.items() for r in l}
a=int(sys.argv[1],16); rng=int(sys.argv[2],16)
res=[]
for r,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
    if sz>0x20000000: continue
    d=p.read(r,sz)
    if not d: continue
    v=np.frombuffer(d[:len(d)//8*8],dtype=np.uint64)
    for i in np.nonzero((v>=a-rng)&(v<=a))[0]: res.append((r+8*int(i),int(v[i])))
for loc,val in res[:40]:
    lab=f'IMG+{loc-base:x}' if base<=loc<base+size else hex(loc)
    # owner of loc
    own=None
    if not (base<=loc<base+size):
        for back in range(0,0x6000,8):
            q=p.u64(loc-back)
            if q in inv: own=(inv[q],hex(back)); break
    print(lab,'->',hex(val),f'(target-{a-val:#x})',own)
