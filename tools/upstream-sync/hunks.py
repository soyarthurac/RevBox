import sys,re
for f in sys.argv[1:]:
    s=open(f,encoding='utf-8').read().split('\n')
    i=0
    while i<len(s):
        if s[i].startswith('<<<<<<<'):
            j=i
            while not s[j].startswith('>>>>>>>'): j+=1
            print(f'=== {f}:{i+1}')
            for l in s[i:j+1]: print(l[:220])
            i=j
        i+=1
