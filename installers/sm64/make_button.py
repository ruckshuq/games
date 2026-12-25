"""Makes the teal MODS button from the wood texture in the player's own ROM, so no game art ships with the mod.  Run in the source folder."""
import struct,zlib
d=open('levels/menu/main_menu_seg7.04468.rgba16.png','rb').read(); p=8; z=b''; pal=[]
while p<len(d):
    n,=struct.unpack('>I',d[p:p+4]); k=d[p+4:p+8]; c=d[p+8:p+8+n]; p+=12+n
    if k==b'IHDR': w,h,depth,kind,_,_,lace=struct.unpack('>IIBBBBB',c)
    elif k==b'IDAT': z+=c
assert depth==8 and lace==0 and kind in (2,6),(depth,kind,lace)
b={2:3,6:4}[kind]; r=zlib.decompress(z); s=w*b; prev=bytearray(s); px=[]
for y in range(h):
    f=r[y*(s+1)]; row=bytearray(r[y*(s+1)+1:(y+1)*(s+1)])
    for x in range(s):
        a=row[x-b] if x>=b else 0; u=prev[x]; ul=prev[x-b] if x>=b else 0
        if f==1: v=a
        elif f==2: v=u
        elif f==3: v=(a+u)//2
        elif f==4: q=a+u-ul; e=(abs(q-a),abs(q-u),abs(q-ul)); v=(a,u,ul)[e.index(min(e))]
        else: v=0
        row[x]=(row[x]+v)&255
    px+=[(row[x]*19595+row[x+1]*38470+row[x+2]*7471+32768)>>16 for x in range(0,s,b)]; prev=row
lo,hi=min(px),max(px); o=[]
for q in px:
    k=(q-lo)/(hi-lo); v=int((40*k)/8)<<11|int((120+80*k)/8)<<6|int((130+80*k)/8)<<1|1; o+=['0x%02x'%(v>>8),'0x%02x'%(v&255)]
open('levels/menu/mods_button.inc.c','w',newline='\n').write('\n'.join(','.join(o[i:i+32])+',' for i in range(0,len(o),32))+'\n')
