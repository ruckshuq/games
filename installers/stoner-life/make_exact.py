"""Makes an installer from one exact StonerLifeSrc.zip, unchanged.   make_exact.py <StonerLifeSrc.zip> <output.zip>
For private use only: that zip holds songs that may not be shared, and the owner's saves. Never commit or release the output."""
import pathlib,subprocess,sys,tempfile,zipfile
H=pathlib.Path(__file__).resolve().parent; SRC,OUT=map(pathlib.Path,sys.argv[1:3]); TOP='Stoner Life Src Setup (my game)'
assert H.parents[1] not in OUT.resolve().parents,'keep the output outside the public project'
README='''STONER LIFE SRC - your exact game

PRIVATE: this has all your songs, settings and saves in it. Share the public installer instead.

You need Steam with Half-Life 2 and Half-Life: Source installed.
  1. Right-click the zip and choose Extract All.
  2. Run "Install Stoner Life Src.exe" and press Install.
  3. Restart Steam, then pick Stoner Life Src in your library.

If the mod is already installed, its saves and settings are kept and everything else is replaced.
'''
with tempfile.TemporaryDirectory() as t:
    exe=pathlib.Path(t)/'setup.exe'
    r=subprocess.run([r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/nologo','/target:winexe','/platform:anycpu','/optimize+','/codepage:65001',f'/win32icon:{H/"game.ico"}',f'/win32manifest:{H/"app.manifest"}','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',f'/out:{exe}',str(H/'Setup.cs')],capture_output=True,text=True)
    assert r.returncode==0,r.stdout
    with zipfile.ZipFile(SRC) as a, zipfile.ZipFile(OUT,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        z.write(exe,f'{TOP}/Install Stoner Life Src.exe'); z.writestr(f'{TOP}/READ ME FIRST.txt',README.replace('\n','\r\n')); n=0
        for i in a.infolist():
            if not i.is_dir(): j=zipfile.ZipInfo(f'{TOP}/{i.filename}',i.date_time); j.compress_type=zipfile.ZIP_DEFLATED; z.writestr(j,a.read(i)); n+=1
print(n,'files,',round(OUT.stat().st_size/1e6,1),'MB ->',OUT)
