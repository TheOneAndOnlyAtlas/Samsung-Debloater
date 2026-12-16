# Changelog

## v2.0 desktop redesign

- Introduced a light desktop layout with a fixed, scroll-free setup sidebar, clearer device status, and risk badges.
- Combined app names and package IDs into one column and added tabs for package details and activity.
- Moved the action selector, risk acknowledgement, and progress into the review bar.
- Kept the catalog and the six presets from the previous release.

## 3.3.0

- Merged the optional Samsung and Google presets into Simple Debloat and added Full De-Samsung.
- Made Full Debloat combine all five other profiles while preserving core package safeguards.
- Added all 87 supplied carrier IDs to the Carrier review view. Reviewed carrier apps are eligible for selection, and protected entries show why they are kept.
- Expanded De-AI to cover Gemini, on-device models, AI Core, and reviewed AI services. Deep AI changes require typed confirmation.

## 3.2.1

- Added Spotify, Galaxy Wearable, Samsung Smart Switch, Google Meet, Gemini Notebook (NotebookLM), Samsung Wallet, and Google Wallet to Simple Debloat.
- Added feature-impact notes for wallets, wearables, and transfers. The preset targets the app packages.

## 3.2.0 — 2026-12-16

- Renamed Safe Debloat to Simple Debloat and expanded it using a read-only scan of a One UI 9.0 Galaxy.
- Allowed exact reviewed apps to be disabled when Android classifies them as regular apps. Uninstall still requires a system copy.
- Added Google app matches including Gmail, Maps, and Photos, and added T-Mobile AppSelector to Carrier Debloat.
- Opened the selected apps for review after loading a preset and moved risk acknowledgement beside the apply controls.
- Re-enable disabled apps directly during restore and undo.

## 3.1.0 — 2026-12-15

- Replaced the broad category/risk profiles with seven focused practical profiles.
- Changed Safe Debloat to an explicit clutter allowlist including Samsung Global Goals, Samsung Free, Tips, promotional panels, trials, and bundled third-party preloads.
- Changed Full Debloat to a union of curated optional Samsung/Google apps, safe carrier clutter, and third-party preloads instead of every low/medium-risk package.
- Added a central core-protection policy that hard-blocks phone/telecom, fonts, keyboard, launcher, System UI, setup, radio/connectivity, security, accessibility, framework, and similar essential packages.
- Profiles now select enabled system-preload packages only, preventing a matching user-installed app from being swept into a preset.
- Restricted destructive changes and export to reviewed system preloads. Protected and reference entries remain available for repair if previously disabled or removed.
- Kept Full De-Google and De-AI as separate explicit profiles while preserving WebView, the default keyboard, phone dialer, setup, fonts, and Android framework components.
- Added profile descriptions and expanded automated safety assertions for every preset.

## 3.0.0 — 2026-12-14

- Renamed the product to **Universal Samsung Debloater — By: Atlas (dxpectra)**.
- Rebuilt the Windows-only PowerShell GUI as a native Avalonia desktop application.
- Added self-contained Windows x64/ARM64, macOS Intel/Apple Silicon, and Linux x64/ARM64 releases.
- Reworked ADB process execution around safe argument lists and asynchronous operations.
- Combined device property detection into one ADB call and parallelized read-only package inventory queries.
- Preserved the 1,401-package catalog, profiles, hard blocks, risk confirmations, snapshots, restore, undo, filters, and command export.
- Added platform-native file pickers, application-data storage, log opening, shell export, and headless self-tests.

## 2.0.0 — 2026-12-14

- Introduced the first package-aware GUI, catalog, profiles, snapshots, logs, restore, undo, and safety tiers.
