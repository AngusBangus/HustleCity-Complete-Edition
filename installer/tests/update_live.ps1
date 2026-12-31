# The updater against the real GitHub (UpdateLive.cs). It goes online and downloads the newest published installer (about 150 MB) into a
# temporary folder, compares it with its SHA256SUMS.txt, and deletes it again. Nothing is started and no window opens.
param([string]$Kind = 'no-snow')
$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '..\src'
$id = (Get-Content -Raw (Join-Path $PSScriptRoot '..\pack.json') | ConvertFrom-Json).updates
$out = Join-Path ([IO.Path]::GetTempPath()) ('hc-ul-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out | Out-Null
try {
    $refs = 'System', 'System.Core', 'System.Web.Extensions', 'System.IO.Compression', 'System.IO.Compression.FileSystem' | ForEach-Object { "/r:$_.dll" }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warn:4 /target:exe "/out:$out\updatelive.exe" $refs "$src\Core.cs" "$PSScriptRoot\UpdateLive.cs"
    if ($LASTEXITCODE -ne 0) { exit 1 }
    & "$out\updatelive.exe" $id $Kind "$out\new"
    exit $LASTEXITCODE
}
finally { Remove-Item -LiteralPath $out -Recurse -Force -ErrorAction SilentlyContinue }
