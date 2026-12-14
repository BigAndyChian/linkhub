# LinkHub Tools and Updates

This private repository manages LinkHub tools and version information. LinkHub Updater is maintained at the repository root. LinkHub App Manager has its own top-level project directory and release version stream.

See [`linkhub-manifest.json`](linkhub-manifest.json) for version records. The Android APK remains publicly distributed through Cloudflare. This repository records its version and download URL but does not store the APK. LinkHub Updater still downloads the Android APK directly from Cloudflare; the manifest does not change client behavior.

## LinkHub Updater

A Windows x64 tool for updating the LinkHub Android app. Target package: `com.linknlink.app.device.isg`. It updates the app for Android user 0 and can update up to three devices at once.

## Using version 1.9.0

1. Extract the complete ZIP to a writable folder and run `LinkHubUpdater.exe`. On startup, the app checks the cloud APK and discovers ADB devices, mDNS wireless debugging services, and devices on LAN port 5555. You can also connect manually.
2. Enable Wireless debugging on the device. Discovery retries automatically; click **Rescan** on step 2 to search again. For a manual connection, enter the device IP address and connection port in their separate fields. The pairing port is different from the connection port. You can manually connect multiple devices.
3. For an offline update, click **Install local APK** and choose a trusted file. The app keeps the original file until updates finish. Selecting a local APK cancels the current online download; startup still attempts to check the server.
4. Confirm each device model, address, and version. A single eligible device is selected automatically; click **Select all** to select multiple devices. Clear **Switch to TCP debugging on port 5555 after updating** if you do not want to enable that option. Whether it persists after reboot depends on device firmware.
5. Keep **Clean install** unchecked for a normal update that preserves app data. Selecting it permanently deletes local LinkHub data after a separate confirmation for each device. Only newer versions on verified single-user devices with a non-system LinkHub installation are eligible. The tool verifies the transferred APK with SHA-256 and stages it before confirmation. Declining skips that device. If installation fails after removal, use an independent installer such as LinkHub App Manager to reinstall the APK. The updater needs an installed copy to detect a device.
6. Click **Update** and wait for version verification to finish. The app sends the APK to a temporary device folder through ADB file sync, then installs it in an Android package session and removes the temporary file. The device needs enough free space to stage the APK. Failed updates keep the actual transfer progress instead of jumping to 100%.
7. Logs are written to `log/LinkHubUpdater.log`. Each log file is limited to 10 MB, with newer entries retained. Extract the ZIP to a writable folder.

Click **Setup guide** to view the device setup screenshots in a window with **Previous**, **Next**, and **Done** controls.

## Build and isolated checks

Run these commands from the project root in Windows PowerShell 7. The build script prefers the SDK under `%LOCALAPPDATA%\LinkHubUpdater\dotnet`, then searches `PATH`. The supported SDK version is specified in `global.json`.

```powershell
./build.ps1 -Test
./build.ps1 -Test -Publish
```

The publish script stages files under `obj/stage` and creates a self-contained ZIP in `dist`. It stops if a ZIP with the same version already exists, preserving the existing package. Tests use mock ADB responses and temporary APKs. The layout checks render off-screen windows with startup discovery and downloads detached. Preview images are saved under `obj/preview`.

## Version history and validation limits

- **v1.2.0** established the source baseline; the original ZIP is retained in `dist`.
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

## LinkHub App Manager

A portable Windows x64 utility for managing Android apps over USB and network ADB. Its source is in [`LinkHubAppManager/`](LinkHubAppManager/), and it is released independently from LinkHub Updater.

On startup and when you click **Refresh devices**, App Manager checks current ADB devices, connects to endpoints advertised through ADB mDNS (`_adb-tls-connect._tcp` and `_adb._tcp`), and scans local IPv4 subnets on TCP port 5555 for legacy wireless ADB. ADB mDNS can reveal a wireless debugging connection port other than 5555. The subnet scan is limited to port 5555; it does not probe all ports. Manual IP/hostname and port fields remain available. Android Wireless debugging may require pairing and authorization in device settings; App Manager does not pair devices or change debugging settings.

The current App Manager release is 1.3.0. Its tag and release title use the `linkhub-app-manager-` prefix so they do not collide with LinkHub Updater versions. See the [App Manager README](LinkHubAppManager/README.md) for usage and source build instructions.

SHA-256 detects changes to the APK after it has been loaded. The tool does not include a vendor-signing-certificate allowlist. Device identification relies on the installed package, model, and serial number when available. If a serial number is unavailable, the tool cannot rule out a device swap with another unit of the same model. Real-device installation, reboot, and cross-model compatibility checks have not been completed.
