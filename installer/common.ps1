# Shared by build.ps1 and local-backup\backup.ps1. Needs only what comes with Windows.
$ErrorActionPreference = 'Stop'
$script:Src = Join-Path $PSScriptRoot 'src'
$script:Art = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\art'))     # banner.png goes into the exe, app.png becomes its icon
$script:Icon = $null
$script:Csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$script:Refs = '/r:System.dll', '/r:System.Core.dll', '/r:System.Web.Extensions.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll'

function Invoke-Csc([string[]]$Arguments) {
    & $script:Csc /nologo /warn:4 /optimize+ /platform:anycpu $script:Refs $Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "csc.exe stopped with $LASTEXITCODE" }
}

# The icon of the exe, made from a picture: a square cut from it at 256, 48, 32 and 16 px, each a PNG inside the .ico (Windows Vista and up read those).
# $Cut: x, y and side of the square in the picture; left out, the middle of it.
function New-Icon([string]$Png, [string]$Ico, [int[]]$Cut = $null) {
    Add-Type -AssemblyName System.Drawing
    $src = [Drawing.Image]::FromFile($Png)
    try {
        if (-not $Cut) { $side = [Math]::Min($src.Width, $src.Height); $Cut = @([int](($src.Width - $side) / 2), [int](($src.Height - $side) / 2), $side) }
        $from = New-Object Drawing.Rectangle $Cut[0], $Cut[1], $Cut[2], $Cut[2]
        $blobs = foreach ($n in 256, 48, 32, 16) {
            $b = New-Object Drawing.Bitmap $n, $n
            $g = [Drawing.Graphics]::FromImage($b)
            $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
            $g.DrawImage($src, (New-Object Drawing.Rectangle 0, 0, $n, $n), $from, 'Pixel')
            $g.Dispose()
            $m = New-Object IO.MemoryStream
            $b.Save($m, [Drawing.Imaging.ImageFormat]::Png)
            $b.Dispose()
            , @($n, $m.ToArray())
        }
    }
    finally { $src.Dispose() }
    $w = New-Object IO.BinaryWriter ([IO.File]::Create($Ico))
    try {
        $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$blobs.Count)
        $at = 6 + 16 * $blobs.Count
        foreach ($e in $blobs) {
            $w.Write([byte]($e[0] % 256)); $w.Write([byte]($e[0] % 256)); $w.Write([byte]0); $w.Write([byte]0)     # 256 is written as 0
            $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$e[1].Length); $w.Write([uint32]$at)
            $at += $e[1].Length
        }
        foreach ($e in $blobs) { $w.Write([byte[]]$e[1]) }
    }
    finally { $w.Dispose() }
    $Ico
}

# The self test of exactly this code on GitHub's Windows machine (.github/workflows/windows.yml), for a PC where the scanner takes the
# made-up files of the test away. The scanner is left alone. Nothing changed since the commit, and that run's engine step good: else it stops.
function Confirm-SelfTestOnGitHub([string]$Repo, [string]$Commit) {
    $root = Join-Path $PSScriptRoot '..'
    if (-not $Commit) {
        if (& git -C $root status --porcelain -- installer .github) { throw 'There are changes that are not committed, so GitHub has not tested this code. Nothing was built.' }
        $Commit = (& git -C $root rev-parse HEAD)
    }
    if ($Commit -notmatch '^[0-9a-f]{40}$') { throw 'The commit is not known. Nothing was built.' }
    $runs = & gh run list -R $Repo --workflow windows.yml --commit $Commit --json databaseId,headSha,conclusion | Out-String
    if ($LASTEXITCODE -ne 0 -or -not $runs.Trim()) { throw 'GitHub did not answer. Nothing was built.' }
    foreach ($r in ($runs | ConvertFrom-Json)) {
        if ($r.headSha -ne $Commit -or $r.conclusion -ne 'success') { continue }
        $jobs = (& gh run view $r.databaseId -R $Repo --json jobs | Out-String | ConvertFrom-Json).jobs
        $step = @($jobs | Where-Object { $_.name -eq 'code' } | ForEach-Object { $_.steps } | Where-Object { $_.name -eq 'The engine, in made-up folders' -and $_.conclusion -eq 'success' })
        if ($step.Count -eq 1) { Write-Host "Self test: good on GitHub, run $($r.databaseId), commit $($Commit.Substring(0, 7))"; return }
    }
    throw "GitHub has no good self test for commit $Commit. Nothing was built."
}

function Initialize-Tools([string]$Temp, [string]$TestedOn = '') {
    if (-not (Test-Path -LiteralPath $script:Csc)) { throw "csc.exe is not where Windows keeps it: $($script:Csc)" }
    foreach ($f in 'banner.png', 'app.png') { if (-not (Test-Path -LiteralPath "$($script:Art)\$f")) { throw "The picture for the window is missing: $($script:Art)\$f" } }
    $script:Icon = New-Icon "$($script:Art)\app.png" (Join-Path $Temp 'app.ico') @(20, 60, 400)     # the top of the first phone
    if ($TestedOn) { Confirm-SelfTestOnGitHub $TestedOn }
    else {
        Write-Host 'Self test'
        $t = Join-Path $Temp 'selftest.exe'
        Invoke-Csc @('/target:exe', "/out:$t", "$($script:Src)\Core.cs", "$($script:Src)\Build.cs", "$($script:Src)\SelfTest.cs")
        & $t | Out-Host
        if ($LASTEXITCODE -ne 0) { throw 'The self test failed. Nothing was built.' }
    }
    $dll = Join-Path $Temp 'hcbuild.dll'
    Invoke-Csc @('/target:library', "/out:$dll", "$($script:Src)\Core.cs", "$($script:Src)\Build.cs")
    # read as bytes, so that the file is not held open and can be deleted afterwards
    [void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
}

function Get-Folder([string]$Path) {
    $f = [IO.Path]::GetFullPath($Path).TrimEnd('\')
    if (-not (Test-Path -LiteralPath $f -PathType Container)) { throw "Folder not found: $f" }
    $f
}

# the new, empty folder the result goes into; never inside a folder that is read
function New-Result([string]$Out, [string]$Name, [string[]]$NotIn) {
    $final = [IO.Path]::GetFullPath((Join-Path $Out $Name)).TrimEnd('\')
    if (Test-Path -LiteralPath $final) { throw "That is there already: $final. Move it away or pick another name." }
    $o = $final + '.incomplete'      # gets its real name when everything in it is checked
    $o = [IO.Path]::GetFullPath($o).TrimEnd('\')
    foreach ($d in $NotIn) { if (($o + '\').StartsWith($d + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "The result must not lie inside $d" } }
    if (Test-Path -LiteralPath $o) { throw "An unfinished one is there: $o. Move it away first." }
    New-Item -ItemType Directory -Path $o | Out-Null
    $o
}

function Show-Plan($Builder) {
    foreach ($g in ($Builder.M.Files | Group-Object Mod | Sort-Object Name)) {
        Write-Host ('{0,9:N1} MB {1,6} files  {2}' -f (($g.Group | Measure-Object Size -Sum).Sum / 1MB), $g.Count, $g.Name)
    }
    Write-Host ('{0,9:N1} MB {1,6} files  ALL' -f (($Builder.M.Files | Measure-Object Size -Sum).Sum / 1MB), $Builder.M.Files.Count)
    foreach ($k in $Builder.LeftOut.Keys) { Write-Host ('{0,9:N1} MB  left out: {1}' -f ($Builder.LeftOut[$k] / 1MB), $k) }
    foreach ($t in $Builder.Told) { Write-Host "   $t" }
    if ($Builder.Problems.Count) { throw ("Put these right first:`n  " + ($Builder.Problems -join "`n  ")) }
}

function Assert-Closed($Builder) {
    $busy = [CompleteEdition.Files]::Running($Builder.M.Closed)
    if ($busy.Count) { throw "Close these first, or the copy may be half old and half new: $($busy -join ', ')" }
}

function Get-Progress { [Action[int]] { param($p) Write-Progress -Activity 'Complete Edition' -PercentComplete $p } }

# list, program, guide and sums, beside the parts that are there already. $Before gets the folder before the sums are written: what it adds
# is in the sums, and when it throws, the folder keeps its name .incomplete.
function Complete-Result($Builder, [string]$Made, [string]$ExeName, [string]$Guide, [scriptblock]$Before = $null) {
    $utf8 = New-Object Text.UTF8Encoding($false)
    $json = [CompleteEdition.Manifest]::Write($Builder.M)
    [void][CompleteEdition.Manifest]::Read($json)
    [IO.File]::WriteAllText("$Made\manifest.json", $json, $utf8)
    $text = [IO.File]::ReadAllText($Guide).Replace("`r`n", "`n").Replace("`n", "`r`n")
    [IO.File]::WriteAllText("$Made\SETUP.txt", $text, $utf8)
    if (-not $script:Icon) { throw 'Initialize-Tools first: it makes the icon.' }
    Invoke-Csc @('/target:winexe', "/out:$Made\$ExeName", '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
        "/resource:$Made\manifest.json,manifest.json", "/resource:$Made\SETUP.txt,SETUP.txt", "/resource:$($script:Art)\banner.png,banner.png", "/win32icon:$($script:Icon)",
        "$($script:Src)\Core.cs", "$($script:Src)\Window.cs")
    if ($Before) { & $Before $Made }
    $sums = foreach ($f in (Get-ChildItem -LiteralPath $Made -File | Sort-Object Name)) { [CompleteEdition.Files]::Sha($f.FullName) + '  ' + $f.Name }
    [IO.File]::WriteAllText("$Made\SHA256SUMS.txt", (($sums -join "`n") + "`n"), $utf8)
    foreach ($f in (Get-ChildItem -LiteralPath $Made -File)) { Write-Host ('{0,9:N1} MB  {1}' -f ($f.Length / 1MB), $f.Name) }
    $final = $Made -replace '\.incomplete$', ''
    [IO.Directory]::Move($Made, $final)
    $final
}
