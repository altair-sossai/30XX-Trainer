import os
# Pasta do jogo: variável de ambiente GAME_30XX (padrão: instalação padrão da Steam).
GAME=os.environ.get('GAME_30XX', r'C:/Program Files (x86)/Steam/steamapps/common/30XX')
import capstone,re,json
img=open('img.bin','rb').read()
md=capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_64)
def s_at(x):
    e=img.find(b'\0',x); t=img[x:e]
    return t.decode() if 0<len(t)<80 and all(32<=c<127 for c in t) else None
start,end=0x403000,0x412000
ids={}; last=None
for ins in md.disasm(img[start:end],start):
    if ins.mnemonic=='mov' and ins.op_str.startswith('dword ptr [rbp') and ', 0x' in ins.op_str:
        last=int(ins.op_str.split(', ')[1],16)
    elif ins.mnemonic=='mov' and ins.op_str.startswith('dword ptr [rbp') and re.search(r', \d+$',ins.op_str):
        last=int(ins.op_str.split(', ')[1])
    elif ins.mnemonic=='lea' and ins.op_str.startswith('rdx, [rip') and last is not None:
        tgt=ins.address+ins.size+int(re.search(r'0x[0-9a-f]+',ins.op_str.split('+')[1]).group(),16)
        s=s_at(tgt)
        if s: ids[s]=last
        last=None
json.dump(ids,open('itemids.json','w'),indent=0)
print(len(ids), min(ids.values()), max(ids.values()))
rows=[l.split('|')[0] for l in open(os.path.join(GAME,'data','c.bin'),encoding='utf-8',errors='replace').read().split('\n')[1:] if l.strip()]
print('catalog ids mapped:',sum(r in ids for r in rows),'/',len(rows))
for k in ['nopickup','smallhealth','multirifle','thrift','pickup_shopaholic','pickup_protobalancer','pickup_valuedetector','volunteer']: print(k,ids.get(k))
