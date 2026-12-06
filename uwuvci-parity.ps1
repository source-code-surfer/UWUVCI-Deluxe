# uwuvci-parity.ps1
#
# Byte-for-byte parity between the reference NES/SNES tools (Windows .exe) and our
# managed reimplementations (UWUVCI.Core).
#
# Pipeline (matches UWUVCI's NESSNES flow and andot/ChangeAspectRatio README):
#   1. wiiurpxtool.exe -d <rpx>        -> decompressed RPX (reference tool, since our ELF shell is pending)
#   2. ChangeAspectRatio.exe <rpx> [-w] -> patch aspect ratio in place
#   3. retroinject.exe <rpx> <rom> <out> -> inject ROM into decompressed RPX
#   4. wiiurpxtool.exe -c <rpx>        -> recompress (reference tool)
#
# Nothing copyrighted is committed here; you supply the RPX/rom/tools locally.
#
# Usage (run on Windows PowerShell):
#   .\uwuvci-parity.ps1 -Rpx <path-to-WUP_XXXX.rpx> -Rom <path-to-game.nes> -Tools <dir-with-reference-exes>

param(
    [Parameter(Mandatory=$true)][string]$Rpx,
    [Parameter(Mandatory=$true)][string]$Rom,
    [Parameter(Mandatory=$true)][string]$Tools,
    [switch]$Wide
)

$ErrorActionPreference = 'Stop'
$parity = Join-Path $PSScriptRoot 'UWUVCI.Parity\bin\Debug\net10.0\uwuvci-parity.dll'
if (-not (Test-Path $parity)) { throw "Parity tool not built. Run: dotnet build UWUVCI.Parity" }

$ref = @{
    wiiurpxtool = Join-Path $Tools 'wiiurpxtool.exe'
    car = Join-Path $Tools 'ChangeAspectRatio.exe'
    retroinject = Join-Path $Tools 'retroinject.exe'
}
foreach ($t in $ref.Values) { if (-not (Test-Path $t)) { throw "Missing reference tool: $t" } }

$work = Join-Path ([System.IO.Path]::GetTempPath()) ("uwuvci-parity-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $work | Out-Null
try {
    # 1. Decompress with the reference tool (shared input for both sides).
    Write-Host '== wiiurpxtool -d (reference, shared input) =='
    $decompRpx = Join-Path $work 'decompressed.rpx'
    Copy-Item $Rpx $decompRpx
    & $ref.wiiurpxtool -d $decompRpx
    if ($LASTEXITCODE -ne 0) { throw 'wiiurpxtool -d failed' }

    $results = @()

    # 2. ChangeAspectRatio parity (in-place patch).
    Write-Host '== ChangeAspectRatio =='
    $carRefRpx = Join-Path $work 'car_ref.rpx'
    $carMineRpx = Join-Path $work 'car_mine.rpx'
    Copy-Item $decompRpx $carRefRpx
    Copy-Item $decompRpx $carMineRpx
    if ($Wide) { & $ref.car $carRefRpx -w } else { & $ref.car $carRefRpx }
    $ratio = if ($Wide) { 'wide' } else { 'normal' }
    dotnet $parity changeaspectratio $carMineRpx $carMineRpx $ratio | Out-Null
    $results += @{ Name='ChangeAspectRatio'; Ref=$carRefRpx; Mine=$carMineRpx }

    # 3. RetroInject parity.
    Write-Host '== RetroInject =='
    $riRefRpx = Join-Path $work 'ri_ref.rpx'
    $riMineRpx = Join-Path $work 'ri_mine.rpx'
    & $ref.retroinject $decompRpx $Rom $riRefRpx
    dotnet $parity retroinject $decompRpx $Rom $riMineRpx | Out-Null
    $results += @{ Name='RetroInject'; Ref=$riRefRpx; Mine=$riMineRpx }

    Write-Host ''
    Write-Host '--- Results ---'
    $allPass = $true
    foreach ($r in $results) {
        $refHash = (Get-FileHash $r.Ref -Algorithm SHA256).Hash.ToLowerInvariant()
        $mineHash = (Get-FileHash $r.Mine -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($refHash -eq $mineHash) {
            Write-Host ("PASS " + $r.Name + "  " + $refHash)
        } else {
            Write-Host ("FAIL " + $r.Name)
            Write-Host ("  ref:  " + $refHash)
            Write-Host ("  mine: " + $mineHash)
            $allPass = $false
        }
    }

    if (-not $allPass) { Write-Host ''; Write-Host 'PARITY FAILED' ; exit 1 }
    Write-Host ''; Write-Host 'PARITY PASSED'
} finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
