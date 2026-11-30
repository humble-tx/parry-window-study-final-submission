# Zips a build for a remote tester WITHOUT any ParryLogs (your own records stay out).
# Works from any folder:  powershell -ExecutionPolicy Bypass -File D:\game\ParryPapi\tools\package_for_tester.ps1
# Optional: -Build <folder of the build>  -Out <zip path>
param(
  [string]$Build = (Join-Path $PSScriptRoot "..\Builds\ParryResearch"),
  [string]$Out = "D:\game\ParryResearch_tester.zip"
)
$ErrorActionPreference = "Stop"
$Build = (Resolve-Path $Build).Path
if (-not (Test-Path (Join-Path $Build "ParryResearch.exe"))) { throw "No ParryResearch.exe in $Build" }
$tmp = Join-Path $env:TEMP ("pp_pack_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path "$tmp\ParryResearch" | Out-Null
robocopy $Build "$tmp\ParryResearch" /E /XD ParryLogs /NFL /NDL /NJH /NJS | Out-Null
@"
Parry study - how to take part
1. FIRST unzip the whole folder (right-click the zip > Extract all). Do not start the game from inside the zip.
2. Run ParryResearch.exe.
3. When you are done, zip the folder ParryLogs (next to the exe) and send it back.
   (The menu shows where your data are saved.)
"@ | Set-Content "$tmp\ParryResearch\README_tester.txt" -Encoding utf8
$new = "$Out.tmp.zip"
if (Test-Path $new) { Remove-Item $new }
Compress-Archive -Path "$tmp\ParryResearch" -DestinationPath $new
Move-Item $new $Out -Force
Remove-Item $tmp -Recurse -Force
"Wrote $Out"
