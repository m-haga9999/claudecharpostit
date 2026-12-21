# Removes "Clawd めも": the program, its Start menu shortcut, the startup entry, and the saved memo and settings.
$name = 'Clawd ' + [char]0x3081 + [char]0x3082   # "Clawd めも"
Get-Process ClawdMemo -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) "$name.lnk") -ErrorAction SilentlyContinue
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name ClawdMemo -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'ClawdMemo') -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'Programs\ClawdMemo') -Recurse -Force -ErrorAction SilentlyContinue
"Uninstalled"
