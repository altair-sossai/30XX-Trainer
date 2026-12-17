import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import struct,json
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
vt=json.load(open('vtables.json')); inv={base+r:n for n,l in vt.items() for r in l}
a=int(sys.argv[1],16); n=int(sys.argv[2],16)
d=p.read(a,n)
for i in range(0,len(d),8):
    q=d[i:i+8]; v=struct.unpack('<Q',q)[0]; i0,i1=struct.unpack('<2i',q); f0,f1=struct.unpack('<2f',q)
    if v==0: continue
    tag=''
    if v in inv: tag='VT '+inv[v]
    elif base<=v<base+size: tag=f'IMG+{v-base:x}'
    elif 0x10000000000<v<0x7ff000000000: tag='ptr'
    def ff(x): return f'{x:.3f}' if 1e-4<abs(x)<1e8 else '.'
    print(f'+{i:04x} {q.hex()} {i0:11d} {i1:11d}  {ff(f0):>12} {ff(f1):>12} {tag}')
