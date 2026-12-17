import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json,struct,collections
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
vt=json.load(open('vtables.json'))
inv={}
for n,l in vt.items():
    for r in l: inv[base+r]=n
cnt=collections.Counter(); inst=collections.defaultdict(list)
lo,hi=min(inv),max(inv)
for a,sz,t,pr in p.regions():
    if sz>0x10000000: continue
    d=p.read(a,sz)
    if not d: continue
    mv=memoryview(d).cast('Q')
    for i,v in enumerate(mv):
        if lo<=v<=hi and v in inv:
            cnt[inv[v]]+=1
            if len(inst[inv[v]])<400: inst[inv[v]].append(a+8*i)
json.dump({k:[hex(x) for x in v] for k,v in inst.items()},open('instances.json','w'),indent=0)
for n,c in cnt.most_common(80): print(n,c,hex(inst[n][0]))
