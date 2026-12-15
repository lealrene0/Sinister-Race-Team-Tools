; Instalador do Sinister Setup Manager (Inno Setup 6)
; Gerado pelo build.cmd - a versao vem de /DAppVersion=...

#ifndef AppVersion
  #define AppVersion "1.17.0"
#endif
#define AppName "Sinister Setup Manager"
#define AppExe "SinisterSetupManager.exe"

[Setup]
AppId={{549549AC-B494-4341-B331-E98DABF9627D}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Sinister Race Team
; Instala por usuario (sem pedir administrador). O app grava config, catalogo,
; presets e aprendizado na propria pasta do .exe - em Arquivos de Programas
; isso seria bloqueado pelo Windows.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=instalador
OutputBaseFilename=SinisterSetupManager_Setup_{#AppVersion}
SetupIconFile=SinisterSetupManager\Assets\Sinister.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Atualizar por cima NAO apaga config_usuario.json, catalog.json, presets.json e
; aprendizado.json: eles nao fazem parte do pacote.
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
