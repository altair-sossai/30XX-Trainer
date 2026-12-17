import re,struct,sys
img=open('img.bin','rb').read()
code=img[:0x800000]
for s in sys.argv[1:]:
    for m in re.finditer(re.escape(s.encode()+b'\0'),img):
        L=m.start(); refs=[]
        if L>0 and img[L-1]!=0: continue
        for mm in re.finditer(rb'[\x48\x4c]\x8d[\x05\x0d\x15\x1d\x25\x2d\x35\x3d]',code):
            i=mm.start()
            if i+7+struct.unpack_from('<i',code,i+3)[0]==L: refs.append(hex(i))
        print(s,hex(L),refs)
