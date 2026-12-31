# iPhone deployment: Mac route and cloud route

Checked on 2026-12-31. Both routes start from the same exported Xcode project, `Builds/iOS`.
Route B has compiled the app without signing it. Until one route signs it, it cannot be installed on an iPhone.

**Decision (2026-12-31): no paid Apple membership.** TestFlight (B2) is therefore not used. The free ways are Route A on a borrowed Mac, or the Android APK on an ARCore phone.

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
| Signing inside the cloud build | No | Yes |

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

## Route B: cloud Mac (chosen on 2026-12-31)
GitHub's `macos-26` machine compiles the Xcode project that Windows exports. Its default Xcode is 26.6, and no Unity licence is needed there.
Prepared: `.github/workflows/ios.yml` (the build steps) and `Tools/pack_ios.ps1` (packs the export).
**The `unsigned` goal works** (run 1, 2026-12-31, 3.5 minutes). The `testflight` goal has not been tried.

| | B1: unsigned build | B2: TestFlight |
| --- | --- | --- |
| Apple account | Free Apple ID | Paid Apple Developer Program |
| Workflow goal | `unsigned` | `testflight` |
| Result | `ARCombatArena-unsigned.ipa`, which you sign on your own PC | A build in the TestFlight app |
| Works for | 7 days, then install again | 90 days |
| Watch for | Needs a third-party signing tool, see below | The first setup has the most steps |

Run B1 first in both cases. It proves that the app compiles, and it needs no Apple account.

### Step 1: put the build on GitHub (you)
Only two files leave your PC. The game's source code and Git history stay here.
1. Create a **private** repository on GitHub, for example `arcombatarena-ios`, and let it add a README.
2. **Add file > Create new file**, name it `.github/workflows/ios.yml`, paste the content of that file from this project, and commit.
3. **Releases > Create a new release**, tag `ios-export`, attach `Builds/ios-export.zip`, publish. A release file must be under 2 GB.

After a new export, run `Tools/pack_ios.ps1` again and replace the file in that release.

If the upload does not work, run `python Tools/split_ios.py` and attach every file in `Builds/ios-parts` instead. They total about 121 MB, each under 10 MB. The workflow joins them and checks the result.

### Step 2: compile (you press the button)
1. **Actions > iOS > Run workflow**, keep the goal `unsigned`.
2. If it succeeds, download `ARCombatArena-unsigned` at the bottom of the run page. It is kept for 3 days.
3. If it fails, download `xcodebuild-log` from the same place.

Cost: GitHub Free includes 12 USD of build time a month for private repositories. The Mac costs 0.062 USD a minute, so that is about 190 minutes. The first build took 3.5 minutes. The workflow stops itself after 90 minutes.

### Step 3, B1: install with a free Apple ID
An unsigned `.ipa` cannot be installed as it is. A tool such as Sideloadly signs it on Windows and installs it by cable.
- It is **not** an Apple tool and asks for your Apple ID. Decide whether you accept that; a separate Apple ID made for this purpose limits the risk.
- It needs the web versions of iTunes and iCloud, not the Microsoft Store versions.
- Its Windows installer had no digital signature when checked on 2026-12-31, so its publisher cannot be confirmed. A Microsoft Defender scan found nothing. It was not run.
- Windows Smart App Control is on for the development PC and may block the tool. Do not turn it off for this; use Route A on a borrowed Mac or another PC instead.
- Turn on **Settings > Privacy & Security > Developer Mode**, then trust the account in **Settings > General > VPN & Device Management**.
- The app stops opening after 7 days, so install it shortly before the demonstration.

To use only Apple's tools with a free Apple ID, use Route A on a borrowed Mac.

### Step 3, B2: TestFlight with the paid account
1. Join the Apple Developer Program (99 USD a year). Approval can take time, so start early.
2. In the developer portal, register the App ID `com.arcombatarena.game`. If it is taken, choose another and change `BundleId` in `ProjectConfigurator.cs` before exporting again.
3. In App Store Connect, create the app with that bundle ID.
4. In **Users and Access > Integrations**, create an App Store Connect API key with the **Admin** role. Lower roles are reported to fail when Apple manages the certificate. The `.p8` file can be downloaded only once.
5. In the GitHub repository, open **Settings > Secrets and variables > Actions** and add:

| Secret | Value |
| --- | --- |
| `ASC_KEY_ID` | Key ID of the API key |
| `ASC_ISSUER_ID` | Issuer ID shown above the list of keys |
| `ASC_KEY_P8` | Whole text of the `.p8` file |
| `APPLE_TEAM_ID` | Team ID from the membership page |

6. Run the workflow with the goal `testflight`. Xcode creates the certificate and profile itself.
7. When Apple has processed the build, answer its encryption question, add yourself as an internal tester and install through the TestFlight app. Internal testers need no beta review; external testers do.

An Admin key gives full access to your Apple developer account. Never paste it into a chat, a commit or a document, and revoke it when the project ends.

## State
| Check | State |
| --- | --- |
| Xcode project exported with 0 errors | Done |
| ARKit library, `ARKit.framework` and Metal linked | Done |
| Camera text, landscape only, iOS 16+, ARM64 | Done |
| App icon, including the 1024-pixel store icon | Done |
| No signing data in the export | Done |
| Compiled by Xcode 26.6, 0 errors | Done, cloud run 1 |
| Signed with an Apple account | **Not done** |
| Installed and played on the iPhone | **Not done** |

## Sources
- [Xcode system requirements](https://developer.apple.com/xcode/system-requirements)
- [Apple membership comparison](https://developer.apple.com/support/compare-memberships)
- [GitHub macOS 26 runners](https://github.blog/changelog/2026-02-26-macos-26-is-now-generally-available-for-github-hosted-runners/)
- [macOS 26 runner contents](https://github.com/actions/runner-images/blob/main/images/macos/macos-26-arm64-Readme.md)
- [GitHub Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions) and [runner prices](https://docs.github.com/en/billing/reference/actions-runner-pricing)
- [GitHub release file limits](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases)
- [TestFlight overview](https://developer.apple.com/help/app-store-connect/test-a-beta-version/overview-of-testflight/)
- [Admin role for cloud signing, forum report](https://developer.apple.com/forums/thread/698117)
- [Sideloadly FAQ](https://sideloadly.io/faq)
- ARKit plug-in 6.3.5 `CHANGELOG.md` (Xcode 26 requirement)
