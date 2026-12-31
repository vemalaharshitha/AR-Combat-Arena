# iOS deployment

Windows can export the Xcode project. It cannot compile, sign or install an iOS app.

1. Export on Windows: `powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Step iOS`. Output: `Builds/iOS`.
2. Move `Builds/iOS` to a Mac with Xcode 26 or newer, or use the prepared cloud build in `Docs/IOS_SIGNING_AND_CLOUD.md`.
3. Open `Unity-iPhone.xcodeproj`. Under **Signing & Capabilities** choose your Apple team. Change the bundle identifier if `com.arcombatarena.game` is unavailable.
4. Connect the iPhone, enable **Settings > Privacy & Security > Developer Mode**, trust the computer, then press Run.

A free Apple ID can sign for your own device, but the app expires after 7 days. TestFlight needs the paid Apple Developer Program.
Windows path limit: the export creates very long file names. Keep the project folder path under 57 characters (it is 50 in `Downloads\AR GAME\ARCombatArena`), or the export fails with `DirectoryNotFoundException`.
Do not share the `*_DoNotShip` folder inside the export; it holds debug data with local folder paths.
Never commit certificates or provisioning profiles; `.gitignore` excludes them.
