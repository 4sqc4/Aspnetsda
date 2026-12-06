@echo off
chcp 65001 >nul
setlocal

rem ============================================================================
rem  run.cmd — запуск проекта на Windows.
rem
rem  Скрипт ищет .NET 8 сначала в PATH, затем в пользовательской папке
rem  %USERPROFILE%\.dotnet — именно так SDK часто установлен без прав
rem  администратора и без изменения системного PATH.
rem ============================================================================

rem Сначала проверяем пользовательский SDK: в PATH может лежать только runtime
rem из C:\Program Files\dotnet, который не умеет собирать проекты.
if exist "%USERPROFILE%\.dotnet\sdk" (
    set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
    set "PATH=%USERPROFILE%\.dotnet;%PATH%"
    goto :run
)

where dotnet >nul 2>nul
if %errorlevel%==0 goto :run

echo Не найден .NET SDK 8. Установите его: https://dotnet.microsoft.com/download/dotnet/8.0
exit /b 1

:run
dotnet run --project "%~dp0Aspnetsda.csproj" --launch-profile http %*
