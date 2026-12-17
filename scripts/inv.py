import os
# Pasta do jogo: variável de ambiente GAME_30XX (padrão: instalação padrão da Steam).
GAME=os.environ.get('GAME_30XX', r'C:/Program Files (x86)/Steam/steamapps/common/30XX')
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,struct
p=Proc(pid_of()); base,size=module_base(p)
ids=json.load(open('itemids.json')); inv={v:k for k,v in ids.items()}
rows={l.split('|')[0]:l.split('|') for l in open(os.path.join(GAME,'data','c.bin'),encoding='utf-8',errors='replace').read().split('\n')[1:] if l.strip()}
pl=p.u64(base+0xA79BE0)
def vec(o,es=4):
    f,l=p.u64(pl+o),p.u64(pl+o+8); d=p.read(f,l-f) if l>f else b''
    return [struct.unpack_from('<i',d,i)[0] for i in range(0,len(d),es)]
nm=lambda v:(rows.get(inv.get(v,''),[None,str(v)])[1])
print('augs',[nm(v) for v in vec(0x20e0)])
print('cores',[nm(v) for v in vec(0x2110,104)])
print('hp',p.i32(pl+0x1c0)/100,'/',p.i32(pl+0x1b8)/100,'nuts',p.i32(base+0x4B6A2E8)-p.i32(base+0x4B6A2DC))
f,l=p.u64(base+0x4B679A0),p.u64(base+0x4B679A8); print('offer open' if l>f else 'offer closed', struct.unpack('<3i',p.read(f,12)))
