@echo off
REM ============================================================
REM  SINISTER HEAD TRACKER - gera a versao pra distribuir na equipe
REM  Resultado em dist\:
REM    - SinisterHeadTracker.zip  (extrair e rodar, sem instalar)
REM    - SinisterHeadTracker_Setup_1.0.0.exe (se o Inno Setup 6 estiver instalado)
REM ============================================================
setlocal
cd /d "%~dp0"
set "OUT=%~dp0dist\SinisterHeadTracker"

if not exist "SinisterHeadTracker\opentrack\install\opentrack.exe" (
  echo ERRO: falta SinisterHeadTracker\opentrack\install\opentrack.exe
  pause
  exit /b 1
)

echo Limpando dist...
if exist "%~dp0dist" rmdir /s /q "%~dp0dist"

echo Publicando (self-contained, nao precisa instalar .NET nos PCs da equipe)...
dotnet publish "SinisterHeadTracker\SinisterHeadTracker.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o "%OUT%"
if errorlevel 1 (
  echo ERRO na publicacao.
  pause
  exit /b 1
)

REM Nao levar configuracoes pessoais do OpenTrack (camera escolhida etc.)
if exist "%OUT%\opentrack\install\ini" rmdir /s /q "%OUT%\opentrack\install\ini"
if exist "%OUT%\opentrack\install\globals.ini" del /q "%OUT%\opentrack\install\globals.ini"

echo Gerando zip...
powershell -NoProfile -Command "Compress-Archive -Path '%OUT%' -DestinationPath '%~dp0dist\SinisterHeadTracker.zip' -Force"

set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if exist "%ISCC%" (
  echo Gerando instalador...
  "%ISCC%" "%~dp0Instalador.iss"
) else (
  echo Inno Setup 6 nao encontrado - so o zip foi gerado.
)

echo.
echo PRONTO. Veja a pasta dist\
pause
