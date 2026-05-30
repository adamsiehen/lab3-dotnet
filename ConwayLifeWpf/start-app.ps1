Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Write-Host "[1/3] Zamykanie starych instancji ConwayLifeWpf..."
Get-Process ConwayLifeWpf -ErrorAction SilentlyContinue | Stop-Process -Force

Write-Host "[2/3] Kompilacja projektu..."
$projectPath = Join-Path $PSScriptRoot "ConwayLifeWpf.csproj"
dotnet build $projectPath | Out-Host

$exePath = Join-Path $PSScriptRoot "bin\Debug\net10.0-windows\ConwayLifeWpf.exe"
if (-not (Test-Path $exePath)) {
    throw "Nie znaleziono pliku EXE: $exePath"
}

Write-Host "[3/3] Uruchamianie aplikacji..."
Start-Process $exePath
Write-Host "Aplikacja uruchomiona."
