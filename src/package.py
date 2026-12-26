from build_assets import *
from concurrent.futures import ThreadPoolExecutor
common="""
CONNECT AND SHARE

1. Open PromptPocket on the computer and select Pair phone. Connect your Android phone to the same trusted private network. Allow local network access if prompted.
2. Select Install APK and scan that QR with your regular phone camera. You can also transfer the included Android/PromptPocket.apk directly. The QR download is temporary local HTTP, so use a trusted network. The APK is signed locally. Android 8 or later is required.
3. Select Pair phone in the desktop dialog. In the Android app choose Pair PC, scan this second code and confirm the address. Keep this code private. Re-pair if your computer's LAN address changes.
4. Capture a photo, video, voice note or text note, or choose Add files. Only items you select are sent. Linked phone files stay in their original locations. Each upload creates a full desktop copy over pinned HTTPS. Deleting a phone item does not remove the desktop copy.
5. Leave the desktop app running. Minimize or close the window to keep receiving. Open it again from the tray or menu bar and use Quit to stop. Android background retries may be delayed. Keep the Android app open for large transfers. Maximum file size is 4 GiB.

AI AND CLIPBOARD

Use AI setup to connect Codex or Claude Code with the installed CLI, then restart the AI app. For other local MCP clients, copy the JSON settings and merge them into that client's configuration. Only connect clients you trust. They can request synced content, clipboard actions and transcripts. AI services may upload selected content according to their own settings.

Try “Use PromptPocket to inspect my last three photos” or “Open the PromptPocket picker and let me select attachments.” In the Inbox, search for last 3 photos, last 1 audio, a time such as 16:24 or any part of a name. Select one recording to transcribe it offline. Review the draft before using it. For unsupported attachments, use Copy paths or Open folder.

The application includes its desktop runtime and a multilingual Whisper Tiny model for offline voice transcription. See the included license notices. No phone data or pairing credentials are included in this distribution.
"""
win="""PromptPocket 1.0   |   Windows x64 + Android

Extract the entire ZIP to a folder. Run PromptPocket Setup.exe. Leave Desktop.zip next to the installer. It contains the application files, offline speech model and runtime. The installer is locally built and does not have an Authenticode publisher certificate.

Choose the installation folder. D:\\PromptPocket\\Desktop is the default if D exists. Otherwise select another writable local folder. On a removable drive, keep it connected at login. The App-1.0 subfolder contains the program, Inbox holds received files and .private holds pairing and index data. The app uses the normal Windows user registry for login and installer registration.

Start at sign-in is checked by default. Change it in Preferences. System, Light and Dark appearance are available. Allow the app on your private network only. TCP 39417 is used for HTTPS transfers and 39418 serves the short-lived Android installer link.

For upgrades, quit the old receiver and close connected AI clients before running Setup. Use the same installation folder. Old portable copies in other folders have separate Inboxes. Reconnect your AI client to the installed version. To uninstall, quit the app, then use Installed apps. Personal data is retained.
"""
mac="""PromptPocket 1.0   |   Mac ARCH + Android   |   Preview

Use this build on a Mac with ARCH and macOS 14 or later. This is a native application bundle built on Windows. It has an ad-hoc signature and has not been notarized or launched on a physical Mac. No Xcode, conversion or separate .NET installation is required.

1. Expand the archive with macOS Archive Utility. Drag PromptPocket.app to Applications before launching. Keep the .app intact.
2. The app is not signed by an identified Apple developer. macOS may block first launch. Review Apple's guidance at https://support.apple.com/en-us/102445 and proceed only if you trust the build. Do not disable Gatekeeper. If macOS reports a damaged app, stop and request a verified build.
3. Open Preferences and enable Open in the menu bar at login if desired. System is the default appearance. Change it to Light or Dark if you prefer. On a Mac the app uses the menu bar for background access.
4. Inbox, pairing information and settings stay in ~/Library/Application Support/PromptPocket. This keeps the application bundle intact during upgrades. The optional login setting uses ~/Library/LaunchAgents/local.promptpocket.desktop.plist. Turn it off before removing the app.
5. For AI setup, use the CLI buttons or merge the copied MCP settings into a compatible client. If the app is moved, update those settings. Right-click an item to reveal it in Finder.
"""
def add(z,src,name,executable=False,store=False):
 info=zipfile.ZipInfo(name,(2026,12,27,1,0,0))
 info.create_system=3
 info.external_attr=(stat.S_IFREG|(0o755 if executable else 0o644))<<16
 info.compress_type=zipfile.ZIP_STORED if store else zipfile.ZIP_DEFLATED
 with z.open(info,'w') as dest,open(src,'rb') as rd:shutil.copyfileobj(rd,dest,1048576)
def single(platform):
 iswin=platform=='Windows'
 label={'Windows':'Windows','osx-arm64':'Mac-Apple-Silicon','osx-x64':'Mac-Intel'}[platform]
 file=out/('PromptPocket-1.0-'+label+'.zip')
 guide=win if iswin else mac.replace('ARCH','Apple silicon (M-series)' if 'arm' in platform else 'an Intel processor')
 with zipfile.ZipFile(file,'w',compression=zipfile.ZIP_DEFLATED) as z:
  z.writestr('Start here.txt',(guide+common).encode('utf-8-sig'))
  add(z,apk,'Android/PromptPocket.apk')
  if iswin:
   for nm in ['PromptPocket Setup.exe','Desktop.zip']:add(z,dist/'Windows'/nm,nm,store=nm.endswith('zip'))
  else:
   directory=a/'macRelease'/platform
   for f in sorted(directory.rglob('*')):
    if f.is_file():
     rel=f.relative_to(directory).as_posix()
     add(z,f,rel,f.name in ['PromptPocket','createdump'] or f.suffix=='.dylib',f.name=='ggml-tiny.bin')
 with zipfile.ZipFile(file) as z:
  assert z.testzip()==None
  assert not any(any(s in n.lower().split('/') for s in ['inbox','.private','private signing','signing','token.bin','identity.bin']) for n in z.namelist())
  if not iswin:
   assert z.getinfo('PromptPocket.app/Contents/MacOS/PromptPocket').external_attr>>16 & 0o111
   assert z.read('PromptPocket.app/Contents/Resources/Desktop/PromptPocket.apk')==apk.read_bytes()
  assert z.read('Android/PromptPocket.apk')==apk.read_bytes()
 print(file.name,file.stat().st_size,'bytes',flush=True);return file
if __name__=='__main__':
 with ThreadPoolExecutor(max_workers=3) as pool:packages=list(pool.map(single,['Windows','osx-arm64','osx-x64']))
 allzip=out/'PromptPocket-1.0-All.zip'
 with zipfile.ZipFile(allzip,'w') as z:
  z.writestr('Start here.txt','Choose the Windows, Mac Apple silicon or Mac Intel ZIP. Extract the chosen ZIP completely. Each includes the same Android APK. For Mac, see Apple menu > About This Mac to check your processor. Share just the matching ZIP with your friend. Mac packages are unnotarized previews.\\n'.replace('\\n','\n'))
  z.writestr('SHA256SUMS.txt',''.join(digest(f)+'  '+f.name+'\n' for f in packages))
  for f in packages:add(z,f,f.name,store=True)
  add(z,apk,'Android/PromptPocket.apk')
 with zipfile.ZipFile(allzip) as z:assert z.testzip()==None
 print('Complete archive',allzip.stat().st_size,'bytes')
