<p align="center">
  <img src="docs/images/hero.svg" width="100%" alt="PromptPocket — take a photo on Android and use it in your next prompt">
</p>

<p align="center">
  <a href="#download"><strong>Download</strong></a> &nbsp; · &nbsp;
  <a href="#quick-start">Quick start</a> &nbsp; · &nbsp;
  <a href="#try-a-prompt">Try a prompt</a> &nbsp; · &nbsp;
  <a href="#questions">FAQ</a> &nbsp; · &nbsp;
  <a href="docs/PRIVACY.md">Privacy</a> &nbsp; · &nbsp;
  <a href="docs/BUILD.md">Build from source</a>
</p>

# PromptPocket for Android, Windows and Mac

Photograph a prototype, record a voice note or pick a ZIP on Android. **PromptPocket sends the files you choose over local Wi-Fi** to a desktop Inbox. Paste them into a compatible app or ask an AI assistant to find them using the [Model Context Protocol (MCP)](#connect-an-ai-tool).

Take three photos at the workbench. Back at your laptop, ask *“Use PromptPocket to compare my last three photos. Which wire moved?”* The desktop keeps a copy, so the phone can stay in your pocket.

## Download

**Choose your computer.** Every desktop ZIP includes the Android APK, a setup guide and an offline speech model. No Android Studio, ADB or separate .NET installation is needed.

<p align="center">
<a href="https://github.com/Sulman-Ahmad/PromptPocket/releases/download/v1.0.0/PromptPocket-1.0-Windows.zip"><img src="docs/images/windows.svg" width="32%" alt="Download Windows x64 and Android"></a>
<a href="https://github.com/Sulman-Ahmad/PromptPocket/releases/download/v1.0.0/PromptPocket-1.0-Mac-Apple-Silicon.zip"><img src="docs/images/silicon.svg" width="32%" alt="Download Mac Apple silicon preview and Android"></a>
<a href="https://github.com/Sulman-Ahmad/PromptPocket/releases/download/v1.0.0/PromptPocket-1.0-Mac-Intel.zip"><img src="docs/images/intel.svg" width="32%" alt="Download Mac Intel preview and Android"></a>
</p>

<p align="center">
  <a href="https://github.com/Sulman-Ahmad/PromptPocket/releases/download/v1.0.0/PromptPocket.apk"><strong>Android APK only</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/Sulman-Ahmad/PromptPocket/releases/tag/v1.0.0">All downloads and release notes</a> &nbsp; · &nbsp;
  <a href="docs/SHA256SUMS.txt">SHA-256 checksums</a>
</p>

> [!IMPORTANT]
> **Mac preview** requires macOS 14 or later. For an M-series Mac, including M5 Pro, choose **Apple silicon**. Both packages passed Apple’s `codesign` integrity check on a hosted Mac. They use ad-hoc signatures and have no Developer ID notarization, so macOS may block launch. [Apple’s guidance](https://support.apple.com/en-us/102445)
>
> The Windows installer has no Authenticode publisher certificate. Android 8 or later is required. The phone app is available for Android only.

## See the workflow

![Windows Inbox with two selected photos and an Android capture screen shown with example files](docs/images/windows-android.png)

*Windows interface and Android mockup with sample files.*

<details>
<summary><strong>See the Mac interface for Apple silicon and Intel</strong></summary>

![PromptPocket Mac interface showing the Inbox, file types and selection controls](docs/images/mac.png)

Both processors use the same layout. This is an interface render with sample data. The Mac menu bar keeps the receiver accessible when the window is hidden.

**What was tested** · [Intel launch and MCP checks](https://github.com/Sulman-Ahmad/PromptPocket/actions/runs/52010366902/job/160811069115) · [Apple silicon package validation](https://github.com/Sulman-Ahmad/PromptPocket/actions/runs/52010599634). The second check verifies the ARM64 executable, bundle signature and included Android APK on an Intel host. See [Mac test runs](https://github.com/Sulman-Ahmad/PromptPocket/actions/workflows/mac-release.yml) for native launch results.

</details>

## Quick start

<details open>
<summary><strong>1 · Install on Windows or Mac</strong></summary>

**Windows** — Extract the entire ZIP. Open `PromptPocket Setup.exe` and leave `Desktop.zip` next to it. Pick a writable installation folder. To start receiving in the background at sign-in, leave the startup box checked.

**Mac preview** — Expand the ZIP with Archive Utility. Drag `PromptPocket.app` into Applications before opening it. To enable sign-in startup, choose **Preferences → Open in the menu bar at login**.

</details>

<details open>
<summary><strong>2 · Install the Android app and pair once</strong></summary>

1. Connect your computer and phone to the same trusted private network. Open **Pair phone** on the desktop.
2. Transfer `Android/PromptPocket.apk` to the phone and tap it to install. Alternatively, choose **Install APK** and scan the temporary download QR with your regular camera on trusted Wi-Fi.
3. Switch the desktop dialog to **Pair phone**. Open PromptPocket on Android and tap **Pair PC**. Scan this second QR **inside the app**. Confirm the computer address. Keep this pairing code private.

The Android app uses the label “PC” for both computer platforms.

</details>

<details open>
<summary><strong>3 · Send something</strong></summary>

Tap **Photo**, **Video**, **Voice note** or **Add files**. Wait for **Sent**, then open the desktop Inbox. Search for `last 3 photos`, a filename or a time such as `16:24`. Click cards to select them, then copy files or paths.

Keep the receiver running. Minimize or close the window to send it to the Windows tray or Mac menu bar. Choose **Quit** there to stop receiving.

</details>

## Try a prompt

### Connect an AI tool

Choose **AI setup → Connect Codex** or **Connect Claude Code** when the relevant CLI is installed. Restart the AI client. Other clients with local MCP over stdio can use **Copy MCP JSON**. Merge only the PromptPocket entry into existing settings.

Connect only clients you trust. They can request synced content and clipboard actions. Their own data handling policies apply when you share files or transcripts.

| What you need | Ask your assistant |
| --- | --- |
| Compare prototype revisions | “Use PromptPocket to inspect the last three photos and list the changes.” |
| Choose specific files | “Open the PromptPocket picker and wait for me to choose.” |
| Recover a spoken idea | “Transcribe my latest PromptPocket voice note. Show me a draft I can edit.” |
| Find a clip from earlier | “Find the video I shared around 16:24 in PromptPocket and give me its path.” |

<details>
<summary><strong>MCP tools and example configuration</strong></summary>

| Tool | Behavior |
| --- | --- |
| `pocket_find` | Searches by name, type, time, item ID or recency. Returns metadata and paths. Set `include_images` to request up to five photo previews. |
| `pocket_pick` | Opens a selection window and returns the items you approve. |
| `pocket_transcribe` | Converts a chosen recording to draft text on your computer. Supports automatic language detection, English and Urdu. |

Example for the default Windows installation on D. Copy the settings from **AI setup** to get your machine’s actual path.

```json
{
  "mcpServers": {
    "promptpocket": {
      "command": "D:\\PromptPocket\\Desktop\\App-1.0\\PromptPocket.exe",
      "args": ["--mcp"]
    }
  }
}
```

Your AI client determines which file types it can open or attach. Videos and archives can be shared by path. For a clipboard-only workflow, skip MCP setup entirely.

</details>

## Questions

<details>
<summary><strong>Does it copy my whole gallery?</strong></summary>

No. Existing files are linked through Android’s picker. Only selected files and captures made in PromptPocket enter the queue. Moving or deleting a linked file before its transfer completes can interrupt delivery.

</details>

<details>
<summary><strong>Does my computer need to be awake?</strong></summary>

You can capture items while the computer is away. Android schedules retries. The receiver must be running on the same local network to complete transfers. Battery optimization can delay retries. Tap **Sync** to try again. Keep the phone app open for large files. Each item can be up to 4 GiB.

</details>

<details>
<summary><strong>Does it use desktop storage?</strong></summary>

Yes. Each received item is a full local copy that remains available after the phone disconnects. **Open folder** shows the files. Removing an item from the phone leaves the desktop copy in place. [See storage locations, permissions and retention](docs/PRIVACY.md).

</details>

<details>
<summary><strong>Can I turn a voice note into text without a cloud service?</strong></summary>

Yes. Select a recording up to 30 minutes long, choose **Transcribe**, then review and edit the result before copying. Whisper Tiny runs on the desktop. Names, technical terms and mixed-language speech can be misheard.

</details>

<details>
<summary><strong>What if the PC or Mac does not appear?</strong></summary>

Check that the desktop receiver is running, both devices use the same private network and the pairing dialog shows the correct local IPv4 address. Avoid guest Wi-Fi with device isolation. If the computer’s IP changed, scan a fresh pairing code. Allow local network access on trusted networks only.

</details>

---

**Created by [Sulman Ahmad](https://github.com/Sulman-Ahmad)** · [Report an issue](https://github.com/Sulman-Ahmad/PromptPocket/issues/new) · [Build instructions](docs/BUILD.md) · [Dependency notices](src/Licenses)
