import re,sys
d=open(sys.argv[1],'rb').read()
rtti=sorted(set(m.group(1).decode() for m in re.finditer(rb'\.\?A[VU]([A-Za-z0-9_@]+)@@',d)))
print('RTTI classes:',len(rtti))
open('rtti.txt','w').write('\n'.join(rtti))
s=[m.group().decode() for m in re.finditer(rb'[\x20-\x7e]{5,}',d)]
open('exe_strings.txt','w').write('\n'.join(s))
print('strings',len(s))
for x in s:
    if re.search(r'\.pdb|version|save|\.sav|AppData|Documents|cheat|debug',x,re.I): print(x)
