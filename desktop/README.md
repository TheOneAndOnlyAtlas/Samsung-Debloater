# Universal Samsung Debloater — By: Atlas (dxpectra)

An approachable, package-aware desktop GUI for auditing, disabling, user-uninstalling, restoring, and undoing optional software changes on Samsung Galaxy phones and tablets.

The same application runs on **Windows, macOS, and Linux**. Official release packages are self-contained: users do not need to install .NET, PowerShell, Python, or a development environment.

## Highlights

- Friendly cross-platform GUI built with Avalonia and .NET 10 LTS.
- 1,401 categorized package definitions: Samsung, Google, Galaxy/Google AI, carrier, third-party, and optional Android components.
- Six profiles: Simple Debloat, Carrier Debloat, De-AI, Full De-Google, Full De-Samsung, and Full Debloat.
- Device-aware: detects the connected model, CSC, Android version, One UI version, security patch, and actual package states.
- Reversible **Disable** is the default action; user-0 uninstall remains an explicit advanced option.
- Four risk levels, typed Critical confirmation, and an expanded core policy that hard-blocks phone/telecom, fonts, input, UI, setup, connectivity, security, accessibility, and framework components.
- A pre-change snapshot and detailed JSON operation log are saved before changes.
- Restore never clears app data. One-time undo returns the latest logged operation to its earlier package states.
- Searches and filters all known entries while showing installed matches by default.
- Exports reviewable PowerShell or POSIX shell commands.

No static database can promise every future package used by every carrier, country, model, or firmware. The catalog is broad, but the app only acts on packages detected on the connected device.

## Requirements

1. A Samsung Galaxy phone or tablet running One UI 5.1 through 9.5.
2. [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) from Google.
3. USB debugging enabled under **Settings → Developer options**.
4. A data-capable USB cable, or an already-configured wireless ADB connection.

Samsung USB drivers may be needed on Windows. macOS and most Linux systems do not require an OEM USB driver; some Linux distributions require an Android udev rule.

## Windows

1. Extract `Universal-Samsung-Debloater-Windows-x64.zip`.
2. Run `UniversalSamsungDebloater.exe`.
3. If ADB is not found automatically, open **ADB settings → Browse…** and choose `adb.exe` from Platform-Tools.

Use the ARM64 package for Windows-on-ARM devices.

## macOS

1. Download the Apple Silicon (`arm64`) build for M-series Macs or `x64` for Intel Macs.
2. Extract the ZIP and move **Universal Samsung Debloater.app** to Applications if desired.
3. On first launch, Control-click the app and choose **Open** if Gatekeeper asks about the unsigned community build.
4. Choose `adb` from the extracted Platform-Tools folder if it is not already in `PATH`.

The supplied build is not Apple-notarized or Developer ID signed.

## Linux

1. Extract the x64 or ARM64 ZIP.
2. If your archive utility did not preserve permissions, run:

   ```sh
   chmod +x UniversalSamsungDebloater
   ```

3. Launch `./UniversalSamsungDebloater`.
4. Choose `adb` from Platform-Tools if it is not already in `PATH`.

Desktop Linux requires the usual graphics libraries used by Avalonia, including OpenGL/EGL and `libgbm`. Modern Ubuntu, Fedora, Debian, Mint, Arch, and similar desktop installations normally already include them.

## Recommended first run

1. Connect and unlock the Galaxy device.
2. Click **Refresh devices** and accept the USB-debugging prompt on the phone.
3. Click **Scan device**.
4. Load **Simple Debloat**. The list switches to **Selected only** for review.
5. Uncheck any apps you use and keep the action on **Disable (recommended)**. Switch the state filter back to **All states** to browse again.
6. Apply, reboot, and test calls, messaging/RCS, mobile data, Wi-Fi, Bluetooth, camera, biometrics, notifications, payments, Android Auto, DeX, casting, wearables, accessibility, and emergency functions.

Make small changes first. A package that is optional for one user can be essential for another.

## Profile notes

- **Simple Debloat** covers Global Goals, Samsung Find, Bixby Voice and wake-up, Gaming Hub, Creative Studio, Samsung News/Free, Notes, Tips, Internet, YouTube Music, TV Plus, SmartThings, Health, Members, and partner clutter. Keep Samsung Find if you use device or SmartTag finding, and keep apps you rely on for personal data or smart-home control. The separate Find My Mobile and SmartThings framework packages stay protected.
- **Simple Debloat** also offers Spotify, Galaxy Wearable, Smart Switch, Google Meet, Gemini Notebook (NotebookLM), Samsung Wallet, and Google Wallet. Uncheck the Wallet apps or Galaxy Wearable if you depend on payments, passes, digital keys, or watch and earbud controls. Keep Smart Switch enabled during transfers.
- **Simple Debloat** now also includes the former Samsung and Google optional profiles. It keeps Play Store and Play services.
- **Carrier Debloat** covers the 87 requested IDs and existing carrier entries. The **Carrier review** filter displays the installed candidates and their protection status. Turn on **Show absent** to inspect the entire list. SIM, APN, provisioning, carrier dialers, messaging, visual voicemail, tethering, and unverified dependencies stay protected. Diagnostics and selected carrier features may stop working.
- **Full De-Google** can interrupt Play Store updates, push notifications, Google sign-in, app licensing, location APIs, Wear OS, banking apps, RCS, Android Auto, backups, and apps that assume Google Play services exists. It preserves the dialer, keyboard, WebView, setup, accessibility packages, fonts, and Android framework.
- **Full De-Samsung** adds Galaxy Store, Samsung Cloud, Customization Service, and other reviewed Samsung apps and AI services. Galaxy Store app updates and Samsung Cloud backups can stop. Samsung Account, firmware updates, Phone, and essential One UI components stay protected.
- **De-AI** includes Gemini, Gemini Notebook, Bixby, Google and Samsung AI Core, Android System Intelligence, Private Compute Services, and reviewed on-device models and services. Integrated AI can remain in apps and firmware. Disabling Android System Intelligence may affect Live Caption and other convenience features.
- **Full Debloat** is the union of the other five profiles, so it includes Full De-Google, Full De-Samsung, De-AI, and Carrier Debloat. Review the selected apps closely before running it. Expert system-wide changes require typed confirmation.
- Presets select enabled packages from reviewed lists. Specific optional apps such as Samsung Notes or YouTube Music can also be disabled when Android classifies them as regular apps. Uninstall is reserved for reviewed system preloads that have a system copy available. Command export follows the selected action's eligibility rules.

## Repair a package changed by v3.0.0

Scan the same Galaxy device and use **Undo last** if the affected change is the most recent logged operation. To repair individual packages, search for **Samsung Phone** by package ID (`com.samsung.android.dialer`) or search for the affected font. Select the disabled or user-uninstalled row and click **Restore selected**. Protected packages can be selected in those states for repair. Restore brings back the package when its system copy is still available. App data removed by an earlier uninstall may require a separate backup.

## What the actions mean

Disable runs the equivalent of:

```text
adb shell pm disable-user --user 0 PACKAGE
```

Uninstall for user 0 runs:

```text
adb shell pm uninstall --user 0 PACKAGE
```

User-0 uninstall keeps the read-only system APK and usually recovers little system-partition space. Restore re-enables disabled apps directly and uses `cmd package install-existing` for packages uninstalled for user 0.

Snapshots and operation logs are stored under the operating system's local application-data directory in `UniversalSamsungDebloater/`.

## Build from source

Prerequisites: .NET 10 SDK and internet access for the pinned Avalonia 12.2.1 framework packages and DataGrid 12.1.2.

```sh
dotnet restore
dotnet build -c Release
dotnet run -- --self-test
```

Publish a self-contained build:

```sh
dotnet publish -c Release -r win-x64 --self-contained true
dotnet publish -c Release -r osx-arm64 --self-contained true
dotnet publish -c Release -r linux-x64 --self-contained true
```

`build/Build-Release.ps1` publishes all six supported runtime identifiers and creates release archives.

## Licensing and sources

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). The project is distributed under GPL-3.0 because its transformed catalog incorporates GPL-3.0 UAD-ng data. Avalonia itself is MIT-licensed.

Package descriptions and risk ratings are guidance, not a warranty. Keep backups and understand the features you choose to disable.
