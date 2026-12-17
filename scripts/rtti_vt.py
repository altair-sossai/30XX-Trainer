import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import sys,struct,re,json
from mem import *
p=Proc(pid_of()); base,size=module_base(p)
print(hex(base),hex(size))
img=bytearray()
for off in range(0,size,0x10000):
    d=p.read(base+off,min(0x10000,size-off)); img+= d if d else b'\0'*min(0x10000,size-off)
img=bytes(img); open('img.bin','wb').write(img)
vt={}
for m in re.finditer(rb'\.\?AV([A-Za-z0-9_]+)@@\0',img):
    name=m.group(1).decode(); td=m.start()-0x10
    # COL: sig=1, off, cdoff, tdRVA, chdRVA, selfRVA
    for c in re.finditer(re.escape(struct.pack('<I',td)),img):
        col=c.start()-12
        if col<0: continue
        sig,off,cd,tdr,chd,selfr=struct.unpack_from('<6I',img,col)
        if sig==1 and selfr==col and off==0:
            for v in re.finditer(re.escape(struct.pack('<Q',base+col)),img):
                vt.setdefault(name,[]).append(v.start()+8)
json.dump(vt,open('vtables.json','w'),indent=0)
print(len(vt))
for n in ['sPlayer','sUnit','sObj','sBullet','Pickup','Chest','Familiar','Machine','Revive','SlotMachine']:
    print(n,[hex(x) for x in vt.get(n,[])])
