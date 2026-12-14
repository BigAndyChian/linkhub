# Third-party components

## Android SDK Platform Tools (ADB)

Source and download: https://developer.android.com/tools/releases/platform-tools

Only adb.exe, its required DLLs, source.properties and NOTICE.txt are included in the portable application. See `tools/platform-tools/NOTICE.txt` for copyright and license notices.

## Microsoft .NET 10 runtime / Windows Desktop runtime

Self-contained Microsoft .NET binaries are produced by the .NET SDK publish pipeline. Source: https://github.com/dotnet/runtime and https://github.com/dotnet/winforms

See `licenses/dotnet/` for Microsoft .NET license and third-party notices supplied with the SDK used to build this release. No SDK is required on the end user's machine.

## Application code

This project uses the .NET base class libraries and Windows Forms. APK manifest/resource decoding is implemented in C# with reference to AOSP ResourceTypes.h; no external APK parser executable, Java runtime or Android companion app is required.
