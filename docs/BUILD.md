# Building PromptPocket

For ready-to-use packages, see [Releases](https://github.com/Sulman-Ahmad/PromptPocket/releases/latest). The build is split into three applications. The Android phone sends content. Each desktop app includes a receiver and a local MCP server.

Use a separate, writable build directory. Keep signing keys, received files and live app data outside the repository. Run the commands below from the repository root.

## Android

Requires Python 3.10+, a JDK 17, Android platform 35 and Build Tools 35 on Windows. The build script expects a portable tools directory with the following layout.

```text
tools/
  jdk-17.../bin/java.exe
  android-35/android.jar
  android-15/aapt2.exe
  android-15/zipalign.exe
  android-15/lib/d8.jar
  android-15/lib/apksigner.jar
```

```powershell
python src/build-android.py C:\tools artifacts/android C:\private\promptpocket-signing
New-Item -ItemType Directory -Force artifacts/releases
Copy-Item artifacts/android/PromptPocket.apk artifacts/releases/PromptPocket.apk
```

The script fetches ZXing Core 3.5.3 from Maven Central if missing, verifies its SHA-256 and builds a signed APK. A new key directory creates a new signing identity. Keep the keystore and password private. A different key cannot update the published APK in place.

## Desktop update 1.1

[The packaging workflow](../.github/workflows/desktop11.yml) builds the desktop assemblies with .NET 10. It reuses the original APK, runtime and speech model from the [verified 1.0 ZIPs](SHA256SUMS-1.0.txt). The iPhone page is embedded from [iPhone.html](../src/iPhone.html). There is no separate iOS build.

For a fresh build directory on each platform, run `python src/release11.py Windows` on Windows or `python3 src/release11.py Mac` on an Intel Mac with Python 3.12. The Windows script tests the transfer endpoints with a disposable library on ports 39417 and 39418. Quit other receivers first. Mac packaging signs both variants ad hoc and checks both signatures. The Intel host runs the Intel MCP test.

## Desktop

Use .NET SDK 10 and PowerShell 7 on Windows for the following release workflow. Windows uses WPF and Windows Forms. Mac uses Avalonia. Both share the receiver, index and query code in [src/Windows](../src/Windows).

```powershell
$env:NUGET_PACKAGES = "$PWD\src\.nuget"
dotnet publish src/Windows/PromptPocket.csproj -c Release -r win-x64 --self-contained -o artifacts/Win
dotnet publish src/Mac/PromptPocket.csproj -c Release -r osx-arm64 --self-contained -o artifacts/osx-arm64
dotnet publish src/Mac/PromptPocket.csproj -c Release -r osx-x64 --self-contained -o artifacts/osx-x64
```

Place the [multilingual Whisper Tiny model](https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-tiny.bin) at `artifacts/ggml-tiny.bin`. The SHA-256 is checked by `src/build_assets.py`. Use the Android build above or place a verified release APK at `artifacts/releases/PromptPocket.apk`. For direct app tests, place copies of both files beside the published executable.

## Packaging

Use a clean artifacts directory for each release. Install Pillow into your build environment. The Windows setup builder uses the .NET Framework 4.x compiler. For the Mac preview the packaging scripts use [apple-codesign](https://github.com/indygreg/apple-platform-rs) 0.29.0. Put rcodesign on PATH or set the RCODESIGN environment variable to its executable path.

```powershell
python src/build_assets.py Win
./src/host.ps1
python src/build_assets.py osx-arm64 osx-x64
python src/bundle.py osx-arm64 osx-x64
python src/verify_mac.py
python src/package.py
```

The distributable archives are written to `artifacts/releases`. The local checks cover executable pages, resource hashes and architecture. The bundles use ad-hoc signing. A cross-platform CMS verifier reported an error on 1.0. Subsequent checks of both final bundles using Apple's `codesign --verify --deep --strict` on macOS passed. Test on both architectures and obtain Developer ID signing and notarization before a trusted general release.

## Dependencies

This project uses .NET, QRCoder, ZXing, Avalonia, NAudio, Whisper.net, whisper.cpp and Whisper Tiny. Dependency notices are included in [Licenses](../src/Licenses) and the packaged desktop apps. Do not publish your own Inbox, private keys or pairing data.
