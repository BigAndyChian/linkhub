# LinkHub App Manager

LinkHub App Manager is a portable Windows 10/11 x64 utility for managing Android apps over USB or ADB over Wi-Fi. The release ZIP includes the .NET 10 runtime, Android Platform Tools, and required dependencies.

## Download and run

Download the latest **LinkHub App Manager** ZIP from the repository's Releases page, extract the complete folder to a writable location, and run `LinkHubAppManager.exe`. No .NET, Java, or Android Studio installation is required.

## Device connections

- **USB:** Enable USB debugging, connect a data cable, approve this computer on the device, then click **Refresh devices**. USB recognition depends on a compatible Windows device driver.
- **Automatic network discovery:** **Refresh devices** and startup check existing ADB devices, query ADB mDNS for advertised `_adb-tls-connect._tcp` and `_adb._tcp` endpoints, and probe TCP port `5555` on the local IPv4 subnets. This can discover an advertised wireless-debugging connection port even when it is not 5555.
- **Manual network connection:** Enter the device IP address or hostname and port in the separate fields, then click **Connect**. This is useful for a non-standard port that is not advertised through mDNS.

The subnet scan is limited to port 5555; it does not scan every port. The device and computer must be on a reachable network. Android Wireless debugging may require one-time pairing and authorization in Android settings. This utility discovers and connects to ADB endpoints; it does not pair devices or change their USB/TCP debugging settings.

## App management

- Reads installed packages for Android user 0 and displays package name, app label, purpose, type, uninstall method, and the combined size of base/split APK files.
- Search, filter, and sort the app list. APK labels are read from the device when supported and can be disabled to speed up the initial list load.
- Installs one selected APK with `adb install -r`. Same-signature updates preserve app data; Android can reject signature mismatches or downgrades.
- Uninstalls ordinary apps with ADB. For system apps, the app can request uninstall for user 0; this does not remove the APK from the system partition and may affect dependent system features.
- Saves optional local app names and purpose notes.
- Captures the selected device screen as a PNG without converting the image locally.

## Data and privacy

Portable data is stored beside the application in `Data/`; when that folder is not writable, the app falls back to `%LOCALAPPDATA%\LinkHubAppManager`. Screenshots are saved to `Screenshots/` by default and can use a different folder. The release ZIP excludes personal app notes, device caches, screenshots, and operation logs.

ADB creates its standard debugging key in the current Windows user profile. Approve the key on the Android device; do not share the private key with other computers.

## Build from source

The source requires the .NET 10 SDK. No additional NuGet packages are used.

```powershell
.\scripts\Publish.ps1
# Build to a versioned output directory:
.\scripts\Publish.ps1 -OutputFolder 'dist\LinkHubAppManager-1.3.0-win-x64'
# Refresh the bundled Android Platform Tools explicitly:
.\scripts\Publish.ps1 -RefreshAdb
```

If the bundled ADB is missing, the publish script downloads the official Android Platform Tools. The output includes a self-contained folder, a ZIP, `VERSION.txt`, and `SHA256SUMS.txt`.

A read-only diagnostic command is also available:

```powershell
.\LinkHubAppManager.exe --diagnose 'C:\Temp\linkhub-diagnostics.json'
```

The diagnostic file can include device serials and package paths. Review it before sharing.

## References

- [Android Debug Bridge](https://developer.android.com/tools/adb)
- [Android Platform Tools](https://developer.android.com/tools/releases/platform-tools)
- [.NET deployment](https://learn.microsoft.com/dotnet/core/deploying/)
