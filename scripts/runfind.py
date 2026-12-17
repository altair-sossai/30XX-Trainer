import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,numpy as np
p=Proc(pid_of()); base,size=module_base(p)
ids=json.load(open('itemids.json')); inv={v:k for k,v in ids.items()}
valid=np.array(sorted(v for v in inv if v>=100 and v not in (451,452)))
N=int(sys.argv[1]) if len(sys.argv)>1 else 8
for r,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
    if sz>0x20000000: continue
    d=p.read(r,sz)
    if not d: continue
    a=np.frombuffer(d[:len(d)//4*4],dtype=np.int32)
    isid=np.isin(a,valid)
    eq=np.ones(len(a)-N+1,dtype=bool)
    for k in range(1,N): eq&=(a[k:len(a)-N+1+k]==a[:len(a)-N+1])
    eq&=isid[:len(a)-N+1]
    for i in np.nonzero(eq)[0]:
        i=int(i)
        if i>0 and a[i-1]==a[i]: continue
        ad=r+4*i; seg=a[max(0,i-12):i+N+12]
        print(f'IMG+{ad-base:x}' if base<=ad<base+size else hex(ad), inv[int(a[i])], [inv.get(int(x),int(x)) for x in seg])
