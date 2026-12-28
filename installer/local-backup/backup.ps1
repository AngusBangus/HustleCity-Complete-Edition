<#
A full backup of your own setup on your own PC: mods, settings, progress, saves. Never upload what it makes.

  powershell -NoProfile -ExecutionPolicy Bypass -File installer\local-backup\backup.ps1 -Vodka <folder> -Game <folder> -To <a folder, best on another drive>

It makes a folder with the date, with a program in it that checks the backup and puts it back.
#>
param(
    [Parameter(Mandatory = $true)][string]$To,
    [Parameter(Mandatory = $true)][string]$Vodka,
    [Parameter(Mandatory = $true)][string]$Game,
    [switch]$List
)
. (Join-Path (Split-Path -Parent $PSScriptRoot) 'common.ps1')
$Vodka = Get-Folder $Vodka; $Game = Get-Folder $Game
$temp = Join-Path ([IO.Path]::GetTempPath()) ('hc-backup-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    Initialize-Tools $temp
    $roots = [CompleteEdition.Setup]::LocalRoots()
    $roots['vodka'] = $Vodka
    $roots['game'] = $Game
    $b = New-Object CompleteEdition.Builder
    $b.PlanLocal([IO.File]::ReadAllText("$PSScriptRoot\backup.json"), $roots)
    Show-Plan $b
    if ($List) { return }
    Assert-Closed $b
    $name = 'backup-' + (Get-Date -Format 'yyyy-MM-dd-HHmm')
    $made = New-Result $To $name @($roots.Values)
    $need = ($b.M.Files | Measure-Object Size -Sum).Sum
    $drive = New-Object IO.DriveInfo ([IO.Path]::GetPathRoot($made))
    if ($drive.AvailableFreeSpace -lt $need) { throw "Not enough space on $($drive.Name)" }
    $b.Pack($made, $name, (Get-Date -Format 'yyyy-MM-dd HH:mm'), (Get-Progress))
    $b.Verify($made)
    $made = Complete-Result $b $made 'Put-Backup-Back.exe' (Join-Path $PSScriptRoot 'README.md')
    Write-Host "Done: $made. Keep it to yourself: your saves and settings are in it."
}
finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
