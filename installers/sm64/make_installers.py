"""Compiles the Mario 64 installers into dist/, each a single exe with no game data in it."""
import pathlib,subprocess,tempfile
from PIL import Image,ImageDraw
H=pathlib.Path(__file__).resolve().parent; D=H.parents[1]/'dist'; D.mkdir(exist_ok=True)
GAMES=[('sm64','SM64 PC','sm64-pc',(214,48,49)),('sm64-vapes','SM64 Disposables','sm64-disposables',(35,160,150))]
for slug,name,file,col in GAMES:
    with tempfile.TemporaryDirectory() as t:
        t=pathlib.Path(t); (t/'Game.cs').write_text(f'static class Game {{ public const string Name = "{name}", File = "{file}"; }}\n')
        im=Image.new('RGBA',(256,256),(0,0,0,0)); d=ImageDraw.Draw(im); d.rounded_rectangle((8,8,248,248),52,fill=col); d.polygon([(92,68),(92,188),(196,128)],fill=(255,255,255))
        im.save(t/'i.ico',sizes=[(16,16),(32,32),(48,48),(256,256)]); (t/'game.patch').write_bytes((H/f'{slug}.patch').read_bytes())
        for f in ('build.sh','apply_patch.py','make_button.py'): (t/f).write_bytes((H/f).read_bytes().replace(b'\r\n',b'\n'))
        r=subprocess.run([r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/nologo','/target:winexe','/platform:anycpu','/optimize+','/codepage:65001',f'/win32icon:{t/"i.ico"}',f'/win32manifest:{H/"app.manifest"}','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll']+[f'/resource:{t/f},{f}' for f in ('game.patch','build.sh','apply_patch.py','make_button.py')]+[f'/out:{D/(file+"-setup.exe")}',str(H/'Setup.cs'),str(t/'Game.cs')],capture_output=True,text=True)
        assert r.returncode==0,r.stdout; print(file+'-setup.exe',round((D/(file+'-setup.exe')).stat().st_size/1e6,2),'MB',r.stdout.strip())
