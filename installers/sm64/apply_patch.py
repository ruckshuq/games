"""Strict unified-diff applier, so the installer needs no extra tools.  apply_patch.py <patch> <folder>
Every context and removed line must match exactly, or nothing is written."""
import pathlib,re,sys
def main(patch,root):
    root=pathlib.Path(root).resolve(); L=pathlib.Path(patch).read_bytes().replace(b'\r\n',b'\n').split(b'\n'); i=0; out={}
    while i<len(L):
        if not L[i].startswith(b'diff --git '): i+=1; continue
        i+=1; old=new=None; src=[]; res=[]; pos=0; tail=True
        while i<len(L) and not L[i].startswith((b'diff --git ',b'@@ ')):
            if L[i].startswith(b'--- '): old=L[i][4:].split(b'\t')[0].decode()
            if L[i].startswith(b'+++ '): new=L[i][4:].split(b'\t')[0].decode()
            i+=1
        if new is None: raise SystemExit('unsupported change in the patch')
        dst=(root/new[2:]).resolve()
        if root not in dst.parents: raise SystemExit('bad path '+new)
        if old!='/dev/null': src=(root/old[2:]).read_bytes().replace(b'\r\n',b'\n').split(b'\n')
        while i<len(L) and L[i].startswith(b'@@ '):
            a,n,m=re.match(rb'@@ -(\d+)(?:,(\d+))? \+\d+(?:,(\d+))? @@',L[i]).groups(); a=int(a); n=int(n) if n is not None else 1; m=int(m) if m is not None else 1; i+=1
            start=a-1 if n else a; res+=src[pos:start]; pos=start
            while n>0 or m>0:
                c,t=L[i][:1],L[i][1:]; i+=1
                if c==b'\\': continue
                if c in b' -' and c:
                    if pos>=len(src) or src[pos]!=t: raise SystemExit('%s line %d is not what the patch expects'%(new,pos+1))
                    pos+=1; n-=1
                if c in b' +' and c: res.append(t); m-=1
            if i<len(L) and L[i].startswith(b'\\'): tail=False; i+=1
        res+=src[pos:]
        if old=='/dev/null' and tail: res.append(b'')
        out[dst]=b'\n'.join(res)
    for p,d in out.items(): p.parent.mkdir(parents=True,exist_ok=True); p.write_bytes(d)
    print(len(out),'files patched')
main(*sys.argv[1:3])
