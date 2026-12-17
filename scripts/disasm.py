import sys,capstone
img=open('img.bin','rb').read()
a=int(sys.argv[1],16); n=int(sys.argv[2],16)
md=capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_64)
import re
def s_at(x):
    if 0<=x<len(img):
        e=img.find(b'\0',x); t=img[x:e]
        if 2<len(t)<80 and all(32<=c<127 for c in t): return t.decode()
for ins in md.disasm(img[a:a+n],a):
    extra=''
    if 'rip' in ins.op_str:
        m=re.search(r'rip \+ (0x[0-9a-f]+)',ins.op_str)
        if m:
            tgt=ins.address+ins.size+int(m.group(1),16); st=s_at(tgt); extra=f' ; {tgt:#x}'+(f' "{st}"' if st else '')
    print(f'{ins.address:#x}: {ins.mnemonic} {ins.op_str}{extra}')
