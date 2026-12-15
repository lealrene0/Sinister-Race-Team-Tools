; ============================================================
;  SINISTER HEAD TRACKER - instalador (Inno Setup 6)
;  Gerado pelo Publicar.bat depois do "dotnet publish".
;
;  - A VERSAO vem sozinha do SinisterHeadTracker.exe publicado
;    (= <Version> do .csproj). Pra lancar versao nova: aumente o
;    <Version> no .csproj e rode o Publicar.bat.
;  - ATUALIZACAO AUTOMATICA: mesmo AppId em todas as versoes -> o
;    instalador acha a versao antiga, avisa, fecha o programa se estiver
;    aberto e substitui na MESMA pasta, mantendo as configuracoes.
;  - Instala na pasta do USUARIO (sem pedir administrador): o OpenTrack
;    portatil grava as configuracoes dentro da propria pasta, entao nao
;    pode ficar em "Arquivos de Programas".
; ============================================================
#define AppName "Sinister Head Tracker"
#define AppExeName "SinisterHeadTracker.exe"
#define AppExe AddBackslash(SourcePath) + "dist\SinisterHeadTracker\" + AppExeName

#if !FileExists(AppExe)
  #error "Nao achei dist\SinisterHeadTracker\SinisterHeadTracker.exe - rode o Publicar.bat primeiro."
#endif

#define AppVersion GetVersionNumbersString(AppExe)

[Setup]
; NUNCA mude este AppId: e por ele que uma versao nova acha a antiga.
AppId={{B6F1A0D2-5C3E-4F7A-9E21-6D8C4A1F3B57}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=Sinister Race Team
DefaultDirName={localappdata}\SinisterHeadTracker
UsePreviousAppDir=yes
DisableDirPage=auto
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=dist
OutputBaseFilename=SinisterHeadTracker_Setup_{#AppVersion}
SetupIconFile=SinisterHeadTracker\Assets\Sinister.ico
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
CloseApplications=no
RestartApplications=no

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; limpa os arquivos do programa da versao antiga (dlls que podem ter sumido
; na nova). A pasta opentrack NAO e apagada: la ficam a camera escolhida e
; os ajustes do OpenTrack (os arquivos dele sao sobrescritos pela versao nova).
Type: files; Name: "{app}\*.dll"
Type: files; Name: "{app}\*.json"
Type: files; Name: "{app}\*.pdb"
Type: files; Name: "{app}\{#AppExeName}"
Type: filesandordirs; Name: "{app}\runtimes"

[Files]
Source: "dist\SinisterHeadTracker\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\opentrack\install\ini"
Type: files; Name: "{app}\opentrack\install\globals.ini"
Type: files; Name: "{app}\opentrack\install\portable.txt"

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B6F1A0D2-5C3E-4F7A-9E21-6D8C4A1F3B57}_is1';
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

{ compara "1.2.3.4" com "1.10.0.0": -1 = A menor, 0 = igual, 1 = A maior }
function CompareVersionStr(A, B: String): Integer;
var
  PA, PB, NA, NB: Integer;
begin
  Result := 0;
  while (Result = 0) and ((A <> '') or (B <> '')) do
  begin
    PA := Pos('.', A); PB := Pos('.', B);
    if PA = 0 then begin NA := StrToIntDef(A, 0); A := ''; end
    else begin NA := StrToIntDef(Copy(A, 1, PA - 1), 0); Delete(A, 1, PA); end;
    if PB = 0 then begin NB := StrToIntDef(B, 0); B := ''; end
    else begin NB := StrToIntDef(Copy(B, 1, PB - 1), 0); Delete(B, 1, PB); end;
    if NA < NB then Result := -1
    else if NA > NB then Result := 1;
  end;
end;

{ fecha QUALQUER SinisterHeadTracker aberto (instalado, zip, etc.) e o
  OpenTrack que ele abriu (/T = processo e filhos) }
procedure CloseRunningApp();
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /T /IM {#AppExeName}', '',
       SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Sleep(1500);
end;

function InitializeSetup(): Boolean;
var
  OldVersion: String;
  Cmp: Integer;
begin
  Result := True;
  if RegQueryStringValue(HKCU, UninstallKey, 'DisplayVersion', OldVersion) then
  begin
    Cmp := CompareVersionStr(OldVersion, '{#AppVersion}');
    if Cmp < 0 then
      MsgBox('Encontrei o Sinister Head Tracker ' + OldVersion + ' instalado.' + #13#10#13#10 +
             'Ele vai ser ATUALIZADO para a versão {#AppVersion} automaticamente.' + #13#10 +
             'Se estiver aberto, será fechado. Suas configurações e a câmera escolhida serão mantidas.',
             mbInformation, MB_OK)
    else if Cmp = 0 then
      Result := MsgBox('A versão {#AppVersion} já está instalada.' + #13#10#13#10 +
                       'Deseja reinstalar (reparar)? Suas configurações serão mantidas.',
                       mbConfirmation, MB_YESNO) = IDYES
    else
      Result := MsgBox('Já está instalada uma versão MAIS NOVA (' + OldVersion + ').' + #13#10#13#10 +
                       'Instalar a versão antiga {#AppVersion} por cima dela mesmo assim?',
                       mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseRunningApp();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseRunningApp();
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  { tira o "Iniciar junto com o Windows" se estiver ligado }
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKCU, RunKey, 'SinisterHeadTracker');
end;
