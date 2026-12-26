"""Read-only integrity check of the application's ad-hoc signing manifests, not an Apple trust or Gatekeeper check."""
import hashlib,struct,plistlib,sys
from pathlib import Path
def verify_app(contents,cpu):
 b=(contents/'MacOS/PromptPocket').read_bytes()
 def unpack(fmt,n):return struct.unpack_from(fmt,b,n)
 magic,arch,_,_,n=unpack('<5I',0)
 assert magic==0xfeedfacf and arch==cpu
 p=32;start=None
 for _ in range(n):
  cmd,size=unpack('<2I',p)
  if cmd==0x1d:start,length=unpack('<2I',p+8)
  p+=size
 assert start and start+length<=len(b)
 magic,total,n=unpack('>3I',start)
 assert magic==0xfade0cc0
 slots=dict(unpack('>2I',start+12+8*i) for i in range(n))
 cd=start+slots[0]
 magic,sz,ver,flags,hashOffset,idOffset,special,nHash,limit=unpack('>9I',cd)
 hs,ht,_,page=unpack('4B',cd+36)
 assert flags&2 and ht==2 and hs==32 and magic==0xfade0c02 and limit==start
 page=1<<page
 assert (limit+page-1)//page==nHash
 def signhash(idx):return b[cd+hashOffset+hs*idx:cd+hashOffset+hs*(idx+1)]
 for i in range(nHash):
  assert signhash(i)==hashlib.sha256(b[page*i:min(limit,page*(i+1))]).digest()
 for slot,name in [(1,'Info.plist'),(3,'_CodeSignature/CodeResources')]:
  assert signhash(-slot)==hashlib.sha256((contents/name).read_bytes()).digest()
 resources=plistlib.loads((contents/'_CodeSignature/CodeResources').read_bytes())['files2']
 for rel,value in resources.items():
  file=contents/rel
  assert file.is_file()
  if 'hash2' in value:assert hashlib.sha256(file.read_bytes()).digest()==value['hash2']
 print(contents.parent.parent.name,'verified',nHash,'executable pages and',len(resources),'resource entries')
root=Path(__file__).resolve().parents[1]/'artifacts/macRelease'
for platform,cpu in [('osx-arm64',0x0100000C),('osx-x64',0x01000007)]:
 verify_app(root/platform/'PromptPocket.app/Contents',cpu)
