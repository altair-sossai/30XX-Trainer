import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import numpy as np,pickle
p=Proc(pid_of()); base,size=module_base(p)
mode=sys.argv[1]; val=int(sys.argv[2])
regs=list(p.regions())+[(base,size,0,0)]
if mode=='new':
    hits=[]
    for r,sz,t,pr in regs:
        if sz>0x20000000: continue
        d=p.read(r,sz)
        if not d: continue
        a=np.frombuffer(d[:len(d)//4*4],dtype=np.int32)
        hits+= [r+4*int(i) for i in np.nonzero(a==val)[0]]
else:
    old=pickle.load(open('v5.pkl','rb')); hits=[]
    for h in old:
        try:
            if p.i32(h)==val: hits.append(h)
        except Exception: pass
pickle.dump(hits,open('v5.pkl','wb'))
print(len(hits))
if len(hits)<40:
    for h in hits: print(f'IMG+{h-base:x}' if base<=h<base+size else hex(h))
