import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,struct
p=Proc(pid_of()); base,size=module_base(p)
ids=json.load(open('itemids.json')); inv={v:k for k,v in ids.items()}
vt=json.load(open('vtables.json')); vinv={base+r:n for n,l in vt.items() for r in l}
a=int(sys.argv[1],16); lo=a-int(sys.argv[2],16); n=int(sys.argv[3],16)
d=p.read(lo,n)
for i in range(0,len(d),8):
    q=struct.unpack_from('<Q',d,i)[0]; x,y=struct.unpack_from('<2i',d,i)
    t=''
    if q in vinv: t='VT '+vinv[q]
    elif 0x10000000000<q<0x7ff000000000: t='ptr'
    else: t=' '.join(f'{v}:{inv.get(v,"")}' for v in (x,y))
    print(f'{lo+i:x} +{i-(a-lo):5x} {q:016x} {t}')
