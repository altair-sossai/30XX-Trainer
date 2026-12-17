import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import struct
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
a=int(sys.argv[1],16)+base if len(sys.argv)>1 else base+0xA7A268
lo=a-int(sys.argv[2] if len(sys.argv)>2 else '0x200',16); n=int(sys.argv[3] if len(sys.argv)>3 else '0x400',16)
d=p.read(lo,n)
for i in range(0,len(d),16):
    q=d[i:i+16]; ints=struct.unpack('<4i',q); fl=struct.unpack('<4f',q)
    fs=' '.join(f'{x:10.3f}' if 1e-3<abs(x)<1e7 else '         .' for x in fl)
    print(f'{lo+i-base:08x}  {q.hex(" ",4)}  {" ".join(f"{x:11d}" for x in ints)} | {fs}')
