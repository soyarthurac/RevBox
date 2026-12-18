import sys
# usage: pick.py file o,t,b,...  (o=ours t=theirs b=both ours then theirs, B=theirs then ours)
f=sys.argv[1]; choices=sys.argv[2].split(',')
s=open(f,encoding='utf-8').read().split('\n'); out=[]; i=0; n=0
while i<len(s):
    if s[i].startswith('<<<<<<<'):
        m=i
        while s[m]!='=======' : m+=1
        e=m
        while not s[e].startswith('>>>>>>>'): e+=1
        o=s[i+1:m]; t=s[m+1:e]; c=choices[n]; n+=1
        out+= o if c=='o' else t if c=='t' else o+t if c=='b' else t+o
        i=e+1; continue
    out.append(s[i]); i+=1
open(f,'w',encoding='utf-8').write('\n'.join(out))
print(f,'resolved',n)
