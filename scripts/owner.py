import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json,struct
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
vt=json.load(open('vtables.json')); inv={base+r:n for n,l in vt.items() for r in l}
for s in sys.argv[1:]:
    a=int(s,16); found=None
    for back in range(0,0x8000,8):
        v=p.u64((a&~7)-back)
        if v in inv: found=(inv[v],back+(a&7)); break
    # also who points to the region start
    print(s, found)
