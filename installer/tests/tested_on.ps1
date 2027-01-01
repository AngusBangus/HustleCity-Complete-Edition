# The build may take GitHub's self test only for the very code it builds. Needs gh and the network; packs nothing.
#   powershell -NoProfile -ExecutionPolicy Bypass -File installer\tests\tested_on.ps1 -Good <commit with a good run> -Bad <commit with a failed run>
param([Parameter(Mandatory = $true)][string]$Good, [Parameter(Mandatory = $true)][string]$Bad, [string]$Repo = 'AngusBangus/HustleCity-Complete-Edition')
. (Join-Path $PSScriptRoot '..\common.ps1')
$script:faults = 0
function Is([bool]$Ok, [string]$What) { if ($Ok) { "ok    $What" } else { "FAIL  $What"; $script:faults++ } }
function Stops([string]$Commit) { try { Confirm-SelfTestOnGitHub $Repo $Commit | Out-Null; $false } catch { $_.Exception.Message -match 'Nothing was built' } }
Is (-not (Stops $Good)) 'a commit GitHub found good is taken'
Is (Stops $Bad) 'a commit GitHub found bad is refused'
Is (Stops ('0' * 40)) 'a commit GitHub never saw is refused'
$probe = Join-Path $PSScriptRoot 'not-committed.tmp'; 'x' | Out-File -LiteralPath $probe -Encoding ascii
try { Is (Stops '') 'code with a change that is not committed is refused' } finally { Remove-Item -LiteralPath $probe }
if ($script:faults) { "$($script:faults) FAILED"; exit 1 } else { 'TESTED-ON GOOD' }
