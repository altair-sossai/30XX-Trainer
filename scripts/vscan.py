# usage: vscan.py new <name> <type:i|f|h(int*100)> <value>   | vscan.py next <name> <value> | vscan.py show <name>
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import struct,json,numpy as np
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
cmd,name=sys.argv[1],sys.argv[2]; fn=f'scan_{name}.json'
def match(arr,typ,val):
    if typ=='i': return np.nonzero(arr.view(np.int32)==int(val))[0]
    if typ=='h': return np.nonzero(arr.view(np.int32)==int(round(float(val)*100)))[0]
    if typ=='f': return np.nonzero(np.abs(arr.view(np.float32)-float(val))<0.01)[0]
    if typ=='d': 
        return None
if cmd=='new':
    typ,val=sys.argv[3],sys.argv[4]; cands=[]
    for a,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
        if sz>0x20000000: continue
        d=p.read(a,sz)
        if not d: continue
        d=d[:len(d)//4*4]; arr=np.frombuffer(d,dtype=np.uint32)
        for i in match(arr,typ,val): cands.append(a+4*int(i))
    json.dump({'t':typ,'c':cands},open(fn,'w')); print(len(cands),'candidates')
else:
    s=json.load(open(fn)); typ=s['t']; keep=[]
    for a in s['c']:
        d=p.read(a,4)
        if not d: continue
        arr=np.frombuffer(d,dtype=np.uint32)
        if cmd=='show' or len(match(arr,typ,sys.argv[3])): keep.append(a)
    if cmd!='show': s['c']=keep; json.dump(s,open(fn,'w'))
    print(len(keep),'candidates')
    for a in keep[:40]:
        lab=f'IMG+{a-base:x}' if base<=a<base+size else hex(a)
        print(lab, struct.unpack('<i',p.read(a,4))[0], struct.unpack('<f',p.read(a,4))[0])
