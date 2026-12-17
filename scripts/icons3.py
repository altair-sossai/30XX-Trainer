import os
# Pasta do jogo: variável de ambiente GAME_30XX (padrão: instalação padrão da Steam).
GAME=os.environ.get('GAME_30XX', r'C:/Program Files (x86)/Steam/steamapps/common/30XX')
import os,re,json
root=os.path.join(GAME,'img','Icons','seq')
files={}
for dp,dn,fn in os.walk(root):
    for f in fn:
        if f.lower().endswith('.png'): files.setdefault(f[:-4].lower(),os.path.relpath(os.path.join(dp,f),root))
print(len(files),'icons total; subdirs:',sorted({os.path.dirname(v) for v in files.values()}))
rows=[l.split('|') for l in open(os.path.join(GAME,'data','c.bin'),encoding='utf-8',errors='replace').read().split('\n')[1:] if l.strip()]
norm=lambda s: re.sub(r'[^a-z0-9]','',s.lower())
m={}
for r in rows:
    iid,name=r[0],r[1]; n=norm(name); i=norm(iid); i2=i.replace('pickup','')
    for c in [f'item_{n}',f'item_{i}',f'item_{i2}',i,i2,n]:
        if c in files: m[iid]=files[c]; break
print(len(m),'of',len(rows),'catalog entries matched')
json.dump(m,open('icon_map.json','w'),indent=0)
miss=[r[0]+'='+r[1] for r in rows if r[0] not in m]
print(miss[:80])
