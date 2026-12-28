# Shared by build.ps1 and local-backup\backup.ps1. Needs only what comes with Windows.
$ErrorActionPreference = 'Stop'
$script:Src = Join-Path $PSScriptRoot 'src'
$script:Csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$script:Refs = '/r:System.dll', '/r:System.Core.dll', '/r:System.Web.Extensions.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll'

function Invoke-Csc([string[]]$Arguments) {
    & $script:Csc /nologo /warn:4 /optimize+ /platform:anycpu $script:Refs $Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "csc.exe stopped with $LASTEXITCODE" }
}

function Initialize-Tools([string]$Temp) {
    if (-not (Test-Path -LiteralPath $script:Csc)) { throw "csc.exe is not where Windows keeps it: $($script:Csc)" }
    Write-Host 'Self test'
    $t = Join-Path $Temp 'selftest.exe'
    Invoke-Csc @('/target:exe', "/out:$t", "$($script:Src)\Core.cs", "$($script:Src)\Build.cs", "$($script:Src)\SelfTest.cs")
    & $t | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'The self test failed. Nothing was built.' }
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

# list, program, guide and sums, beside the parts that are there already
function Complete-Result($Builder, [string]$Made, [string]$ExeName, [string]$Guide) {
    $utf8 = New-Object Text.UTF8Encoding($false)
    $json = [CompleteEdition.Manifest]::Write($Builder.M)
    [void][CompleteEdition.Manifest]::Read($json)
    [IO.File]::WriteAllText("$Made\manifest.json", $json, $utf8)
    $text = [IO.File]::ReadAllText($Guide).Replace("`r`n", "`n").Replace("`n", "`r`n")
    [IO.File]::WriteAllText("$Made\SETUP.txt", $text, $utf8)
    Invoke-Csc @('/target:winexe', "/out:$Made\$ExeName", '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', "/resource:$Made\manifest.json,manifest.json", "/resource:$Made\SETUP.txt,SETUP.txt", "$($script:Src)\Core.cs", "$($script:Src)\Window.cs")
    $sums = foreach ($f in (Get-ChildItem -LiteralPath $Made -File | Sort-Object Name)) { [CompleteEdition.Files]::Sha($f.FullName) + '  ' + $f.Name }
    [IO.File]::WriteAllText("$Made\SHA256SUMS.txt", (($sums -join "`n") + "`n"), $utf8)
    foreach ($f in (Get-ChildItem -LiteralPath $Made -File)) { Write-Host ('{0,9:N1} MB  {1}' -f ($f.Length / 1MB), $f.Name) }
    $final = $Made -replace '\.incomplete$', ''
    [IO.Directory]::Move($Made, $final)
    $final
}
