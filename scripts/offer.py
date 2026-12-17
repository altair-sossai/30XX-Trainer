import os
# Pasta do jogo: variável de ambiente GAME_30XX (padrão: instalação padrão da Steam).
GAME=os.environ.get('GAME_30XX', r'C:/Program Files (x86)/Steam/steamapps/common/30XX')
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mem import *
import json,struct,numpy as np
rows=[l.split('|') for l in open(os.path.join(GAME,'data','c.bin'),encoding='utf-8',errors='replace').read().split('\n')[1:] if l.strip()]
ids=json.load(open('itemids.json'))
names=sys.argv[1].split(',')
vals=[]
for n in names:
    m=[r[0] for r in rows if r[1].strip().lower()==n.lower()]
    v=[ids[x] for x in m if x in ids]; print(n,m,v); vals.append(v)
p=Proc(pid_of()); base,size=module_base(p)
for r,sz,t,pr in list(p.regions())+[(base,size,0,0)]:
    if sz>0x20000000: continue
    d=p.read(r,sz)
    if not d: continue
    a=np.frombuffer(d[:len(d)//4*4],dtype=np.int32)
    for i in np.nonzero(np.isin(a,vals[0]))[0]:
        i=int(i); win=a[max(0,i-64):i+64]
        if all(np.isin(win,v).any() for v in vals[1:]):
            pos=[[int(j)-min(i,64) for j in np.nonzero(np.isin(win,v))[0]] for v in vals]
            ad=r+4*i; print(f'IMG+{ad-base:x}' if base<=ad<base+size else hex(ad), [[x*4 for x in q] for q in pos])
