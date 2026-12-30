# Compiles and runs the self test alone: nothing is packed, no window opens. Exit code 0 = all good.
$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '..\src'
$out = Join-Path ([IO.Path]::GetTempPath()) ('hc-st-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out | Out-Null
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warn:4 /optimize+ /target:exe "/out:$out\selftest.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "$src\Core.cs" "$src\Build.cs" "$src\SelfTest.cs"
    if ($LASTEXITCODE -ne 0) { exit 1 }
    & "$out\selftest.exe"
    exit $LASTEXITCODE
}
finally { Remove-Item -LiteralPath $out -Recurse -Force -ErrorAction SilentlyContinue }
