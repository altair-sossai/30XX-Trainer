import sys,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json,numpy as np
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
name=sys.argv[1]; rate=float(sys.argv[2]); tol=float(sys.argv[3])
s=json.load(open(f'r_{name}.json')); dt='f4' if s['t']=='f' else 'i4'
def rd(): return [np.frombuffer(p.read(a,4) or b'\0\0\0\0',dtype=dt)[0] for a in s['c']]
t0=time.time(); v0=rd(); t1=time.time(); time.sleep(2); t2=time.time(); v1=rd(); t3=time.time()
el=((t2+t3)/2-(t0+t1)/2)
k=[a for a,x,y in zip(s['c'],v0,v1) if abs((float(y)-float(x))/el-rate)<=tol]
s['c']=k; json.dump(s,open(f'r_{name}.json','w')); print(len(k),'elapsed',round(el,2))
for a in k[:30]:
    print(f'IMG+{a-base:x}' if base<=a<base+size else hex(a), np.frombuffer(p.read(a,4),dtype=dt)[0])
