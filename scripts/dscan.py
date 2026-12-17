import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,numpy as np,struct
p=Proc(pid_of()); base,size=module_base(p)
cmd,name=sys.argv[1],sys.argv[2]; fn=f'd_{name}.json'
if cmd=='new':
    val=float(sys.argv[3]); c=[]
    for a,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
        if sz>0x20000000: continue
        d=p.read(a,sz)
        if not d: continue
        for al in (0,4):
            dd=d[al:]; v=np.frombuffer(dd[:len(dd)//8*8],dtype=np.float64)
            for i in np.nonzero(np.abs(v-val)<1e-6)[0]: c.append(a+al+8*int(i))
    json.dump(c,open(fn,'w')); print(len(c))
else:
    c=json.load(open(fn)); val=float(sys.argv[3]); k=[]
    for a in c:
        d=p.read(a,8)
        if d and abs(struct.unpack('<d',d)[0]-val)<1e-6: k.append(a)
    json.dump(k,open(fn,'w')); print(len(k))
    for a in k[:30]: print(f'IMG+{a-base:x}' if base<=a<base+size else hex(a), struct.unpack('<d',p.read(a,8))[0])
