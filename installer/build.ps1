<#
Builds the public edition. Reads the folders given, writes only to -Out, puts nothing online.

  powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1 -Vodka <folder> -Game <folder> -HustleCity <folder> -Originals <folder> -List
  ... the same without -List builds it.

-Snow        builds the snow version: the mods that pack.json names in snowOnly are packed too. Without it they are linked, and it is the no-snow version.
             The build writes -snow or -no-snow behind the version and into every file name itself.
-Controller  builds the version for players with a controller alone: the no-snow version without the mods that pack.json names in keysOnly (Truekeys).
             Those are neither packed nor linked. It writes -controller behind the version and into every file name. Not together with -Snow.
-HustleCity  the unpacked HustleCity release (the folder with files\ and licenses\)
-Originals   one folder for each mod in pack.json, named by its id, with the author's own download unpacked in it,
             and source\<id>-<version>.zip for every GPL and AGPL mod
-Patterns    the private list of tools\pii_check.py: names, user names, e-mails and more that must not be in anything. It stays on this PC (.gitignore).
installer\pii_allow.txt: hits that were read and are not personal, such as a mod author's own folder in his own program. Each has its reason.
Python 3 is needed.
#>
param(
    [Parameter(Mandatory = $true)][string]$HustleCity,
    [Parameter(Mandatory = $true)][string]$Originals,
    [Parameter(Mandatory = $true)][string]$Vodka,
    [Parameter(Mandatory = $true)][string]$Game,
    [string]$Out = (Join-Path $PSScriptRoot 'out'),
    [string]$Version = '0.2.0',
    [string[]]$LeaveOut = @(),      # ids of mods that are linked this time instead of packed
    [switch]$Snow,
    [switch]$Controller,
    [string[]]$FalseAlarm = @(),    # files where the search was wrong; read the line yourself first
    [string]$Patterns = (Join-Path $PSScriptRoot '..\tools\pii_patterns.txt'),
    [string]$Python = 'python',
    [switch]$List
)
. (Join-Path $PSScriptRoot 'common.ps1')
$Vodka = Get-Folder $Vodka; $Game = Get-Folder $Game; $Originals = Get-Folder $Originals; $HustleCity = Get-Folder $HustleCity
if (-not (Test-Path -LiteralPath $Patterns)) { throw "The private list of names is missing: $Patterns. tools\README.md says what is in it." }
$LeaveOut = [string[]]@($LeaveOut -split ',' | Where-Object { $_ })      # with -File, a list arrives as one text
$FalseAlarm = [string[]]@($FalseAlarm -split ',' | Where-Object { $_ })
# Two versions from one list. Which one it is comes from -Snow alone, so no build can carry the wrong name.
$head = [IO.File]::ReadAllText("$PSScriptRoot\pack.json") | ConvertFrom-Json
$snowOnly = [string[]]@($head.snowOnly | Where-Object { $_ })
if (-not $snowOnly.Count) { throw 'pack.json names no mod in snowOnly, so there is nothing that makes the two versions different.' }
if ($Snow) { foreach ($id in $snowOnly) { if ($LeaveOut -contains $id) { throw "-Snow packs $id, so it cannot be left out as well." } } }
else { $LeaveOut = [string[]]@(@($LeaveOut) + $snowOnly | Sort-Object -Unique) }
# The third version, for a controller alone: the no-snow version without the mods of keysOnly. They are not linked either: this version is without them.
$keysOnly = [string[]]@($head.keysOnly | Where-Object { $_ })
if (-not $keysOnly.Count) { throw 'pack.json names no mod in keysOnly, so there is nothing that makes the controller version different.' }
if ($Snow -and $Controller) { throw '-Controller makes the no-snow version without the mods of keysOnly. There is no controller version with snow.' }
$without = if ($Controller) { $keysOnly } else { [string[]]@() }
foreach ($id in $without) { if ($LeaveOut -contains $id) { throw "-Controller is without $id, so it cannot be linked as well." } }
$kind = if ($Snow) { 'snow' } elseif ($Controller) { 'controller' } else { 'no-snow' }
if ($Version -match 'snow|controller') { throw "-Version is the number alone: the build adds -$kind itself." }
$Version = "$Version-$kind"
$name = "HustleCity-Complete-Edition-$kind"
$pages = @{ 'no-snow' = @('SETUP.md', 'RELEASE-NOTES.md'); 'snow' = @('SETUP-SNOW.md', 'RELEASE-NOTES-SNOW.md'); 'controller' = @('SETUP-CONTROLLER.md', 'RELEASE-NOTES-CONTROLLER.md') }[$kind]
$guide = Join-Path $PSScriptRoot "..\docs\$($pages[0])"
$notes = Join-Path $PSScriptRoot $pages[1]
$names = [string[]]@(@($env:USERNAME, $env:COMPUTERNAME) + @(Get-Content -LiteralPath $Patterns -Encoding UTF8 | Where-Object { $_ -notmatch '^\s*(#|allow:|path:|link:|id:|ip:|mac:)' } | ForEach-Object { $_ -replace '^\s*(name|user|email|host):\s*', '' }) | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() } | Sort-Object -Unique)
if ($names.Count -lt 4) { throw "$Patterns looks too short: first names, last names, user names, e-mails." }

$temp = Join-Path ([IO.Path]::GetTempPath()) ('hc-build-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp, "$temp\patches" | Out-Null
try {
    Initialize-Tools $temp
    $utf8 = New-Object Text.UTF8Encoding($false)
    $nameFile = "$temp\names.txt"; [IO.File]::WriteAllLines($nameFile, $names, $utf8)
    $private = "$temp\private.txt"; [IO.File]::WriteAllLines($private, [string[]](@(Get-Content -LiteralPath $Patterns -Encoding UTF8) + @(Get-Content -LiteralPath "$PSScriptRoot\pii_allow.txt" -Encoding UTF8)), $utf8)

    Write-Host 'Patches for mods that are only linked'
    $changes = [IO.File]::ReadAllText("$PSScriptRoot\changes.json")
    foreach ($c in ($changes | ConvertFrom-Json).changes) {
        if (-not $c.patchFile) { continue }
        $id = [IO.Path]::GetFileNameWithoutExtension($c.patchFile)
        $theirs = @(Get-ChildItem -LiteralPath "$Originals\$id" -Recurse -File -Filter ([IO.Path]::GetFileName($c.path)) -ErrorAction SilentlyContinue)
        $ours = Join-Path $Vodka $c.path.Replace('/', '\')
        if ($theirs.Count -ne 1 -or -not (Test-Path -LiteralPath $ours)) { continue }     # AddChanges says that it is left out
        & $Python -I "$PSScriptRoot\make_patch.py" $theirs[0].FullName $ours "$temp\patches\$($c.patchFile)" $nameFile | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "make_patch.py stopped at $($c.mod)" }
    }

    Write-Host "Looking at the mods: the $kind version"
    $b = New-Object CompleteEdition.Builder
    $b.PlanPublic([IO.File]::ReadAllText("$PSScriptRoot\pack.json"), [IO.File]::ReadAllText("$PSScriptRoot\links.json"), $Vodka, $Game, $Originals, $HustleCity, "$PSScriptRoot\ours", $temp, $LeaveOut, $without)
    $b.AddChanges($changes, [string[]]@("$temp\patches", "$PSScriptRoot\patches"))      # made just now, else the one kept in the repo
    Show-Plan $b

    Write-Host 'Looking for names, e-mails and logins'
    $b.Scan($names, $FalseAlarm, (Get-Progress))
    foreach ($n in $names) { if ([CompleteEdition.Manifest]::Write($b.M) -match ('(?i)(?<![a-z0-9])' + [regex]::Escape($n) + '(?![a-z0-9])')) { $b.Found.Add('the list itself, the links or a patch: a personal name') } }
    if ($b.Found.Count) { throw ("Personal things found, nothing was built:`n  " + ($b.Found -join "`n  ")) }
    if ($List) { Write-Host 'Good. Nothing was written.'; return }

    Assert-Closed $b
    $made = New-Result $Out $Version @($Vodka, $Game, $Originals, $HustleCity)
    Write-Host 'Packing'
    $b.Pack($made, $name, $Version, (Get-Progress))
    $b.Verify($made)
    $b.PackSources("$made\$name.sources.zip")
    $made = Complete-Result $b $made "$name.exe" $guide {
        param($folder)
        Write-Host 'The same files without the exe'
        & $Python -I "$PSScriptRoot\make_files_zip.py" $folder | Out-Host
        if ($LASTEXITCODE -ne 0) { throw 'make_files_zip.py stopped' }
        Write-Host 'Looking for anything personal in all that is handed out'
        & $Python -I "$PSScriptRoot\..\tools\pii_check.py" --patterns $private $folder $notes | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Something personal is in it, or it could not be looked through (above). It stays unfinished: $folder" }
    }
    Write-Host "Done: $made. Nothing is online. Next: installer\TEST-PLAN.md"
}
finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
