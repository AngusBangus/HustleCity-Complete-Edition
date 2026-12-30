# Compiles and runs WindowTest.cs. It opens windows: for the machine on GitHub. On a PC of your own only with -HereOnMyScreen.
param([string]$Pictures = 'pictures', [switch]$HereOnMyScreen)
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS -and -not $HereOnMyScreen) { Write-Host 'This opens windows on this screen, so it did not start. GitHub does it (.github\workflows\windows.yml).'; exit 3 }
$src = Join-Path $PSScriptRoot '..\src'
$out = Join-Path ([IO.Path]::GetTempPath()) ('hc-wt-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out | Out-Null
try {
    $refs = 'System', 'System.Core', 'System.Web.Extensions', 'System.IO.Compression', 'System.IO.Compression.FileSystem', 'System.Drawing', 'System.Windows.Forms' | ForEach-Object { "/r:$_.dll" }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warn:4 /target:exe /main:CompleteEdition.WindowTest "/out:$out\windowtest.exe" $refs "/resource:$PSScriptRoot\..\..\art\banner.png,banner.png" "$src\Core.cs" "$src\Build.cs" "$src\SelfTest.cs" "$src\Window.cs" "$PSScriptRoot\WindowTest.cs"
    if ($LASTEXITCODE -ne 0) { exit 1 }
    & "$out\windowtest.exe" $Pictures
    exit $LASTEXITCODE
}
finally { Remove-Item -LiteralPath $out -Recurse -Force -ErrorAction SilentlyContinue }
