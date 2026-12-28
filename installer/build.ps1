<#
Builds the Complete Edition from his real game folder. Reads there, writes only to -Out. Puts nothing online.

  powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1 -List      what would go in, nothing is written
  powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1            the whole thing

Needs only what comes with Windows (PowerShell 5.1, .NET Framework 4).
#>
param(
    [string]$Vodka = 'E:\Games\VODKA',
    [string]$Game = 'E:\Games\Grand Theft Auto VI\game',
    [string]$Out = 'E:\Projects\HustleCity\complete-edition-out',
    [string]$Version = '0.2.0',
    [string[]]$AlsoLookFor = @(),   # more of his names or e-mails to look for
    [string]$OutfittersZip = '',    # his own download of Leonida Outfitters, goes into the "by hand" folder
    [switch]$List,
    [switch]$SkipSelfTest
)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $net 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw "csc.exe is not where Windows keeps it: $csc" }

$Vodka = [IO.Path]::GetFullPath($Vodka).TrimEnd('\')
$Game = [IO.Path]::GetFullPath($Game).TrimEnd('\')
$Out = [IO.Path]::GetFullPath($Out).TrimEnd('\')
foreach ($d in $Vodka, $Game) {
    if (-not (Test-Path -LiteralPath $d -PathType Container)) { throw "Folder not found: $d" }
    if (($Out + '\').StartsWith($d + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "-Out must not lie inside $d" }
}

$refs = '/r:System.dll', '/r:System.Core.dll', '/r:System.Web.Extensions.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll'
$src = Join-Path $here 'src'
$temp = Join-Path ([IO.Path]::GetTempPath()) ('hc-build-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    function Invoke-Csc([string[]]$Arguments) {
        & $csc /nologo /warn:4 /optimize+ /platform:anycpu $refs $Arguments
        if ($LASTEXITCODE -ne 0) { throw "csc.exe stopped with $LASTEXITCODE" }
    }

    if (-not $SkipSelfTest) {
        Write-Host '1. Self test'
        $t = Join-Path $temp 'selftest.exe'
        Invoke-Csc @('/target:exe', "/out:$t", "$src\Core.cs", "$src\Build.cs", "$src\SelfTest.cs")
        & $t
        if ($LASTEXITCODE -ne 0) { throw 'The self test failed. Nothing was built.' }
    }

    Write-Host '2. Looking at the setup'
    $dll = Join-Path $temp 'hcbuild.dll'
    Invoke-Csc @('/target:library', "/out:$dll", "$src\Core.cs", "$src\Build.cs")
    # read as bytes, so that the file is not held open and can be deleted afterwards
    [void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
    $rules = [IO.File]::ReadAllText((Join-Path $here 'setup.json'))
    $b = New-Object CompleteEdition.Builder($rules, $Vodka, $Game)
    $b.Plan()
    if ($OutfittersZip) { $b.AddByHand($OutfittersZip, 'Leonida Outfitters/' + [IO.Path]::GetFileName($OutfittersZip), 'Leonida Outfitters (his own download)') }

    $b.M.Files | Group-Object Mod | Sort-Object Name | ForEach-Object {
        '{0,9:N1} MB {1,6} files  {2}' -f (($_.Group | Measure-Object Size -Sum).Sum / 1MB), $_.Count, $_.Name
    } | Write-Host
    $sum = ($b.M.Files | Measure-Object Size -Sum).Sum
    Write-Host ('{0,9:N1} MB {1,6} files  ALL' -f ($sum / 1MB), $b.M.Files.Count)
    Write-Host 'Left out:'
    foreach ($k in $b.LeftOut.Keys) { Write-Host ('{0,9:N1} MB  {1}' -f ($b.LeftOut[$k] / 1MB), $k) }
    foreach ($m in (($rules | ConvertFrom-Json).mods)) {
        if (-not ($b.M.Files | Where-Object { $_.Mod -eq $m.name } | Select-Object -First 1)) { Write-Warning "No file found for: $($m.name)" }
    }
    if ($b.Twice.Count) { throw ("In two mods at once, fix setup.json:`n  " + ($b.Twice -join "`n  ")) }
    if ($b.Unknown.Count) { throw ("setup.json does not know these. Give each a mod or a 'never':`n  " + ($b.Unknown -join "`n  ")) }

    Write-Host '3. Looking for names, e-mails and logins'
    $names = @($env:USERNAME, $env:COMPUTERNAME) + $AlsoLookFor
    try { $names += (& git config user.email) } catch { }
    foreach ($u in 'cache', 'settings') {
        $d = Join-Path $Vodka "plugins\spotify_radio\soloist\data\$u\Users"
        if (Test-Path -LiteralPath $d) { $names += Get-ChildItem -LiteralPath $d -Directory | ForEach-Object { $_.Name -replace '-user$', '' } }
    }
    $names = [string[]]@($names | Where-Object { $_ } | Sort-Object -Unique)
    $show = [Action[int]] { param($p) Write-Progress -Activity 'Complete Edition' -PercentComplete $p }
    $b.Scan($names, $show)
    if ($b.Found.Count) { throw ("Personal things found, nothing was built:`n  " + ($b.Found -join "`n  ")) }
    Write-Host "   none, in $($b.M.Files.Count) files"
    if ($List) { return }

    $busy = [CompleteEdition.Files]::Running($b.M.Closed)
    if ($busy.Count) { throw "Close these first, or the copy may be half old and half new: $($busy -join ', ')" }

    $made = Join-Path $Out $Version
    if (Test-Path -LiteralPath $made) { throw "There is a build already: $made. Move it away or give another -Version." }
    New-Item -ItemType Directory -Path $made | Out-Null

    Write-Host '4. Packing'
    $b.Pack($made, $Version, $show)
    $b.Verify($made)
    $json = [CompleteEdition.Manifest]::Write($b.M)
    [void][CompleteEdition.Manifest]::Read($json)
    $utf8 = New-Object Text.UTF8Encoding($false)
    [IO.File]::WriteAllText("$made\manifest.json", $json, $utf8)

    Write-Host '5. The installer'
    $exe = "$made\HustleCity-Complete-Edition.exe"
    Invoke-Csc @('/target:winexe', "/out:$exe", '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', "/resource:$made\manifest.json,manifest.json", "/resource:$here\BY-HAND.txt,BY-HAND.txt", "$src\Core.cs", "$src\Window.cs")
    Copy-Item -LiteralPath "$here\BY-HAND.txt" -Destination $made
    $sums = Get-ChildItem -LiteralPath $made -File | Where-Object { $_.Name -ne 'SHA256SUMS.txt' } | Sort-Object Name | ForEach-Object { [CompleteEdition.Files]::Sha($_.FullName) + '  ' + $_.Name }
    [IO.File]::WriteAllText("$made\SHA256SUMS.txt", (($sums -join "`n") + "`n"), $utf8)
    Get-ChildItem -LiteralPath $made -File | ForEach-Object { '{0,9:N1} MB  {1}' -f ($_.Length / 1MB), $_.Name } | Write-Host
    Write-Host "Done: $made. Nothing is online yet. Next: installer\TEST-PLAN.md"
}
finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
