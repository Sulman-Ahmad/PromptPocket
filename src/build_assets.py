from pathlib import Path
import zipfile,shutil,hashlib,plistlib,subprocess,sys,os,struct,stat
from PIL import Image
base=Path(__file__).resolve().parent
a=base.parent/'artifacts'
libs=base/'.nuget'
dist=a/'dist'
dist.mkdir(exist_ok=True)
out=a/'releases'
out.mkdir(exist_ok=True,parents=True)
apk=out/'PromptPocket.apk'
model=a/'ggml-tiny.bin'
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
assert apk.is_file(), 'Build Android first or place the release APK in artifacts/releases'
assert digest(model)=='be07e048e1e599ad46341c8d2a135645097a538221678b7acdd1b1919c6e1b21'
def cp(src,dst):
 dst.parent.mkdir(parents=True,exist_ok=True)
 shutil.copyfile(src,dst)
def notices(osname):
 files={p.name:p for p in (base/'Licenses').glob('*.txt')}
 suffix='win-x64' if osname=='Win' else 'osx-arm64'
 packages=['microsoft.netcore.app.runtime.'+suffix,'microsoft.aspnetcore.app.runtime.'+suffix]
 if osname=='Win':packages+=['microsoft.windowsdesktop.app.runtime.win-x64']
 else:packages+=['harfbuzzsharp.nativeassets.macos','skiasharp.nativeassets.macos']
 for name in packages:
  for f in (libs/name).glob('*/*'):
   if f.is_file() and f.name.lower().startswith(('license','third-party-notices')):files[name+'-'+f.stem+'.txt']=f
 result={n:p.read_bytes() for n,p in files.items()}
 if osname!='Win':
  result['Avalonia-MIT.txt']=result['Whisper-model.txt'].replace(b'Copyright (c) 2022 OpenAI', 'Copyright 2013-2025 © The AvaloniaUI Project\nMicroCom.Runtime copyright 2021 © Nikita Tsukanov\nTmds.DBus.Protocol copyright Tom Deseyn'.encode())
 return result
def runtime(platform):
 path=a/platform
 arch='win-x64' if platform=='Win' else platform.replace('osx','macos')
 for f in path.rglob('*'):
  if not f.is_file():continue
  r=f.relative_to(path)
  if len(r.parts)>1 and r.parts[0]!='kernels' and not (r.parts[0]=='runtimes' and r.parts[1]==arch):continue
  if len(r.parts)==1 and f.suffix.lower() not in ['.dll','.exe','.json','.png','.dylib','.h','']:continue
  if f.name.endswith('.pdb'):continue
  yield r.as_posix(),f
 yield 'PromptPocket.apk',apk
 yield 'ggml-tiny.bin',model

def mac(platform):
 root=dist/platform/'PromptPocket.app'/'Contents'
 app=root/'MacOS'
 r=root/'Resources'
 for p,f in runtime(platform):cp(f,app/p)
 assert (app/'PromptPocket').is_file()
 r.mkdir(exist_ok=True)
 for name,data in notices(platform).items():(r/name).write_bytes(data)
 Image.open(base/'Assets'/'pocket.png').convert('RGBA').save(r/'Pocket.icns',format='ICNS')
 info=dict(CFBundleName='PromptPocket',CFBundleDisplayName='PromptPocket',CFBundleIdentifier='local.promptpocket.desktop',CFBundleVersion='1.0.0',CFBundleShortVersionString='1.0',CFBundlePackageType='APPL',CFBundleExecutable='PromptPocket',CFBundleIconFile='Pocket.icns',CFBundleDevelopmentRegion='en',NSHighResolutionCapable=True,LSMinimumSystemVersion='14.0',NSPrincipalClass='NSApplication',NSLocalNetworkUsageDescription='Receive files you choose in the paired PromptPocket Android app.',NSMicrophoneUsageDescription='Only recordings you have added are used for offline transcription.')
 (root/'Info.plist').write_bytes(plistlib.dumps(info))
 (root/'PkgInfo').write_bytes(b'APPL????')
 sign=os.environ.get('RCODESIGN','rcodesign.exe')
 with (a/(platform+'.sign.log')).open('w') as log:
  subprocess.run([sign,'sign',root.parent],stdout=log,stderr=subprocess.STDOUT,check=True)
 print(platform,'staging complete. Use bundle.py to package the final app.')
def win():
 path=dist/'Windows';path.mkdir(exist_ok=True)
 with zipfile.ZipFile(path/'Desktop.zip','w',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
  for p,f in runtime('Win'):z.write(f,p,compress_type=zipfile.ZIP_STORED if p=='ggml-tiny.bin' else zipfile.ZIP_DEFLATED)
  for name,data in notices('Win').items():z.writestr('Licenses/'+name,data)
  z.writestr('installed.flag',b'1.0\n')
  entries=z.namelist()
 assert len(set(entries))==len(entries)
 (a/'files.txt').write_text('\n'.join(entries),encoding='utf8')
 data=(base/'Setup/Installer.cs').read_text().replace('__HASH__',digest(path/'Desktop.zip').upper())
 (a/'Installer.cs').write_text(data,encoding='utf-8-sig')
 csc='C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe'
 subprocess.run([csc,'/nologo','/target:winexe','/platform:x64','/optimize+','/win32icon:'+str(base/'Windows/pocket.ico'),'/resource:'+str(a/'files.txt')+',files.txt','/out:'+str(path/'PromptPocket Setup.exe'),'/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:Microsoft.CSharp.dll',a/'Installer.cs'],check=True)
 print('Installer built',len(entries),'files')
if __name__=='__main__':
 for param in sys.argv[1:]:
  if param=='Win':win()
  else:mac(param)
