param([switch]$Publish, [switch]$Test)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Push-Location $PSScriptRoot
try {
    $exe = "$env:LOCALAPPDATA\LinkHubUpdater\dotnet\dotnet.exe"
    if (!(Test-Path $exe)) { $exe = (Get-Command dotnet.exe).Source }
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    function Invoke-SdkCommand {
        & $exe @args
        if ($LASTEXITCODE) { throw "dotnet failed ($LASTEXITCODE)" }
    }
    $project = Join-Path $PSScriptRoot "LinkHubUpdater.csproj"
    Invoke-SdkCommand build $project -c Release
    if ($Test) { Invoke-SdkCommand run --project (Join-Path $PSScriptRoot "tests/Checks.csproj") -c Release }
    if ($Publish) {
        $version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
        $name = "LinkHubUpdater-$version-win-x64"
        $stageRoot = "obj/stage/$([Guid]::NewGuid())"
        $stage = "$stageRoot/$name"
        $zip = "dist/$name.zip"
        if (Test-Path $zip) { throw "$zip already exists" }
        try {
            Invoke-SdkCommand publish $project --no-build -c Release -o $stage '-p:CopyOutputSymbolsToPublishDirectory=false'
            New-Item -ItemType Directory -Force dist | Out-Null
            [IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path $stage).Path, (Join-Path $PSScriptRoot $zip), [IO.Compression.CompressionLevel]::Optimal, $true)
            Get-FileHash $zip
        } finally {
            if (Test-Path $stageRoot) { Remove-Item -Recurse -Force $stageRoot -ErrorAction SilentlyContinue }
        }
    }
} finally { Pop-Location }
