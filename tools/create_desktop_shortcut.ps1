param(
    [string]$GameUrl = '',
    [string]$ShortcutPath = ''
)
$ErrorActionPreference = 'Stop'
if (-not $ShortcutPath) {
    $ShortcutPath = Join-Path ([Environment]::GetFolderPath('Desktop')) 'EU4 with WASD.lnk'
}
$exe = Join-Path $PSScriptRoot 'EU4_WASD_Camera.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "EU4_WASD_Camera.exe not found: $exe" }
$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($ShortcutPath)
$sc.TargetPath = $exe
$sc.WorkingDirectory = $PSScriptRoot
$sc.WindowStyle = 1
$sc.IconLocation = $exe + ',0'
if ($GameUrl) {
    $resolved = (Resolve-Path -LiteralPath $GameUrl).Path
    $sc.Arguments = '"' + $resolved + '"'
    $sc.Description = 'EU4 WASD Camera: opens its window and launches the selected EU4 shortcut'
} else {
    $sc.Arguments = ''
    $sc.Description = 'EU4 WASD Camera: opens its window and launches EU4'
}
$sc.Save()
if ($GameUrl) { Write-Output "Created $ShortcutPath -> $resolved" }
else { Write-Output "Created $ShortcutPath (runtime discovery)" }
