# obfuscated-int scan: pairs (a[i], a[i+k]) with a^b, a-b, b-a, a+b == val
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,numpy as np,struct
p=Proc(pid_of()); base,size=module_base(p)
cmd,name,val=sys.argv[1],sys.argv[2],int(sys.argv[3]); fn=f'x_{name}.json'
OPS={'xor':lambda a,b:a^b}
if cmd=='new':
    c=[]
    for r,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
        if sz>0x20000000: continue
        d=p.read(r,sz)
        if not d: continue
        a=np.frombuffer(d[:len(d)//4*4],dtype=np.int32).astype(np.int64)
        for k in (1,2):
            A=a[:-k]; B=a[k:]
            nz=(A!=val)&(B!=val)&(A!=0)&(B!=0)
            for op,f in OPS.items():
                for i in np.nonzero((f(A,B)&0xffffffff if op=='xor' else f(A,B))==val & nz)[0][:200000]:
                    c.append((r+4*int(i),k,op))
    json.dump(c,open(fn,'w')); print(len(c))
else:
    c=json.load(open(fn)); keep=[]
    for ad,k,op in c:
        d=p.read(ad,4*(k+1))
        if not d: continue
        a,b=struct.unpack_from('<i',d,0)[0],struct.unpack_from('<i',d,4*k)[0]
        x=OPS[op](a,b); x=x&0xffffffff if op=='xor' else x
        if x==val: keep.append((ad,k,op))
    json.dump(keep,open(fn,'w')); print(len(keep))
    for ad,k,op in keep[:30]:
        d=p.read(ad,4*(k+1)); print(f'IMG+{ad-base:x}' if base<=ad<base+size else hex(ad),k,op,struct.unpack_from('<i',d,0)[0],struct.unpack_from('<i',d,4*k)[0])
