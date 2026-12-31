# iPhone deployment: Mac route and cloud route

Checked on 2026-12-31. Both routes start from the same exported Xcode project, `Builds/iOS`.
**Neither route has been run yet.** Until one of them signs the app, there is nothing that can be installed on an iPhone.

## Requirements for both routes
| Requirement | Detail |
| --- | --- |
| Xcode | **26 or newer.** ARKit plug-in 6.3.5 was built with Xcode 26.0.1 and requires it |
| macOS | Xcode 26.0 needs macOS 15.6 or newer; Xcode 26.6 needs macOS 26.2 or newer. Check Apple's table for other versions |
| iPhone | iOS 16 or newer, Developer Mode on. Use an Xcode version that supports the iOS version on the phone |
| Bundle ID | `com.arcombatarena.game`. It must be unique at Apple; change it in Xcode if registration is refused |
| Apple account | Free Apple ID or paid Apple Developer Program, see below |

| | Free Apple ID | Paid Apple Developer Program |
| --- | --- | --- |
| Install on your own iPhone from Xcode | Yes | Yes |
| Profile lifetime | 7 days, then install again | Longer (reported as one year) |
| TestFlight and App Store | No | Yes |
| Signing files for cloud services | Not practical | Yes |

ARKit and the camera need no special entitlement, so a free Apple ID should be enough for a demonstration from a Mac.

## Route A: Mac with Xcode
1. On Windows, zip `Builds/iOS` without the `*_DoNotShip` folder, copy it to the Mac and unzip it to a short path.
2. In Terminal, in that folder: `chmod +x *.sh`. Windows zips lose the executable flag.
3. Open `Unity-iPhone.xcodeproj`. In **Xcode > Settings > Accounts**, add your Apple ID.
4. Select the **Unity-iPhone** target, then **Signing & Capabilities**. Keep **Automatically manage signing** on and choose your team.
5. Connect the iPhone by cable and tap **Trust**. Turn on **Settings > Privacy & Security > Developer Mode** and restart the phone.
6. Choose the iPhone as the destination and press **Run**. The first build is slow because it compiles all the C++ code.
7. If iOS blocks the app, approve it in **Settings > General > VPN & Device Management**.

With a free Apple ID, install within 7 days of the demonstration.

## Route B: cloud Mac
| Service | Fits when | Watch for |
| --- | --- | --- |
| GitHub Actions, `macos-26` runner | You want to compile the exported Xcode project. No Unity licence needed on the runner | macOS minutes cost more than Linux; check your allowance. GitHub refuses single files over 100 MB and `libiPhone-lib.a` is about 230 MB, so upload the export as a release asset, not as committed files |
| Unity Build Automation | You want Unity to build and sign from the repository | Needs the paid Apple program, a `.p12` certificate and a provisioning profile |
| Codemagic | You want signing and TestFlight upload in one service | Its Unity guide asks for a paid Unity licence; building the exported Xcode project may avoid that (untested) |

### Step 1: compile check, no Apple account needed
This finds compile and link errors early. It does **not** produce an installable app. Run it in the export folder on the cloud Mac (untested template):

```bash
chmod +x *.sh
xcodebuild -project Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release \
  -sdk iphoneos -destination 'generic/platform=iOS' CODE_SIGNING_ALLOWED=NO build
```

### Step 2: signed build
1. Join the Apple Developer Program.
2. Register the bundle ID and the iPhone's UDID, then create a certificate and a provisioning profile.
3. Store them only in the service's encrypted secrets, never in this repository.
4. Archive and export a signed `.ipa`, or upload it to TestFlight.

TestFlight is the best fit for a download link. External testers need Apple's beta review first, so allow several days.

## Early device test of the menu-only build
| Check | State |
| --- | --- |
| Xcode project exported with 0 errors | Done (commit `7ba7259`) |
| ARKit library, `ARKit.framework` and Metal linked | Done |
| Camera text, landscape only, iOS 16+, ARM64 | Done |
| No signing data in the export | Done |
| Compiled by Xcode 26 or newer | **Not done** |
| Signed with an Apple account | **Not done** |
| Installed and launched on the iPhone | **Not done** |

Verdict: ready to hand to Xcode, not yet installable. An early test is worthwhile because it proves signing, launch, touch and the safe area before AR is added. It cannot test AR.

## Sources
- [Xcode system requirements](https://developer.apple.com/xcode/system-requirements)
- [Apple membership comparison](https://developer.apple.com/support/compare-memberships)
- [GitHub macOS 26 runners](https://github.blog/changelog/2026-02-26-macos-26-is-now-generally-available-for-github-hosted-runners/)
- [Unity Build Automation: sign an iOS application](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-ios-application)
- [Codemagic: building a Unity app](https://docs.codemagic.io/yaml-quick-start/building-a-unity-app/)
- ARKit plug-in 6.3.5 `CHANGELOG.md` (Xcode 26 requirement)
