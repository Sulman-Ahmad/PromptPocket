"""Build with Python 3.10+, JDK 17, Android 35 platform and Build Tools 35."""
import os, sys, shutil, secrets, subprocess, zipfile
from pathlib import Path
base = Path(__file__).resolve().parent
src = base/'Android'
# The build only needs ZXing Core, pinned to the published version.
zxing=base/'Lib/zxing.jar'
if not zxing.exists():
    import urllib.request, hashlib
    zxing.parent.mkdir(parents=True,exist_ok=True)
    data=urllib.request.urlopen('https://repo.maven.apache.org/maven2/com/google/zxing/core/3.5.3/core-3.5.3.jar',timeout=60).read()
    if hashlib.sha256(data).hexdigest()!='8d8064c1636fdaef7189dd9055c7d59950a8940a12f2293956446ec3c109fd82':
        raise RuntimeError('Unexpected ZXing checksum')
    zxing.write_bytes(data)
tools = Path(sys.argv[1]).resolve()
out = Path(sys.argv[2]).resolve()
keydir = Path(sys.argv[3]).resolve()
for p in [out,keydir]:p.mkdir(exist_ok=True,parents=True)
bt = tools/'android-15'
platform = tools/'android-35'/'android.jar'
java = next(tools.glob('jdk-17*/bin'))
def run(*args):
    subprocess.run([str(a) for a in args],check=True)
for name in ['gen','compiled','dex']:(out/name).mkdir(exist_ok=True)
run(bt/'aapt2.exe','compile','--dir',src/'res','-o',out/'resources.zip')
run(bt/'aapt2.exe','link','-I',platform,'--manifest',src/'AndroidManifest.xml','--java',out/'gen','-o',out/'base.apk',out/'resources.zip')
run(java/'javac.exe','-encoding','UTF-8','-source','8','-target','8','-bootclasspath',str(platform)+os.pathsep+str(bt/'core-lambda-stubs.jar'),'-cp',base/'Lib/zxing.jar','-d',out/'compiled',*src.glob('*.java'),*(out/'gen').rglob('*.java'))
run(java/'jar.exe','cf',out/'compiled.jar','-C',out/'compiled','.')
run(java/'java.exe','-cp',bt/'lib/d8.jar','com.android.tools.r8.D8','--release','--min-api','26','--lib',platform,'--output',out/'dex',out/'compiled.jar',base/'Lib/zxing.jar')
with zipfile.ZipFile(out/'base.apk','a') as z:
    for f in (out/'dex').glob('*.dex'):z.write(f,f.name,zipfile.ZIP_DEFLATED)
run(bt/'zipalign.exe','-f','4',out/'base.apk',out/'aligned.apk')
password=keydir/'pass.txt'
ks=keydir/'PromptPocket.p12'
if not ks.exists():
    password.write_text(secrets.token_hex(28))
    run(java/'keytool.exe','-genkeypair','-dname','CN=PromptPocket Local Build','-storetype','PKCS12','-keystore',ks,'-storepass:file',password,'-alias','pocket','-keyalg','RSA','-keysize','3072','-validity','10000')
apk=out/'PromptPocket.apk'
sign=[java/'java.exe','-jar',bt/'lib/apksigner.jar']
run(*sign,'sign','--ks',ks,'--ks-pass','file:'+str(password),'--out',apk,out/'aligned.apk')
run(*sign,'verify','--verbose','--print-certs',apk)
run(bt/'aapt.exe','dump','badging',apk)

