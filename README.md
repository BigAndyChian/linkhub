# LinkHub Tools and Updates

Choose a Windows x64 tool below. Download the ZIP from its release page, extract the entire folder and launch the included executable. Both tools include the .NET runtime and ADB.

| Tool and documentation | Use it to | Release |
| --- | --- | --- |
| [LinkHub Updater](LinkHubUpdater/) | Discover LinkHub devices and update the LinkHub Android app from Cloudflare or a local APK. | [1.12.4](https://github.com/BigAndyChian/linkhub/releases/tag/linkhub-updater-v1.12.4) |
| [LinkHub App Manager](LinkHubAppManager/) | Browse, install and uninstall Android apps or capture screenshots over USB or network ADB. | [1.3.0](https://github.com/BigAndyChian/linkhub/releases/tag/linkhub-app-manager-v1.3.0) |

**Updater 1.12.4** brings a compact card-based interface with a segmented step indicator, content-fitted window height, and Figtree/DengXian typography. It verifies APK Signature Scheme v2/v3 signatures against the pinned LinkHub certificate and checks the transferred APK hash on the device for every update. Termux removal is unchecked by default, requires confirmation, and is confirmed by reading back the device package list; the port 5555 option is enabled by default and remembered on this PC.

## Build from source

Each directory contains its own project, SDK configuration, build script and Android platform tools. With PowerShell 7 and the .NET 10 SDK, run either command from the repository root.

```powershell
./LinkHubUpdater/build.ps1 -Test -Publish
./LinkHubAppManager/scripts/Publish.ps1 -OutputFolder 'dist/LinkHubAppManager-1.3.0-win-x64'
```

Each tool writes packages to its own `dist/` directory. See the project guides for usage and validation details.

## Android updates

[linkhub-manifest.json](linkhub-manifest.json) tracks tool versions, release tags, build commands and the Android APK download URL. LinkHub Updater downloads the APK directly from Cloudflare. The APK is hosted outside this repository.
