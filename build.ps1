$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compilerPath)) { throw '.NET Framework C# compiler not found.' }
foreach ($slot in @('07','08','09','10')) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot ("assets\" + $slot + '.bin')))) { throw "Bundled cursor assets missing: $slot" }
}
$resources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'assets') -Filter '*.bin' | ForEach-Object { "/resource:$($_.FullName),CursorAura.Assets.$($_.BaseName)" })
$names = @('Native.cs','CursorAssets.cs','Themes.cs','Rendering.cs','CombinedCursor.cs','Preferences.cs','UiLayout.cs','MainForm.cs','GalleryPage.cs','AppSettingsPage.cs','UpdateService.cs','UpdateInstaller.cs','UpdatePackage.cs','UpdatePackageTests.cs','Program.cs','Verification.cs')
$sourceFiles = @($names | ForEach-Object { Join-Path $PSScriptRoot "src\$_" })
$manifestPath = Join-Path $PSScriptRoot 'src\app.manifest'
& $compilerPath /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:CursorAura.exe "/win32manifest:$manifestPath" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Xml.dll /reference:System.Web.Extensions.dll /resource:LICENSE,CursorAura.License.MIT /resource:NOTICE,CursorAura.License.Notice @sourceFiles @resources
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Host 'Built CursorAura.exe'
