# Windows PowerShell 5.1. Run from any working directory.
[CmdletBinding()]
param([switch]$VerifyLayout)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = [IO.Path]::GetFullPath($PSScriptRoot)
function Assert-ProjectPath([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    if (-not $resolved.StartsWith($root.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Path outside project: $resolved" }
}
$utf8 = New-Object System.Text.UTF8Encoding($false)
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Require-File([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Missing file: $Path" }
}
function Read-Version([string]$Text, [string]$Pattern, [string]$Name) {
    $m = [regex]::Match($Text, $Pattern)
    if (-not $m.Success) { throw "Cannot read $Name version." }
    return $m.Groups[1].Value
}
function Write-Utf8([string]$Path, [string]$Text) {
    [IO.File]::WriteAllText($Path, $Text, $utf8)
}
function New-Zip([string]$Folder, [string]$Destination) {
    [IO.Compression.ZipFile]::CreateFromDirectory($Folder, $Destination, [IO.Compression.CompressionLevel]::Optimal, $false)
}
function Check-Zip([string]$Path, [string[]]$Required) {
    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        foreach ($entry in $Required) {
            $found = @($archive.Entries | Where-Object { $_.FullName.Replace('\','/') -eq $entry })
            if ($found.Count -ne 1 -or $found[0].Length -le 0) { throw "Missing or empty ZIP entry: $entry" }
        }
    } finally { $archive.Dispose() }
}
function Invoke-SelfTest([string]$Exe, [string]$Mode) {
    Write-Host "Running $Mode ..."
    $process = Start-Process -FilePath $Exe -ArgumentList $Mode -WorkingDirectory (Split-Path -Parent $Exe) -WindowStyle Hidden -PassThru
    try {
        if (-not $process.WaitForExit(180000)) {
            $process.Kill(); $process.WaitForExit(); throw "Self-test timed out: $Mode"
        }
        if ($process.ExitCode -ne 0) { throw "Self-test failed: $Mode (exit $($process.ExitCode))" }
    } finally { $process.Dispose() }
}

# Check all version declarations before compiling; never use a stale EXE.
$versionFile = Join-Path $root 'src/UpdateService.cs'
Require-File $versionFile
$code = Get-Content -LiteralPath $versionFile -Raw
$version = Read-Version $code 'CurrentVersion\s*=\s*"(\d+\.\d+\.\d+)"' 'CurrentVersion'
$assemblyVersion = "$version.0"
foreach ($attribute in @('AssemblyVersion','AssemblyFileVersion','AssemblyInformationalVersion')) {
    $value = Read-Version $code ($attribute + '\("([^"]+)"\)') $attribute
    $expected = if ($attribute -eq 'AssemblyInformationalVersion') { $version } else { $assemblyVersion }
    if ($value -ne $expected) { throw "$attribute must be $expected (found $value)." }
}
[xml]$appManifest = Get-Content -LiteralPath (Join-Path $root 'src/app.manifest') -Raw
$identity = $appManifest.SelectSingleNode("/*[local-name()='assembly']/*[local-name()='assemblyIdentity']")
if ($null -eq $identity -or $identity.GetAttribute('version') -ne $assemblyVersion) { throw 'app.manifest version mismatch.' }
$template = Get-Content -LiteralPath (Join-Path $root 'latest.json') -Raw | ConvertFrom-Json
if ($template.version -ne $version) { throw 'Source latest.json version mismatch.' }

$out = Join-Path $root ('release-v' + $version)
if (Test-Path -LiteralPath $out) { throw "Release directory already exists: $out. Move or remove it before rebuilding." }
$stage = Join-Path $root ('.release-stage-' + [Guid]::NewGuid().ToString('N'))
$source = Join-Path $stage 'source'
$portable = Join-Path $stage 'portable'
$upload = Join-Path $stage 'upload'
$sourceName = "CursorAura-v$version-source.zip"
$portableName = "CursorAura-v$version-portable.zip"
$sourceUrl = "https://github.com/bryobryo/CursorAura/releases/download/v$version/$sourceName"
foreach ($path in @($out,$stage,$source,$portable,$upload)) { Assert-ProjectPath $path }

try {
    foreach ($dir in @($source,$portable,$upload)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    # Explicit project inputs: exclude local binaries, backups, configs in AppData,
    # previous releases, .git, IDE files and Python bytecode.
    $required = @('build.ps1','Prepare-Release.ps1','Build-Release.cmd','Build-and-Run.cmd','Restore-Cursor.cmd','CursorAura.exe.config','latest.json','README.md','LICENSE','NOTICE')
    foreach ($name in $required) {
        $p = Join-Path $root $name; Require-File $p
        Copy-Item -LiteralPath $p -Destination $source
    }
    foreach ($item in (Get-ChildItem -LiteralPath $root -File -Force)) {
        if ($item.Name -match '^Verify-.*\.ps1$|^\.gitignore$|^(LICENSE|COPYING|NOTICE|CHANGELOG)(\..+)?$') {
            Copy-Item -LiteralPath $item.FullName -Destination $source -Force
        }
    }
    foreach ($name in @('src','assets','third_party','docs')) {
        $p = Join-Path $root $name
        if (-not (Test-Path -LiteralPath $p -PathType Container)) { throw "Missing directory: $p" }
        Copy-Item -LiteralPath $p -Destination $source -Recurse
    }
    $tools = Join-Path $source 'tools'
    New-Item -ItemType Directory -Path $tools | Out-Null
    foreach ($item in (Get-ChildItem -LiteralPath (Join-Path $root 'tools') -File -Filter '*.py')) {
        Copy-Item -LiteralPath $item.FullName -Destination $tools
    }
    foreach ($slot in @('07','08','09','10')) {
        Require-File (Join-Path $source "assets\$slot.bin")
        Require-File (Join-Path $source "assets\$slot-notice.txt")
    }
    $projectLicenses = @(Get-ChildItem -LiteralPath $source -File | Where-Object { $_.Name -match '^(LICENSE|COPYING)(\..+)?$' })
    if ($projectLicenses.Count -eq 0) { Write-Warning 'No project-level LICENSE/COPYING found. Resolve project and third-party licensing before public distribution.' }

    Write-Host "Building CursorAura $version from clean source snapshot ..."
    Push-Location $source
    try { & (Join-Path $source 'build.ps1') } finally { Pop-Location }
    $exe = Join-Path $source 'CursorAura.exe'
    Require-File $exe
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($exe)
    if ($info.ProductVersion -ne $version -or $assembly.Name -ne 'CursorAura' -or $assembly.Version.ToString() -ne $assemblyVersion) { throw 'Compiled EXE version or identity mismatch.' }
    Invoke-SelfTest $exe '--self-test-updates'
    Invoke-SelfTest $exe '--self-test-assets'
    if ($VerifyLayout) { Invoke-SelfTest $exe '--self-test-layout' }

    $releaseExe = Join-Path $upload 'CursorAura.exe'
    Copy-Item -LiteralPath $exe -Destination $releaseExe
    $asset = Get-Item -LiteralPath $releaseExe
    if ($asset.Length -le 0 -or $asset.Length -gt 64MB) { throw 'EXE outside updater size limit.' }
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $releaseExe).Hash.ToLowerInvariant()
    $manifest = [ordered]@{ version = $version; sha256 = $hash; size = $asset.Length }
    Write-Utf8 (Join-Path $upload 'latest.json') (($manifest | ConvertTo-Json) + "`r`n")

    # User package: retain the runtime config and emergency restore helper.
    Copy-Item -LiteralPath $releaseExe -Destination $portable
    foreach ($name in @('CursorAura.exe.config','Restore-Cursor.cmd')) { Copy-Item -LiteralPath (Join-Path $source $name) -Destination $portable }
    $licenses = Join-Path $portable 'licenses'
    New-Item -ItemType Directory -Path $licenses | Out-Null
    foreach ($slot in @('07','08','09','10')) { Copy-Item -LiteralPath (Join-Path $source "assets\$slot-notice.txt") -Destination $licenses }
    foreach ($name in @('GPL-3.txt','LGPL-3.txt')) {
        $p = Join-Path $source "third_party\$name"; Require-File $p; Copy-Item -LiteralPath $p -Destination $licenses
    }
    foreach ($item in $projectLicenses) { Copy-Item -LiteralPath $item.FullName -Destination $portable }
    Copy-Item -LiteralPath (Join-Path $source 'NOTICE') -Destination $portable
    Write-Utf8 (Join-Path $portable 'README.txt') @"
CursorAura v$version (Windows x64, .NET Framework 4.8)
Extract all files into a writable folder and run CursorAura.exe.
Keep CursorAura.exe.config beside the EXE. Restore-Cursor.cmd is an optional emergency reset.
Original code: MIT (LICENSE). See NOTICE for license scope.
Third-party notices are in licenses/. Matching source and resource files:
$sourceUrl
"@
    New-Zip $portable (Join-Path $upload $portableName)
    # Remove build output from source archive, not from the developer's project.
    Remove-Item -LiteralPath $exe
    New-Zip $source (Join-Path $upload $sourceName)
    Check-Zip (Join-Path $upload $portableName) @('CursorAura.exe','CursorAura.exe.config','Restore-Cursor.cmd','README.txt','LICENSE','NOTICE','licenses/07-notice.txt','licenses/08-notice.txt','licenses/09-notice.txt','licenses/10-notice.txt')
    Check-Zip (Join-Path $upload $sourceName) @('src/UpdateService.cs','src/app.manifest','LICENSE','NOTICE','build.ps1','Prepare-Release.ps1','Build-Release.cmd','assets/07.bin','assets/08.bin','assets/09.bin','assets/10.bin','third_party/GPL-3.txt','tools/import_upstream.py')
    # Verify the portable EXE is byte-identical to the update asset.
    $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $upload $portableName))
    try {
        $entry = $zip.GetEntry('CursorAura.exe'); $stream = $entry.Open()
        try { $zipHash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash.ToLowerInvariant() } finally { $stream.Dispose() }
        if ($zipHash -ne $hash -or $entry.Length -ne $asset.Length) { throw 'Portable EXE does not match update EXE.' }
    } finally { $zip.Dispose() }
    $generated = Get-Content -LiteralPath (Join-Path $upload 'latest.json') -Raw | ConvertFrom-Json
    if ($generated.version -ne $version -or $generated.sha256 -ne $hash -or $generated.size -ne $asset.Length) { throw 'Generated update manifest mismatch.' }
    Assert-ProjectPath $upload; Assert-ProjectPath $out
    Move-Item -LiteralPath $upload -Destination $out
    Write-Host "`nRelease prepared: $out" -ForegroundColor Green
    Get-ChildItem -LiteralPath $out -File | Select-Object Name,Length | Format-Table -AutoSize
    Write-Host "GitHub Release tag: v$version"
    Write-Host 'Upload all four files as assets of the same release. Publish only after license and smoke-test review.'
} finally {
    Assert-ProjectPath $stage
    if ((Split-Path -Leaf $stage) -notlike '.release-stage-*') { throw 'Invalid cleanup directory.' }
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
