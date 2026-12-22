# LinkHub Updater

A Windows x64 tool for updating the LinkHub Android app. Target package: `com.linknlink.app.device.isg`. It updates the app for Android user 0 and can update up to three devices at once.

## Using version 1.13.0

1. Extract the complete ZIP to a writable folder and run `LinkHubUpdater.exe`. On startup, the app checks the cloud APK and discovers ADB devices, mDNS wireless debugging services, and devices on LAN port 5555. You can also connect manually.
2. Enable Wireless debugging on the device. Discovery retries automatically; click **Rescan** on step 2 to search again. For a manual connection, enter the device IP address and connection port in their separate fields. The pairing port is different from the connection port. You can manually connect multiple devices.
3. For an offline update, click **Install local APK** and choose a trusted file. The app keeps the original file until updates finish. Selecting a local APK cancels the current online download; startup still attempts to check the server.
4. Confirm each device model, address, and version. A single eligible device is selected automatically; click **Select all** to select multiple devices. **Switch to TCP debugging on port 5555 after updating** is enabled by default and the choice is remembered on this PC; clear it if you do not want to enable that option. Whether the port stays open after reboot depends on device firmware.
5. Keep **Clean install** unchecked for a normal update that preserves app data. Selecting it permanently deletes local LinkHub data after a separate confirmation for each device. Only newer versions on verified single-user devices with a non-system LinkHub installation are eligible. The tool verifies the APK signature and the transferred file with SHA-256 on the device, and stages it before confirmation. Declining skips that device. If installation fails after removal, use an independent APK installer (for example `adb install`) to reinstall the APK. The updater needs an installed copy to detect a device.
6. If the updater finds `com.termux` for Android user 0, step 2 shows a **Remove Termux** column. It matches any version of the main app. The box is unchecked by default; tick it on each device where you want Termux removed, and confirm the warning dialog before updating. **Back up Termux data before proceeding, or leave the box clear to keep it.** This choice is independent of Clean install. Only selected devices with a verified LinkHub update proceed to Termux removal. The updater reports a warning if it cannot verify removal.
7. Click **Update** and wait for version verification to finish. The app sends the APK to a temporary device folder through ADB file sync, then installs it in an Android package session and removes the temporary file. The device needs enough free space to stage the APK. Failed updates keep the actual transfer progress instead of jumping to 100%.
8. Logs are written to `log/LinkHubUpdater.log`. Each log file is limited to 10 MB, with newer entries retained. Extract the ZIP to a writable folder.

Click **Setup guide** to view the device setup screenshots in a window with **Previous**, **Next**, and **Done** controls.

## Build and isolated checks

Run these commands from the repository root in PowerShell 7. The build script prefers the SDK under `%LOCALAPPDATA%\LinkHubUpdater\dotnet`, then searches `PATH`. The supported SDK version is specified in `global.json`.

```powershell
./build.ps1 -Test
./build.ps1 -Test -Publish
```

The publish script stages files under `obj/stage` and creates a self-contained ZIP in `dist`. It stops if a ZIP with the same version already exists, preserving the existing package. Tests use mock ADB responses and temporary APKs. The layout checks render off-screen windows with startup discovery and downloads detached. Preview images are saved under `obj/preview`.

## Version history and validation limits
- **v1.2.0** established the source baseline.
- **v1.3.0** added pairing, logging, and pre-install APK and device revalidation. A PowerShell quoting fix for standalone publishing followed in commit `54a1a72`.
- **v1.4.0** added local APKs, manual connections, and Chinese and English interfaces. The original setup guide images were unchanged.
- **v1.5.0** added parallel APK downloads, resumable transfers, and range retries while retaining ETag and SHA-256 checks.
- **v1.6.0** refreshed the setup guide and buttons, added automatic 10 MB log rotation, and switched APK transfers to ADB file sync.
- **v1.6.1** restored automatic discovery and timed retries while keeping manual connections and separate IP and port fields; wireless pairing is not shown.
- **v1.6.2** accepted Android package-session responses in the `Success: streamed ... bytes` format, avoiding false failures after a complete transfer.
- **v1.6.3** displayed actual ADB file-sync progress and retained the completed transfer amount when an update failed.
- **v1.7.0** added system-language matching, manual language selection, and translations for English, Spanish, French, German, Italian, Czech, Hungarian, Japanese, Korean, Traditional Chinese, and Simplified Chinese.
- **v1.8.0** introduced a Windows 11-inspired light interface and reorganized the update steps, device list, status, and main actions.
- **v1.8.1** fixed a startup crash caused by initializing a transparent progress-bar background in the wrong order.
- **v1.8.2** highlighted setup-guide tap targets with blue frames and added tap-count instructions in all supported languages.
- **v1.8.3** coalesces frequent parallel-download progress notifications and avoids unnecessary layout and redraw work, reducing interface flicker without limiting download concurrency.
- **v1.8.4** batches layout changes, buffers device table rendering, and uses antialiased buttons. Minimum window dimensions account for display scaling and translated labels. Small screens can scroll.
- **v1.9.0** adds optional clean installation with per-device confirmation and a device-side SHA-256 check. Regular updates remain the default.

- **v1.10.0** adds per-device Termux detection and optional removal after LinkHub version verification.
- **v1.11.0** adds APK Signature Scheme v2/v3 verification with a pinned signer certificate fingerprint, verifies the transferred APK with SHA-256 on the device for every update, remembers the port 5555 option (enabled by default), disables Termux removal by default with an explicit confirmation, adds global crash logging, and cleans up publish staging directories.
- **v1.12.0 / v1.12.1** redesign the interface with card-based pages, a segmented step indicator, clearer action hierarchy and vertically balanced content; fix spinner icon clipping, the language dropdown popup and the status strip spacing; use Figtree for Latin text (bundled under SIL OFL 1.1, see `Assets/Fonts/OFL.txt`) and DengXian (等线) for Chinese with system font fallbacks (Microsoft YaHei UI, Microsoft JhengHei UI, Yu Gothic UI, Malgun Gothic); validate Clean install eligibility before transferring the APK.
- **v1.12.2** reports the specific Clean install preflight reason (missing serial, multiple Android users, or system-preinstalled LinkHub) and reminds users that normal updates and Termux removal do not require Clean install; reads `ro.boot.serialno` when `ro.serialno` is unavailable.
- **v1.12.3** raises timeouts for long-running device operations: `pm install-write` (12 s → 600 s), `sha256sum` (→ 300 s), `pm install-commit` (→ 300 s), `am start` and `tcpip` (→ 30 s).
- **v1.12.4** compacts the window (880 px minimum width, content-fitted height, tighter spacing); removes Termux before launching the updated app; always reads back the package list after a Termux uninstall attempt (including after a timeout or error) and reconnects ADB before confirming the result.
- **v1.12.5** moves the LinkHub Updater project to the repository root and removes the separate LinkHub App Manager project.
- **v1.13.0** redesigns the interface in the dark “Nocturnal Screening Room” style: a custom dark title bar with a 920×620 compact shell, 56/44 welcome workspace, three-step rail, restyled dark option rows, panels and device table (mono headers, copper selection bar, per-row status icons), breathing progress bars, a four-stage upgrade sub-rail, a divided results summary strip, and borderless dark dialogs replacing the stock Windows message boxes. Adds JetBrains Mono (bundled under SIL OFL 1.1, see `Assets/Fonts/OFL-JetBrainsMono.txt`) for labels, versions, endpoints and numerals while keeping Figtree and DengXian; failed downloads retain their actual progress in Signal Red. All update, Termux removal, clean install, signature and SHA-256 verification behavior and all 11 languages are preserved.

The updater verifies the APK Signature Scheme v2/v3 signature and requires the signer certificate SHA-256 fingerprint to match the pinned LinkHub certificate (`4804D0E1EAAA845204DEB96AF81C3864F0F5C5EFD52F0DCB4FBD605E15C88531`). SHA-256 detects changes to the APK after it has been loaded, and the device-side SHA-256 check verifies the transferred file again before every installation, including normal updates. Device identification relies on the installed package, model, and serial number when available. If a serial number is unavailable, the tool cannot rule out a device swap with another unit of the same model. Real-device installation, reboot, and cross-model compatibility checks have not been completed.
