$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
foreach ($slot in @('07','08','09','10')) {
    if (!(Test-Path (Join-Path $PSScriptRoot ("assets\" + $slot + ".bin")))) { throw "Bundled cursor assets missing: $slot" }
}
$resources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot "assets") -Filter "*.bin" | ForEach-Object { "/resource:$($_.FullName),CursorAura.Assets.$($_.BaseName)" })
& $compilerPath /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:CursorAura.exe /win32manifest:src/app.manifest /reference:System.Drawing.dll /reference:System.Windows.Forms.dll src/Native.cs src/CursorAssets.cs src/Themes.cs src/Rendering.cs src/CombinedCursor.cs src/Preferences.cs src/UiLayout.cs src/MainForm.cs src/GalleryPage.cs src/AppSettingsPage.cs src/UpdateService.cs src/UpdateInstaller.cs src/Program.cs src/Verification.cs /reference:System.Xml.dll /reference:System.Web.Extensions.dll /resource:LICENSE,CursorAura.License.MIT /resource:NOTICE,CursorAura.License.Notice @resources
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Host 'Built CursorAura.exe'
