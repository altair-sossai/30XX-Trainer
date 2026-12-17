# range scan: tscan.py new name typ lo hi | tscan.py next name lo hi
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json,numpy as np,struct
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
cmd,name=sys.argv[1],sys.argv[2]; fn=f'r_{name}.json'
def view(b,typ): return np.frombuffer(b,dtype=np.float32 if typ=='f' else np.int32)
if cmd=='new':
    typ,lo,hi=sys.argv[3],float(sys.argv[4]),float(sys.argv[5]); c=[]
    for a,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
        if sz>0x20000000: continue
        d=p.read(a,sz)
        if not d: continue
        v=view(d[:len(d)//4*4],typ)
        for i in np.nonzero((v>=lo)&(v<=hi))[0]: c.append(a+4*int(i))
    json.dump({'t':typ,'c':c},open(fn,'w')); print(len(c))
else:
    s=json.load(open(fn)); lo,hi=float(sys.argv[3]),float(sys.argv[4]); k=[]
    for a in s['c']:
        d=p.read(a,4)
        if d is None: continue
        x=view(d,s['t'])[0]
        if lo<=x<=hi: k.append(a)
    s['c']=k; json.dump(s,open(fn,'w')); print(len(k))
    for a in k[:30]:
        lab=f'IMG+{a-base:x}' if base<=a<base+size else hex(a)
        print(lab, view(p.read(a,4),s['t'])[0])
