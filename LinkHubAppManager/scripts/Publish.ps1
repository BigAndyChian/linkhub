param([string]$DotnetPath = 'dotnet', [switch]$RefreshAdb, [string]$OutputFolder = 'dist\LinkHubAppManager-win-x64')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$toolsRoot = Join-Path $projectRoot 'tools'
$adbRoot = Join-Path $toolsRoot 'platform-tools'
if ([IO.Path]::IsPathRooted($OutputFolder)) { throw 'OutputFolder must stay inside the project directory.' }
$resolvedProjectRoot = [IO.Path]::GetFullPath($projectRoot).TrimEnd('\')
$publishRoot = [IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot $OutputFolder))
if (!$publishRoot.StartsWith($resolvedProjectRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'OutputFolder must stay inside the project directory.' }
$packageFolderName = Split-Path -Leaf $publishRoot
if ($RefreshAdb -or !(Test-Path -LiteralPath (Join-Path $adbRoot 'adb.exe'))) {
    New-Item -ItemType Directory -Path $toolsRoot -Force | Out-Null
    $download = Join-Path $toolsRoot 'platform-tools-windows.zip'
    Invoke-WebRequest -Uri 'https://dl.google.com/android/repository/platform-tools-latest-windows.zip' -OutFile $download
    Expand-Archive -LiteralPath $download -DestinationPath $toolsRoot -Force
}
Push-Location $projectRoot
try {
    & $DotnetPath publish 'src\LinkHubAppManager\LinkHubAppManager.csproj' -c Release -r win-x64 --self-contained true -o $publishRoot -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
    # Only retain English (neutral runtime resources) and simplified Chinese.
    $resolvedPublish = (Resolve-Path -LiteralPath $publishRoot).Path.TrimEnd('\')
    Get-ChildItem -LiteralPath $publishRoot -Directory | Where-Object { $_.Name -notin @('en','en-US','zh-Hans','zh-CN','tools','licenses','Data') } | ForEach-Object {
        if (@(Get-ChildItem -LiteralPath $_.FullName -Filter '*.resources.dll' -Recurse -File).Count -gt 0) {
            $resolvedLanguage = (Resolve-Path -LiteralPath $_.FullName).Path
            if (!$resolvedLanguage.StartsWith($resolvedPublish + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected language directory outside publish folder.' }
            Remove-Item -LiteralPath $resolvedLanguage -Recurse -Force
        }
    }
    Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $publishRoot -Force
    Copy-Item -LiteralPath (Join-Path $projectRoot 'THIRD-PARTY-NOTICES.md') -Destination $publishRoot -Force
    if (Test-Path -LiteralPath (Join-Path $projectRoot 'licenses')) { Copy-Item -LiteralPath (Join-Path $projectRoot 'licenses') -Destination $publishRoot -Recurse -Force }
    $adbVersion = & (Join-Path $publishRoot 'tools\platform-tools\adb.exe') version | Select-Object -First 2
    $sdkVersion = & $DotnetPath --version
    @("LinkHub App Manager 1.3.0", "Target: Windows x64 / self-contained .NET 10", "UI languages: system (default), zh-CN, en", "SDK: $sdkVersion", "Published: $(Get-Date -Format 'yyyy-MM-ddTHH:mm:ssK')", $adbVersion) | Set-Content -LiteralPath (Join-Path $publishRoot 'VERSION.txt') -Encoding UTF8
    $hashes = Get-ChildItem -LiteralPath $publishRoot -Recurse -File | Where-Object { $_.Name -ne 'SHA256SUMS.txt' -and $_.FullName -notlike '*\Data\*' -and $_.FullName -notlike '*\Screenshots\*' } | ForEach-Object { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $_.FullName.Substring($publishRoot.Length + 1).Replace('\', '/') }
    $hashes | Set-Content -LiteralPath (Join-Path $publishRoot 'SHA256SUMS.txt') -Encoding UTF8
    # Build an explicit file list; never include portable notes, device caches or operation logs.
    $zip = Join-Path (Split-Path -Parent $publishRoot) ($packageFolderName + '.zip')
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $stream = [IO.File]::Open($zip, [IO.FileMode]::Create)
    try {
        $archive = New-Object IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            Get-ChildItem -LiteralPath $publishRoot -Recurse -File | Where-Object { $_.FullName -notlike '*\Data\*' -and $_.FullName -notlike '*\Screenshots\*' } | ForEach-Object {
                $relative = $packageFolderName + '/' + $_.FullName.Substring($publishRoot.Length + 1).Replace('\', '/')
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $relative, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
            }
        } finally { $archive.Dispose() }
    } finally { $stream.Dispose() }
    Write-Host "Portable folder: $publishRoot"
    Write-Host "Portable ZIP: $zip"
} finally { Pop-Location }
