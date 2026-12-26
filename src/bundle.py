from build_assets import *
import plistlib
sign=os.environ.get('RCODESIGN','rcodesign.exe')
def appbuild(platform):
 old=dist/platform/'PromptPocket.app/Contents'
 bundle=a/'macRelease'/platform/'PromptPocket.app'
 c=bundle/'Contents'
 r=c/'Resources'
 d=r/'Desktop'
 main=c/'MacOS/PromptPocket'
 cp(base/(platform+'-host'),main)
 for p in ['PkgInfo','Info.plist']:cp(old/p,c/p)
 for f in (old/'Resources').iterdir():cp(f,r/f.name)
 for f in (old/'MacOS').rglob('*'):
  if not f.is_file() or f.name=='PromptPocket':continue
  cp(f,d/f.relative_to(old/'MacOS'))
 with (a/(platform+'.release.log')).open('w') as log:
  subprocess.run([sign,'sign',bundle],stdout=log,stderr=subprocess.STDOUT,check=True)
 print(platform,'signed')
 info=subprocess.check_output([sign,'print-signature-info',main],text=True)
 assert 'CodeSignatureFlags(ADHOC)' in info and 'identifier: local.promptpocket.desktop' in info
 assert b'../Resources/Desktop/PromptPocket.dll' in main.read_bytes()
 resources=c/'_CodeSignature/CodeResources'
 refs=plistlib.loads(resources.read_bytes())['files2']
 print(platform,'resources',len(refs))
 for f in r.rglob('*'):
  if not f.is_file():continue
  key=f.relative_to(c).as_posix()
  assert key in refs,key
  if 'hash2' in refs[key]:assert hashlib.sha256(f.read_bytes()).digest()==refs[key]['hash2'],key
 for file in [resources,c/'Info.plist']:
  assert digest(file) in info
 assert (d/'PromptPocket.dll').exists() and (d/'libhostfxr.dylib').exists()
 assert digest(d/'PromptPocket.apk')==digest(apk)
 assert digest(d/'ggml-tiny.bin')==digest(model)
 print(platform,'verified bundle resources, launcher metadata and app path')
if __name__=='__main__':
 for rid in sys.argv[1:]:appbuild(rid)
