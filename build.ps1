param(
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path

function Resolve-DotNet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $candidates = @(
        (Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"),
        "C:\Program Files\dotnet\dotnet.exe"
    )

    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { return $candidate }
    }

    throw "No se encontró el SDK de .NET 8. Instala .NET 8 SDK antes de compilar."
}

$dotnet = Resolve-DotNet
Write-Host "Usando dotnet: $dotnet" -ForegroundColor Cyan

$projectFile = Join-Path $RootDir "src\MouseMover\MouseMover.csproj"
$testProject = Join-Path $RootDir "tests\MouseMover.Tests\MouseMover.Tests.csproj"
$distDir = Join-Path $RootDir "dist"

if (-not $SkipTests) {
    Write-Host "`nEjecutando pruebas automatizadas..." -ForegroundColor Cyan
    & $dotnet test $testProject --configuration Release
    if ($LASTEXITCODE -ne 0) {
        throw "Las pruebas automatizadas fallaron."
    }
}

Write-Host "`nLimpiando carpeta dist..." -ForegroundColor Cyan
if (Test-Path $distDir) {
    Remove-Item -Path $distDir -Recurse -Force
}
New-Item -ItemType Directory -Path $distDir | Out-Null

Write-Host "Publicando MouseMover.exe (Release, win-x64, single-file, self-contained)..." -ForegroundColor Cyan
& $dotnet publish $projectFile `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $distDir `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:PublishTrimmed=false `
    -p:DebugType=none `
    -p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) {
    throw "Error al publicar MouseMover."
}

# Garantizar que dist/ contenga únicamente MouseMover.exe
Get-ChildItem -Path $distDir -File | Where-Object { $_.Name -ne "MouseMover.exe" } | Remove-Item -Force

$exePath = Join-Path $distDir "MouseMover.exe"
if (-not (Test-Path $exePath)) {
    throw "No se generó $exePath"
}

$exeInfo = Get-Item $exePath
$sizeMB = [Math]::Round($exeInfo.Length / 1MB, 2)
Write-Host "`nCompilación completada: $exePath ($sizeMB MB)" -ForegroundColor Green
