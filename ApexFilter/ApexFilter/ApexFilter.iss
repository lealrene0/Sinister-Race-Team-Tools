; ================================================================
; Sinister Filter (ApexFilter) — Script de instalador (Inno Setup)
; ================================================================
; Compile com o Inno Setup Compiler: https://jrsoftware.org/isinfo.php
;
; ANTES de compilar este script, publique o app em Release/x64/self-contained.
; Abra um terminal na pasta da SOLUÇÃO (onde está o ApexFilter.slnx) e rode:
;
;   dotnet publish ApexFilter\ApexFilter.csproj -c Release -r win-x64 --self-contained true
;
; Isso gera a pasta referenciada em MyPublishDir abaixo. Coloque este arquivo
; .iss na raiz da solução (mesma pasta do .slnx) antes de compilar.
; ================================================================

#define MyAppName "Sinister Filter"
#define MyAppVersion "1.0"
#define MyAppPublisher "Sinister Race Team"
#define MyAppExeName "ApexFilter.exe"
#define MyPublishDir "ApexFilter\bin\Release\net10.0-windows\win-x64\publish"

[Setup]
; GUID fixo do app — não muda entre versões (garante que updates/desinstalação funcionem certo)
AppId={{8F1B2C3D-4E5F-4A6B-9C7D-1234567890AB}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=installer_output
OutputBaseFilename=SinisterFilter_Setup
Compression=lzma
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\{#MyAppExeName}

; Se seu Inno Setup não tiver esse arquivo de idioma instalado, apague a
; seção [Languages] inteira que ele volta a compilar normal (em inglês).
[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na Área de Trabalho"; GroupDescription: "Atalhos adicionais:"
Name: "startupicon"; Description: "Iniciar automaticamente com o Windows (direto na bandeja)"; GroupDescription: "Atalhos adicionais:"; Flags: unchecked

[Files]
Source: "{#MyPublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: startupicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir {#MyAppName} agora"; Flags: nowait postinstall skipifsilent

[Code]
function VJoyInstalado(): Boolean;
begin
  Result := FileExists(ExpandConstant('{pf}\vJoy\x64\vJoyInterface.dll'));
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and not VJoyInstalado() then
  begin
    MsgBox('O driver vJoy não foi encontrado neste computador.' + #13#10 + #13#10 +
           'O Sinister Filter depende dele para funcionar. Instale o vJoy ' +
           '(https://sourceforge.net/projects/vjoystick/) antes de abrir o programa, ' +
           'se ainda não tiver feito isso.',
           mbInformation, MB_OK);
  end;
end;
