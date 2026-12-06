# =============================================================================
#  run.ps1 — запуск проекта в PowerShell.
#  Сначала проверяет пользовательский SDK: в PATH может лежать только runtime.
#  Дополнительные аргументы передаются в dotnet run, например:
#      .\scripts\run.ps1 --urls http://127.0.0.1:5081
# =============================================================================

param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Arguments
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$localDotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"

if (Test-Path $localDotnet) {
    $env:DOTNET_ROOT = Split-Path -Parent $localDotnet
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    $dotnet = $localDotnet
}
elseif (Get-Command dotnet -ErrorAction SilentlyContinue) {
    $dotnet = (Get-Command dotnet).Source
}
else {
    throw "Не найден .NET SDK 8. Установите его: https://dotnet.microsoft.com/download/dotnet/8.0"
}

Set-Location $projectRoot
& $dotnet run --project (Join-Path $projectRoot "Aspnetsda.csproj") --launch-profile http @Arguments
