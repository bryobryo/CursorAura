$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$exe = Join-Path $PSScriptRoot 'CursorAura.exe'
if (!(Test-Path $exe)) { & (Join-Path $PSScriptRoot 'build.ps1') }
$test = Start-Process -FilePath $exe -ArgumentList '--self-test-layout' -Wait -PassThru
$report = Join-Path $env:TEMP 'CursorAura-layout-test.txt'
if (Test-Path $report) { Get-Content -LiteralPath $report }
if ($test.ExitCode -ne 0) { throw 'Layout test failed.' }
Write-Host 'Layout test passed.'
