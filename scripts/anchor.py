import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,struct,numpy as np
p=Proc(pid_of()); base,size=module_base(p)
ids=json.load(open('itemids.json')); inv={v:k for k,v in ids.items()}
target=int(sys.argv[1]); W=int(sys.argv[2],16) if len(sys.argv)>2 else 0x40
for r,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
    if sz>0x20000000: continue
    d=p.read(r,sz)
    if not d: continue
    a=np.frombuffer(d[:len(d)//4*4],dtype=np.int32)
    for i in np.nonzero(a==target)[0]:
        i=int(i); lo=max(0,i-W//4); hi=min(len(a),i+W//4)
        near=[(j-i)*4 for j in range(lo,hi) if j!=i and int(a[j]) in inv and int(a[j]) not in (451,452) and int(a[j])>14]
        if len(near)>=3:
            ad=r+4*i
            print(f'IMG+{ad-base:x}' if base<=ad<base+size else hex(ad), [(o,inv[int(a[i+o//4])]) for o in near][:12])
