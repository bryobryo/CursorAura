$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$exe = Join-Path $PSScriptRoot 'CursorAura.exe'
if (!(Test-Path $exe)) { throw 'Build the application first.' }
if (Get-Process CursorAura -ErrorAction SilentlyContinue) { throw 'Close all CursorAura windows before running this test.' }
$p = Start-Process -FilePath $exe -ArgumentList '--apply-saved' -Wait -PassThru
if ($p.ExitCode -ne 0) { throw 'Apply failed. Apply settings from the UI first.' }
if (Get-Process CursorAura -ErrorAction SilentlyContinue) { throw 'A CursorAura process is still running.' }
$c = Start-Process -FilePath $exe -ArgumentList '--check-saved' -Wait -PassThru
if ($c.ExitCode -ne 0) { throw 'Saved cursor dimensions/hotspot did not match the system cursor after the applying process exited.' }
Write-Host 'PASS: apply process exited; configured system cursor dimensions and hotspots still match.'
Write-Host 'Move the mouse on the desktop to check the actual rendering. This test leaves the saved cursor applied.'
