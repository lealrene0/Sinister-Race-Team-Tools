; ============================================================
; Instalador do Dash Sinister Server
; ============================================================

#define MyAppName "Dash Sinister Server"
#define MyAppVersion "1.1.0"
#define MyAppExeName "DashSinister.Server.exe"

[Setup]
AppId={{32CB6B82-1123-4E03-96F5-9C7F17D2D555}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputBaseFilename=DashSinisterServer_Setup_{#MyAppVersion}
OutputDir=output
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64
SetupIconFile=Sinister.ico
UninstallDisplayIcon={app}\{#MyAppExeName}

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; GroupDescription: "Atalhos adicionais:"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir {#MyAppName} agora"; Flags: nowait postinstall skipifsilent

[Code]
procedure RemoveLegacyInstall(const FolderName: string);
var
  BasePath, UninstPath: string;
  ResultCode: Integer;
begin
  BasePath := ExpandConstant('{autopf}\' + FolderName);
  UninstPath := BasePath + '\unins000.exe';

  if FileExists(UninstPath) then
  begin
    Exec(UninstPath, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end
  else if DirExists(BasePath) then
  begin
    DelTree(BasePath, True, True, True);
  end;
end;

function InitializeSetup(): Boolean;
begin
  RemoveLegacyInstall('Dash Sinister Server');
  RemoveLegacyInstall('DashServer');
  RemoveLegacyInstall('Dash Server');
  RemoveLegacyInstall('MeuDashboardSimRacing');
  RemoveLegacyInstall('DashSinisterServer');
  Result := True;
end;