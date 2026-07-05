# Overtick publish script - self-contained single-file win-x64 build
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "src\Overtick\Overtick.csproj"
$outDir = Join-Path $root "publish"

Write-Host "Publishing Overtick (win-x64, self-contained, single-file)..." -ForegroundColor Cyan

dotnet publish $project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $outDir

# Copy definitions alongside exe for optional override
$defsSrc = Join-Path $root "tweaks\definitions.json"
$defsDst = Join-Path $outDir "tweaks"
New-Item -ItemType Directory -Force -Path $defsDst | Out-Null
Copy-Item $defsSrc (Join-Path $defsDst "definitions.json") -Force

$exe = Join-Path $outDir "Overtick.exe"
if (Test-Path $exe) {
    $hash = Get-FileHash $exe -Algorithm SHA256
    Write-Host "Published: $exe" -ForegroundColor Green
    Write-Host "SHA256: $($hash.Hash)" -ForegroundColor Gray
} else {
    Write-Error "Publish failed - Overtick.exe not found."
}
