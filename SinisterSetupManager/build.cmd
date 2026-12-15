@echo off
setlocal EnableExtensions
rem ==================================================================
rem  Sinister Setup Manager - compila e gera o instalador
rem  Uso:  build.cmd            (versao padrao 1.17.0)
rem        build.cmd 1.18.0     (outra versao)
rem  Saida: instalador\SinisterSetupManager_Setup_<versao>.exe
rem ==================================================================
cd /d "%~dp0"

set "VERSAO=1.17.0"
if not "%~1"=="" set "VERSAO=%~1"
set "PROJ=SinisterSetupManager\SinisterSetupManager.csproj"
set "SAIDA=%~dp0publish"
set "PF86=%ProgramFiles(x86)%"

echo.
echo === Sinister Setup Manager %VERSAO% ===
echo.

echo [1/3] Conferindo o .NET SDK...
where dotnet >nul 2>&1
if errorlevel 1 goto :semDotnet
dotnet --list-sdks | findstr /r "^[89]\. ^1[0-9]\." >nul
if errorlevel 1 goto :semDotnet

echo [2/3] Compilando (Release, win-x64, exe unico com o .NET embutido)...
if exist "%SAIDA%" rmdir /s /q "%SAIDA%"
dotnet publish "%PROJ%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=%VERSAO% -o "%SAIDA%"
if errorlevel 1 goto :falha
if not exist "%SAIDA%\SinisterSetupManager.exe" goto :falha

echo [3/3] Gerando o instalador...
call :acharISCC
if not defined ISCC call :instalarInno
if not defined ISCC goto :semInstalador

"%ISCC%" /Q /DAppVersion=%VERSAO% "SinisterSetupManager.iss"
if errorlevel 1 goto :falha

echo.
echo PRONTO: instalador\SinisterSetupManager_Setup_%VERSAO%.exe
start "" explorer "%~dp0instalador"
goto :fim

:acharISCC
set "ISCC="
if exist "%PF86%\Inno Setup 6\ISCC.exe" set "ISCC=%PF86%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
goto :eof

:instalarInno
where winget >nul 2>&1
if errorlevel 1 goto :eof
echo     Inno Setup nao encontrado - instalando pelo winget (so na primeira vez)...
winget install -e --id JRSoftware.InnoSetup --accept-package-agreements --accept-source-agreements
call :acharISCC
goto :eof

:semDotnet
echo.
echo ERRO: precisa do .NET SDK 8 ou mais novo.
echo Instale com:  winget install Microsoft.DotNet.SDK.8
goto :falhaFim

:semInstalador
echo.
echo O programa foi compilado, mas o Inno Setup nao foi encontrado nem instalado.
echo Instale com:  winget install -e --id JRSoftware.InnoSetup   e rode o build.cmd de novo.
echo O .exe (sem instalador) esta em: %SAIDA%
start "" explorer "%SAIDA%"
goto :fim

:falha
echo.
echo ERRO na compilacao - veja as mensagens acima.
:falhaFim
echo.
pause
exit /b 1

:fim
echo.
pause
exit /b 0
