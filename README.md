# Universal Samsung Debloater v2.0

By Atlas (dxpectra)

A cross-platform desktop app for reviewing and disabling optional apps on Samsung Galaxy devices through Android Debug Bridge. The app runs on Windows, macOS, and Linux and works without root.

[Build and setup guide](desktop/README.md) · [GitHub Releases](https://github.com/TheOneAndOnlyAtlas/Samsung-Debloater/releases) · [Original Windows batch script](LEGACY.md)

![Universal Samsung Debloater desktop preview with a sample device](docs/desktop-preview.png)

## Quick start

1. Install [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) and enable USB debugging on your Galaxy.
2. Open the desktop app, refresh devices, and scan your Galaxy. Use **ADB settings** to choose the executable if the app does not find it automatically.
3. Load **Simple Debloat** and review the selected packages. Start with **Disable** to preserve app data and keep the option to restore.

The app also includes Carrier Debloat, De-AI, Full De-Google, Full De-Samsung, and Full Debloat. Expert profiles can interrupt Google Play, cloud backups, and other features. Read the [profile notes](desktop/README.md#profile-notes) before applying them.

## Build from source

With the .NET 10 SDK installed, run these commands from the repository root.

```sh
cd desktop
dotnet restore
dotnet build -c Release
dotnet run -c Release -- --self-test
```

The [desktop build guide](desktop/README.md#build-from-source) covers publishing the self-contained app. Desktop source, the GPL-3.0 license, and third-party notices are in [desktop/](desktop/). The original batch files remain at the repository root.
