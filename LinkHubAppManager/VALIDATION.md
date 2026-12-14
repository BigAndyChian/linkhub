# LinkHub App Manager Validation Record

## Version 1.3.0

- Added automatic ADB network discovery to startup and **Refresh devices**.
- Reads ADB mDNS services for `_adb-tls-connect._tcp` and `_adb._tcp`, then attempts their advertised endpoints. This supports non-5555 wireless debugging connection ports when the service is advertised and authorized.
- Scans active local Ethernet and Wi-Fi IPv4 subnets for TCP port 5555 as a legacy fallback. The scanner is bounded to port 5555 and does not probe every port.
- Retained manual IP/hostname and port entry.
- Added localized discovery progress and connection results in Simplified Chinese and English.
- Updated the source guide and release version to 1.3.0.

The self-contained Windows x64 publish succeeded with .NET SDK 10.0.404. The ZIP contains 234 entries, including `LinkHubAppManager.exe`, ADB 37.0.1, `VERSION.txt`, and `SHA256SUMS.txt`; it excludes `Data/` and `Screenshots/`. No automated validation suite or real-device connection check was run for this release. Wireless debugging pairing and device-side mode changes remain outside this utility.

## Earlier validation evidence

### Version 1.2.0

- Added ADB `exec-out screencap -p` capture and saved the returned PNG without local image conversion.
- The default location is `Screenshots/`; users can select another folder. The folder choice is saved in `Data/settings.json`.
- The package script excludes `Data/` and `Screenshots/` to avoid distributing personal data.

### Version 1.1.0

- Standardized the product, executable, assembly, namespace, project, and package names as LinkHub App Manager / LinkHubAppManager.
- Added the LinknLink application icon and Simplified Chinese / English UI resources.
- Added system-language matching and immediate language switching.
- Earlier code checks covered network endpoint validation, command argument safety, APK size aggregation, APK label parsing, locale selection, and local notes. These historical checks do not validate the 1.3.0 network discovery feature.

### Version 1.0.0 device-read-only record

- A prior self-contained Windows x64 build included Android Platform Tools 37.0.1 and the .NET runtime.
- A prior USB read-only inspection listed 144 packages on Android user 0; package sizes were available for all 144, and APK labels were read for 118.
- No install, uninstall, root, TCP/IP mode switch, or partition write was performed during that inspection.
- A real network ADB connection was not available for that historical check. USB recognition requires a compatible Windows driver and device authorization.

These earlier records describe prior versions and are not evidence that this version has been tested against a physical Android device.
