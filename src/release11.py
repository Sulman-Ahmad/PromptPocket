"""Package the desktop update using verified v1.0 dependencies and the original signed APK."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import zipfile

src = Path(__file__).resolve().parent
base = src.parent
out = base / 'artifacts'
out.mkdir(exist_ok=True)
hashes = dict(line.split('  ')[::-1] for line in (base/'docs/SHA256SUMS-1.0.txt').read_text().splitlines())
guide = """IPHONE WITH SAFARI

On the same trusted private Wi-Fi, choose Pair phone > iPhone on your computer.
Use Camera to scan the QR and open Safari. Choose items, then tap Send.
For recordings, save a Voice Memo to Files first. Keep both windows open until Sent.
Transfers use unencrypted HTTP on port 39418. Avoid sensitive files.
Each QR accepts up to 100 uploads or 1 GiB in 10 minutes. Close the QR to stop.
There is no background queue on iPhone.

"""

def run(*args, **kwargs):
    return subprocess.run(list(map(str,args)), check=True, **kwargs)

def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()

def prepare(platform):
    archive = 'PromptPocket-1.0-'+platform+'.zip'
    directory = out/platform
    directory.mkdir()
    old = out/archive
    if not old.exists():
        run('curl','--retry','3','-fsSL','https://github.com/Sulman-Ahmad/PromptPocket/releases/download/v1.0.0/'+archive,'-o',old)
    assert sha(old)==hashes[archive]
    if platform=='Windows':
        with zipfile.ZipFile(old) as z:
            z.extractall(directory)
    else:
        run('ditto','-x','-k',old,directory)
    apk=directory/'Android/PromptPocket.apk'
    assert sha(apk)==hashes[apk.name]
    if platform=='Windows':
        shutil.copyfile(apk,out/apk.name)
    f=directory/'Start here.txt'
    text=f.read_text(encoding='utf-8-sig').replace('PromptPocket 1.0','PromptPocket 1.1').replace(' + Android',' + Android and iPhone Safari').replace('CONNECT AND SHARE',guide+'ANDROID').replace('Mac an Intel processor','Mac Intel').replace('built on Windows','for macOS').replace('and 39418 serves','and 39418 also serves').replace('switch to Pair phone','switch to Android')
    if guide not in text:
        text+='\n\n'+guide
    f.write_text(text,encoding='utf-8-sig')
    return directory

def finish(folder):
    archive=out/('PromptPocket-1.1-'+folder.name+'.zip')
    with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=4) as z:
        for f in sorted(folder.rglob('*')):
            if f.is_file():
                z.write(f,f.relative_to(folder).as_posix(),compress_type=zipfile.ZIP_STORED if f.suffix in {'.zip','.apk','.bin'} else zipfile.ZIP_DEFLATED)
    print(sha(archive),archive.name,flush=True)

def build(platform,*options):
    path=out/('build-'+platform)
    run('dotnet','build',src/platform,'-c','Release','--no-self-contained','-p:UseAppHost=false','-o',path,*options)
    return path/'PromptPocket.dll'

def smoke(exe):
    msg=json.dumps(dict(jsonrpc="2.0",id=1,method="tools/list"))+'\n'
    data=run(exe,'--mcp',text=True,input=msg,capture_output=True,timeout=45)
    assert len(json.loads(data.stdout)['result']['tools'])==3
    print('MCP tools verified',flush=True)

def windows():
    test=build('Windows','-p:DefineConstants=VALIDATE%3BWINDOWS')
    run('dotnet',test,'--test',timeout=60)
    dll=build('Windows')
    folder=prepare('Windows')
    payload=folder/'Desktop.zip'
    old=out/'original.zip'
    payload.rename(old)
    with zipfile.ZipFile(old) as z, zipfile.ZipFile(payload,'w',zipfile.ZIP_DEFLATED,compresslevel=3) as new:
        names=z.namelist()
        assert names.count('PromptPocket.dll')==1
        for entry in z.infolist():
            data=dll.read_bytes() if entry.filename=='PromptPocket.dll' else z.read(entry)
            new.writestr(entry.filename,data,compress_type=entry.compress_type)
    manifest=out/'files.txt'
    manifest.write_text('\n'.join(names),encoding='utf8')
    code=out/'Installer.cs'
    code.write_text((src/'Setup/Installer.cs').read_text(encoding='utf8').replace('__HASH__',sha(payload).upper()),encoding='utf-8-sig')
    setup=folder/'PromptPocket Setup.exe'
    run('C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe','/nologo','/target:winexe','/platform:x64','/optimize+','/win32icon:'+str(src/'Windows/pocket.ico'),'/resource:'+str(manifest)+',files.txt','/out:'+str(setup),'/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:Microsoft.CSharp.dll',code)
    run(setup,'--verify-extract',out/'verify')
    app=out/'verify/App-1.0'
    assert sha(app/dll.name)==sha(dll)
    smoke(app/'PromptPocket.exe')
    finish(folder)

def mac():
    dll=build('Mac','-p:RuntimeIdentifiers=')
    for machine,arch in [('Intel','x86_64'),('Apple-Silicon','arm64')]:
        folder=prepare('Mac-'+machine)
        app=folder/'PromptPocket.app'
        exe=app/'Contents/MacOS/PromptPocket'
        run('lipo',exe,'-verify_arch',arch)
        shutil.copyfile(dll,app/'Contents/Resources/Desktop/PromptPocket.dll')
        for prop in ['CFBundleVersion','CFBundleShortVersionString']:
            run('plutil','-replace',prop,'-string','1.1.0',app/'Contents/Info.plist')
        run('codesign','--force','--sign','-','--timestamp=none',app)
        run('codesign','--verify','--deep','--strict',app)
        if arch=='x86_64':
            smoke(exe)
        finish(folder)

if __name__=='__main__':
    {'Windows':windows,'Mac':mac}[sys.argv[1]]()
