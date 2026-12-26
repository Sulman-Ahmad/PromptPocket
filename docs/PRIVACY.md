# Where your files go

| Action | What is stored |
| --- | --- |
| Take an ordinary phone photo | PromptPocket does not import it. |
| Pick an existing file | Android keeps a reference to that item. The desktop saves a complete copy after transfer. |
| Record or capture inside the Android app | The app stores the original in its private storage and queues it for the paired computer. |
| Remove an Android entry | A linked original stays on the phone. An in-app original is deleted. Files already received by the computer remain. |
| Transcribe a recording | Whisper runs on the desktop. Check the text before using it. |
| Connect an AI client | The client can request Inbox data, previews, transcription and clipboard actions. Its own data handling rules apply. |

## Network and access

- Use a trusted private IPv4 network. The Android pairing QR contains a secret and a certificate fingerprint. Keep it private. **Pair phone → Revoke phone access** invalidates the existing phone credentials.
- Android transfers use HTTPS with a pinned certificate on TCP 39417. TCP 39418 serves the Android installer via a short-lived HTTP link while the installation screen is open. You can instead transfer the APK directly.
- The optional iPhone sender uses unencrypted HTTP on TCP 39418. Only enable it on a trusted private network. A network observer may intercept uploads or inject files. The QR grants temporary upload access. It works for up to 10 minutes, 100 attempts or 1 GiB. Close the QR window to revoke access. Keep Safari open until delivery completes. Only selected items and notes are sent, and the computer stores a full copy.
- The local receiver has no network endpoint for browsing received files. Treat any files and instructions they contain as untrusted.
- Incoming files occupy space on the computer. There is no automatic deletion. Keep the data folder off shared drives and protect it with your operating system's access controls.
- If you delete a PC file, its metadata can remain in the local index. Removing the desktop application can also leave local files and pairing settings behind.

## Desktop storage

**Windows** keeps the Inbox and .private directories inside the installation folder. The default is D:\PromptPocket\Desktop when D is available. A removable drive needs to be present at sign-in.

**macOS preview** uses ~/Library/Application Support/PromptPocket. Disable the optional login setting before removing the app.

## Disconnect an AI client

For CLI-based registration use `codex mcp remove promptpocket` or `claude mcp remove --scope user promptpocket`. For other MCP clients remove the promptpocket entry. Restart the client. Quitting the desktop receiver stops incoming transfers. A registered MCP client can still access the existing library.
