$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "FogClicker\FogClicker.csproj"
$iss = Join-Path $PSScriptRoot "installer.iss"
$publish = Join-Path $PSScriptRoot "FogClicker\bin\Release\net8.0-windows\win-x64\publish"

Write-Host "`n=== FOG CLICKER RELEASE BUILDER ===" -ForegroundColor White
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET 8 SDK not found. Install it from https://dotnet.microsoft.com/download/dotnet/8.0"
}
dotnet publish $project -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

$iscc = @(
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    Write-Host "`nApp published successfully, but Inno Setup 6 is not installed." -ForegroundColor Yellow
    Write-Host "Install Inno Setup 6, then run this script again to create the installer."
    Write-Host "Standalone EXE: $publish\FogClicker.exe"
    exit 0
}
& $iscc $iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup installer build failed." }
Write-Host "`nInstaller created in: $PSScriptRoot\installer-output" -ForegroundColor Green
