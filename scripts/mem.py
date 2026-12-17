import ctypes, ctypes.wintypes as wt, struct, re, subprocess
k32=ctypes.WinDLL('kernel32',use_last_error=True)
PROCESS_ALL=0x0410|0x0008|0x0020|0x0400
class MBI(ctypes.Structure):
    _fields_=[('BaseAddress',ctypes.c_uint64),('AllocationBase',ctypes.c_uint64),('AllocationProtect',wt.DWORD),('PartitionId',wt.WORD),('RegionSize',ctypes.c_uint64),('State',wt.DWORD),('Protect',wt.DWORD),('Type',wt.DWORD)]
k32.OpenProcess.restype=wt.HANDLE
k32.ReadProcessMemory.argtypes=[wt.HANDLE,ctypes.c_uint64,ctypes.c_void_p,ctypes.c_size_t,ctypes.POINTER(ctypes.c_size_t)]
k32.VirtualQueryEx.argtypes=[wt.HANDLE,ctypes.c_uint64,ctypes.POINTER(MBI),ctypes.c_size_t]
class Proc:
    def __init__(s,pid,write=False):
        s.pid=pid; s.h=k32.OpenProcess(0x0410|(0x28 if write else 0),False,pid)
        if not s.h: raise OSError(ctypes.get_last_error())
    def read(s,a,n):
        b=ctypes.create_string_buffer(n); r=ctypes.c_size_t()
        if not k32.ReadProcessMemory(s.h,a,b,n,ctypes.byref(r)): return None
        return b.raw[:r.value]
    def u64(s,a): d=s.read(a,8); return struct.unpack('<Q',d)[0] if d else None
    def u32(s,a): d=s.read(a,4); return struct.unpack('<I',d)[0] if d else None
    def i32(s,a): d=s.read(a,4); return struct.unpack('<i',d)[0] if d else None
    def f32(s,a): d=s.read(a,4); return struct.unpack('<f',d)[0] if d else None
    def write(s,a,data):
        w=ctypes.c_size_t(); return k32.WriteProcessMemory(s.h,ctypes.c_uint64(a),data,len(data),ctypes.byref(w))
    def regions(s,priv_rw=True):
        a=0; m=MBI()
        while k32.VirtualQueryEx(s.h,a,ctypes.byref(m),ctypes.sizeof(m)):
            if m.State==0x1000 and (not priv_rw or (m.Protect in (0x04,0x40) and m.Type==0x20000)):
                yield m.BaseAddress,m.RegionSize,m.Type,m.Protect
            a=m.BaseAddress+m.RegionSize
            if a>=0x7fffffffffff: break
def pid_of(name='30XX.exe'):
    out=subprocess.run(['tasklist','/FI',f'IMAGENAME eq {name}','/FO','CSV','/NH'],capture_output=True,text=True).stdout
    return int(out.split(',')[1].strip('"'))
def module_base(p,name='30XX.exe'):
    psapi=ctypes.WinDLL('psapi'); arr=(ctypes.c_uint64*1024)(); need=wt.DWORD()
    psapi.EnumProcessModulesEx(p.h,arr,ctypes.sizeof(arr),ctypes.byref(need),3)
    for i in range(need.value//8):
        buf=ctypes.create_unicode_buffer(260); psapi.GetModuleBaseNameW(p.h,ctypes.c_uint64(arr[i]),buf,260)
        if buf.value.lower()==name.lower():
            mi=(ctypes.c_uint64*3)(); psapi.GetModuleInformation(p.h,ctypes.c_uint64(arr[i]),mi,24); return arr[i],mi[1] & 0xffffffff
