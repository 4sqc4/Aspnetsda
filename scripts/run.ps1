# =============================================================================
#  run.ps1 — запуск проекта в PowerShell.
#  Если SDK лежит в %USERPROFILE%\.dotnet и не попал в PATH, скрипт добавит его.
# =============================================================================

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    $localDotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
    if (Test-Path $localDotnet) {
        $env:DOTNET_ROOT = Split-Path -Parent $localDotnet
        $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    }
    else {
        throw "Не найден .NET SDK 8. Установите его: https://dotnet.microsoft.com/download/dotnet/8.0"
    }
}

Set-Location $projectRoot
dotnet run --project (Join-Path $projectRoot "Aspnetsda.csproj") --launch-profile http
