import os, re, subprocess, sys
root, owner = sys.argv[1], sys.argv[2]
os.chdir(root)
files = subprocess.check_output(['git','ls-files','-z']).decode().split('\0')
KEEP = []
def protect(m):
    KEEP.append(m.group(0)); return f'\x00{len(KEEP)-1}\x00'
subs = [
 (r"'e' / 'ersinkoc'", f"'{owner[0].lower()}' / '{owner}'"),
 (r'manifests/e/ersinkoc', f'manifests/{owner[0].lower()}/{owner}'),
 (r'net\\\.oxog\\\.phonebox', r'com\\.revbox'),
 (r'net\.oxog\.phonebox', 'com.revbox'),
 (r'net\.oxog\.PhoneBox', 'com.revbox'),
 (r'net/oxog/phonebox', 'com/revbox'),
 (r'ersinkoc\.github\.io/phonebox', f'{owner.lower()}.github.io/RevBox'),
 (r'ersinkoc\\/phonebox', f'{owner}\\/RevBox'),
 (r'ersinkoc/phonebox', f'{owner}/RevBox'),
 (r'ersinkoc\.PhoneBox', f'{owner}.RevBox'),
 (r'ersinkoc', owner),
 (r'PhoneBox', 'RevBox'), (r'phonebox', 'revbox'), (r'PHONEBOX', 'REVBOX'), (r'Phonebox', 'Revbox'),
]
prot = re.compile(r'github\.com/ersinkoc/phonebox/(?:issues|pull)/\d+|github\.com/(?!ersinkoc|repos/ersinkoc)[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+')
changed=0
for f in files:
    if not f or f=='LICENSE' or not os.path.isfile(f): continue
    b=open(f,'rb').read()
    if b'\0' in b[:8000]: continue
    try: s=b.decode('utf-8')
    except UnicodeDecodeError: continue
    KEEP.clear()
    t=prot.sub(protect,s)
    for a,r in subs: t=re.sub(a,lambda m,r=r:r,t)
    t=re.sub('\x00(\\d+)\x00',lambda m:KEEP[int(m.group(1))],t)
    if t!=s: open(f,'w',encoding='utf-8',newline='').write(t); changed+=1
print('contents changed',changed)
# path renames
def newpath(p):
    for a,r in [('net/oxog/phonebox','com/revbox'),('/e/ersinkoc/','/'+owner[0].lower()+'/'+owner+'/'),('ersinkoc.PhoneBox',owner+'.RevBox'),('PhoneBox','RevBox'),('phonebox','revbox'),('PHONEBOX','REVBOX'),('Phonebox','Revbox')]:
        p=p.replace(a,r)
    return p
n=0
for f in files:
    if not f: continue
    g=newpath(f)
    if g!=f:
        os.makedirs(os.path.dirname(g) or '.',exist_ok=True)
        subprocess.check_call(['git','mv',f,g]); n+=1
print('paths renamed',n)
