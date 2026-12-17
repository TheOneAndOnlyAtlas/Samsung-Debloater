# Universal Samsung Debloater v2.0

**By Atlas (dxpectra)**

Manage preinstalled apps on your Samsung Galaxy from a desktop app for Windows, macOS, and Linux. Scan your device, load a profile, and review each selected app before making changes. The app is designed for Galaxy phones and tablets running One UI 5.1–9.5. Available packages depend on your device, firmware, and carrier.

**ADB comes bundled with every desktop download.** Extract the full ZIP and launch the app. There’s no separate Platform-Tools download or PATH setup.

[Download Universal Samsung Debloater](https://github.com/TheOneAndOnlyAtlas/Samsung-Debloater/releases) · [Watch the video walkthrough](https://www.youtube.com/watch?v=ZkSdiOaD8xQ)

## Video walkthrough

[![How to Permanently Remove Bloatware on Any Samsung Phone](https://img.youtube.com/vi/ZkSdiOaD8xQ/maxresdefault.jpg)](https://www.youtube.com/watch?v=ZkSdiOaD8xQ)

Watch the full step-by-step guide on YouTube: [How to Permanently Remove Bloatware on Any Samsung Phone](https://www.youtube.com/watch?v=ZkSdiOaD8xQ)

## Choose your download

In the release’s **Assets** section, pick the ZIP that matches your computer and extract the entire archive.

| Platform | Build | How to launch |
| --- | --- | --- |
| Windows | **Windows-x64** for most Intel and AMD PCs. **Windows-ARM64** for Windows 11 on ARM. | Open `UniversalSamsungDebloater.exe`. |
| macOS | **macOS-Apple-Silicon** for M-series Macs. **macOS-Intel** for Intel Macs. | Open **Universal Samsung Debloater.app**. |
| Linux | **Linux-x64** for most Intel and AMD PCs. **Linux-ARM64** for ARM64 systems. | Run `./UniversalSamsungDebloater` from the extracted folder. |

The Windows ARM64 app uses Windows 11 emulation to run the included x64 ADB. The macOS builds are unsigned. If your Linux archive tool drops executable permissions, run `chmod +x UniversalSamsungDebloater platform-tools/adb` in the extracted folder.

## First run

1. On your Galaxy, open **Settings → About phone → Software information** and tap **Build number** seven times to reveal Developer options. Enable **USB debugging** in **Settings → Developer options**.
2. Connect the unlocked device with a data-capable USB cable and accept the **Allow USB debugging?** prompt.
3. In the app, click **Refresh devices**, select your Galaxy, and click **Scan device**.
4. Choose **Simple Debloat** and click **Load profile**. Review the selected apps and uncheck anything you use.
5. Keep **Disable (recommended)** selected and click **Apply selection**.

## Debloat profiles

| Profile | What it selects for review |
| --- | --- |
| **Simple Debloat** | Everyday clutter and optional apps such as Global Goals, Samsung Find, Bixby, Gaming Hub, Samsung News, Notes, Internet, TV Plus, YouTube Music, and Spotify. It also offers Wearable, Smart Switch, Meet, NotebookLM, and Wallet. Keep the apps you use for payments, transfers, wearable controls, or finding your device. |
| **Carrier Debloat** | Reviewed carrier apps, promotional installers, and onboarding packages. **Carrier review** also shows protected entries such as SIM and provisioning components. |
| **De-AI (Samsung + Google)** | Gemini, Bixby, and reviewed on-device AI components, including Google and Samsung AI Core. Some integrated AI features can remain in apps and firmware. |
| **Full De-Google** | Reviewed Google apps and services, including Play Store and Play services. This can affect app updates, sign-in, push notifications, and apps that depend on Google services. |
| **Full De-Samsung** | Reviewed Samsung apps and services, including Galaxy Store and Samsung Cloud. This can affect Galaxy Store updates and Samsung Cloud backups. |
| **Full Debloat (expert)** | Combines all five other profiles. Review the full selection before applying it. |

The app protects core packages such as the dialer, system fonts, keyboard, and System UI. **Restore selected** re-enables disabled apps and can reinstall removed preloads when their system copies remain available. **Undo last** reverses the most recent logged operation on the scanned device. The advanced **Uninstall for user 0** action can remove app data, so start with **Disable**.

## Troubleshooting

- **Load profile is greyed out.** Select an authorized Galaxy and finish **Scan device** first. Loading a profile requires the device’s package inventory.
- **The phone is missing or shows as unauthorized.** Unlock it, accept the USB debugging prompt, and refresh devices. Try a different data-capable cable or USB port if needed. Windows may require a Samsung USB driver, and some Linux systems need an Android udev rule.
- **The bundled ADB is missing.** Re-extract the whole ZIP and keep its files together. If you previously selected a custom executable, open **ADB settings** and click **Use bundled ADB**.

## Edit the package list or build from source

Download `Universal-Samsung-Debloater-Source-v2.0.zip` from the release and extract it. The package catalog is in `data/packages.json`. Preset rules are in `Services/ProfilePolicy.cs`, with carrier entries in `Services/CarrierProfile.cs`.

Install the .NET 10 SDK and PowerShell 7.4 or newer. Run the build from the extracted source folder to generate all six release ZIPs with bundled ADB.

```sh
pwsh -File build/Build-Release.ps1
```

The desktop app is licensed under GPL-3.0. The release includes ADB 36.0.1 and its license notices. [ADB upstream source and release](https://github.com/meator/android-tools-static/releases/tag/36.0.1)
