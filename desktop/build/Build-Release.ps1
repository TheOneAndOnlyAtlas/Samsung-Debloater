[CmdletBinding()]
param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\artifacts\release'),
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$projectFile = Join-Path $projectRoot 'UniversalSamsungDebloater.csproj'
$artifactsRoot = Join-Path $projectRoot 'artifacts'
$publishRoot = Join-Path $artifactsRoot 'publish'
$stagingRoot = Join-Path $artifactsRoot 'staging'
$releaseRoot = [IO.Path]::GetFullPath($OutputDirectory)
$project = [xml](Get-Content -LiteralPath $projectFile -Raw)
$projectVersion = [version]$project.SelectSingleNode('/Project/PropertyGroup/Version').InnerText
$version = if ($projectVersion.Build -eq 0) { $projectVersion.ToString(2) } else { $projectVersion.ToString(3) }

function Assert-ProjectChildPath([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $projectRoot.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to delete a path outside the project: $resolved"
    }
}

function Reset-Directory([string]$Path) {
    Assert-ProjectChildPath $Path
    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
    New-Item -ItemType Directory -Path $Path -Force | Out-Null
}

function Copy-ReleaseDocumentation([string]$Destination) {
    foreach ($name in @('README.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md')) {
        Copy-Item -LiteralPath (Join-Path $projectRoot $name) -Destination (Join-Path $Destination $name)
    }
    $licenseDestination = Join-Path $Destination 'licenses'
    New-Item -ItemType Directory -Path $licenseDestination -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $projectRoot 'licenses\itxjobe-MIT.txt') -Destination $licenseDestination
}

function New-PortableZip([string]$SourceDirectory, [string]$DestinationZip, [string[]]$ExecutableEntries) {
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (Test-Path -LiteralPath $DestinationZip) {
        Remove-Item -LiteralPath $DestinationZip -Force
    }

    $sourceRoot = [IO.Path]::GetFullPath($SourceDirectory).TrimEnd([IO.Path]::DirectorySeparatorChar)
    $archiveStream = [IO.File]::Open($DestinationZip, [IO.FileMode]::CreateNew)
    try {
        $archive = [IO.Compression.ZipArchive]::new($archiveStream, [IO.Compression.ZipArchiveMode]::Create, $false)
        try {
            foreach ($file in Get-ChildItem -LiteralPath $sourceRoot -File -Recurse | Sort-Object FullName) {
                $entryName = $file.FullName.Substring($sourceRoot.Length).TrimStart('\', '/').Replace('\', '/')
                $entry = $archive.CreateEntry($entryName, [IO.Compression.CompressionLevel]::Optimal)
                # Unix regular file plus 0755 or 0644. Windows ignores these attributes.
                $entry.ExternalAttributes = if ($ExecutableEntries -contains $entryName) { -2115174400 } else { -2119958528 }
                $input = $file.OpenRead()
                $output = $entry.Open()
                try { $input.CopyTo($output) } finally { $output.Dispose(); $input.Dispose() }
            }
        }
        finally { $archive.Dispose() }
    }
    finally { $archiveStream.Dispose() }
}

$targets = @(
    [pscustomobject]@{ Rid = 'win-x64';     Archive = "Universal-Samsung-Debloater-Windows-x64-v$version.zip"; Executable = 'UniversalSamsungDebloater.exe'; Mac = $false },
    [pscustomobject]@{ Rid = 'win-arm64';   Archive = "Universal-Samsung-Debloater-Windows-ARM64-v$version.zip"; Executable = 'UniversalSamsungDebloater.exe'; Mac = $false },
    [pscustomobject]@{ Rid = 'osx-x64';     Archive = "Universal-Samsung-Debloater-macOS-Intel-v$version.zip"; Executable = 'UniversalSamsungDebloater'; Mac = $true },
    [pscustomobject]@{ Rid = 'osx-arm64';   Archive = "Universal-Samsung-Debloater-macOS-Apple-Silicon-v$version.zip"; Executable = 'UniversalSamsungDebloater'; Mac = $true },
    [pscustomobject]@{ Rid = 'linux-x64';   Archive = "Universal-Samsung-Debloater-Linux-x64-v$version.zip"; Executable = 'UniversalSamsungDebloater'; Mac = $false },
    [pscustomobject]@{ Rid = 'linux-arm64'; Archive = "Universal-Samsung-Debloater-Linux-ARM64-v$version.zip"; Executable = 'UniversalSamsungDebloater'; Mac = $false }
)

Reset-Directory $publishRoot
Reset-Directory $stagingRoot
if ($releaseRoot.StartsWith(($projectRoot.TrimEnd('\') + '\'), [StringComparison]::OrdinalIgnoreCase)) {
    Reset-Directory $releaseRoot
} else {
    New-Item -ItemType Directory -Path $releaseRoot -Force | Out-Null
}

if (-not $NoRestore) {
    & dotnet restore $projectFile
    if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }
}

foreach ($target in $targets) {
    Write-Host "Publishing $($target.Rid)..."
    $publishDirectory = Join-Path $publishRoot $target.Rid
    & dotnet publish $projectFile -c Release -r $target.Rid --self-contained true --no-restore -o $publishDirectory
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $($target.Rid) with exit code $LASTEXITCODE" }

    $stage = Join-Path $stagingRoot $target.Rid
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    $executableEntries = @()

    if ($target.Mac) {
        $appRoot = Join-Path $stage 'Universal Samsung Debloater.app'
        $contents = Join-Path $appRoot 'Contents'
        $macOs = Join-Path $contents 'MacOS'
        $resources = Join-Path $contents 'Resources'
        New-Item -ItemType Directory -Path $macOs, (Join-Path $resources 'data'), (Join-Path $resources 'licenses') -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $publishDirectory $target.Executable) -Destination $macOs
        Copy-Item -LiteralPath (Join-Path $projectRoot 'data\packages.json') -Destination (Join-Path $resources 'data')
        Copy-Item -LiteralPath (Join-Path $projectRoot 'licenses\itxjobe-MIT.txt') -Destination (Join-Path $resources 'licenses')
        foreach ($name in @('README.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md')) {
            Copy-Item -LiteralPath (Join-Path $projectRoot $name) -Destination $resources
        }
        $plist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleDisplayName</key><string>Universal Samsung Debloater</string>
  <key>CFBundleExecutable</key><string>UniversalSamsungDebloater</string>
  <key>CFBundleIdentifier</key><string>com.dxpectra.universalsamsungdebloater</string>
  <key>CFBundleName</key><string>Universal Samsung Debloater</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>LSMinimumSystemVersion</key><string>12.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
"@
        [IO.File]::WriteAllText((Join-Path $contents 'Info.plist'), $plist, [Text.UTF8Encoding]::new($false))
        Copy-ReleaseDocumentation $stage
        $executableEntries = @('Universal Samsung Debloater.app/Contents/MacOS/UniversalSamsungDebloater')
    }
    else {
        Copy-Item -Path (Join-Path $publishDirectory '*') -Destination $stage -Recurse -Force
        $executableEntries = @($target.Executable)
    }

    New-PortableZip $stage (Join-Path $releaseRoot $target.Archive) $executableEntries
}

$sourceStage = Join-Path $stagingRoot 'source\Universal-Samsung-Debloater'
New-Item -ItemType Directory -Path $sourceStage -Force | Out-Null
foreach ($name in @('Converters', 'Models', 'Services', 'ViewModels', 'build', 'data', 'licenses')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot $name) -Destination $sourceStage -Recurse -Force
}
foreach ($name in @(
    'App.axaml', 'App.axaml.cs', 'CHANGELOG.md', 'ConfirmDialog.axaml', 'ConfirmDialog.axaml.cs',
    'LICENSE', 'MainWindow.axaml', 'MainWindow.axaml.cs', 'NuGet.Config', 'Program.cs', 'README.md',
    'THIRD-PARTY-NOTICES.md', 'UniversalSamsungDebloater.csproj')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot $name) -Destination $sourceStage
}
New-PortableZip (Split-Path -Parent $sourceStage) (Join-Path $releaseRoot "Universal-Samsung-Debloater-Source-v$version.zip") @()

$hashLines = foreach ($archive in Get-ChildItem -LiteralPath $releaseRoot -Filter '*.zip' -File | Sort-Object Name) {
    $hash = (Get-FileHash -LiteralPath $archive.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($archive.Name)"
}
[IO.File]::WriteAllLines((Join-Path $releaseRoot 'SHA256SUMS.txt'), $hashLines, [Text.UTF8Encoding]::new($false))
Write-Host "Release archives created in $releaseRoot"
