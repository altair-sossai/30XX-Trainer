import sys,os,time,struct; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
p=Proc(pid_of()); base,size=module_base(p); last=None
end=time.time()+float(sys.argv[1])
while time.time()<end:
    d=p.read(base+0x4DACFC0,0x88)
    f=lambda o:round(struct.unpack_from('<d',d,o-0x4DACFC0)[0],2)
    row=(f(0x4DACFD0),f(0x4DACFD8),d[0x20:0x28].hex(),f(0x4DAD038),struct.unpack_from('<2i',d,0x80))
    if row[:3]!=(last or (0,0,0))[:3] or row[4]!=(last or [0]*5)[4]:
        print(time.strftime('%H:%M:%S'),'type',row[0],'fd8',row[1],'fe0',row[2],'t',row[3],'i040',row[4],flush=True)
    last=row; time.sleep(0.25)
