; Purgo installer (Inno Setup 6).
; Built by CI:  ISCC.exe /DAppVersion=0.1.0 /DSourceDir=<publish folder> /DOutputDir=<out> installer\Purgo.iss
; SourceDir must contain the self-contained publish output of src\Purgo.App (Purgo.exe and friends).

#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif
#ifndef SourceDir
  #define SourceDir "..\out\Purgo"
#endif
#ifndef OutputDir
  #define OutputDir "..\out"
#endif

#define AppName "Purgo"
#define AppPublisher "Opifex Studios"
#define AppExeName "Purgo.exe"

[Setup]
; Never change AppId: Windows uses it to recognise upgrades and the uninstaller.
AppId={{5D23C684-649A-48F6-AED2-35A4A79918AE}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://discord.gg/u6D34HzhQx
AppSupportURL=https://discord.gg/u6D34HzhQx
VersionInfoCompany={#AppPublisher}
VersionInfoProductName={#AppName}
; Installs just for the signed-in account (%LocalAppData%\Programs\Opifex\Purgo), so the installer itself
; never asks for admin rights. Unsigned installers that ask for admin sometimes close silently on their first
; run after SmartScreen's "Run anyway". Purgo.exe still asks for admin when it starts (its manifest).
DefaultDirName={autopf}\Opifex\Purgo
DefaultGroupName=Purgo
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=Purgo-Setup-{#AppVersion}-x64
SetupIconFile=..\src\Purgo.App\Assets\Purgo.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
UsedUserAreasWarning=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 22H2 (build 19045) or newer
MinVersion=10.0.19045
; Purgo holds this mutex while open (Program.cs). Setup and the uninstaller ask you to close Purgo first,
; because a per-user Setup can't close an app that's running as admin.
AppMutex=OpifexPurgoRunning
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Purgo"; Filename: "{app}\{#AppExeName}"; Comment: "Clean up your PC safely"
Name: "{autodesktop}\Purgo"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
; shellexec: Purgo.exe asks for admin, so it must be started through the shell to get Windows' permission prompt.
Filename: "{app}\{#AppExeName}"; Description: "Open Purgo now"; Flags: nowait postinstall skipifsilent shellexec

[Code]
// On uninstall, ask whether to also delete Purgo's data (settings, logs, change history).
// Default is to KEEP it: the change history is what lets a reinstalled Purgo undo earlier changes.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}\Opifex\Purgo');
    if DirExists(DataDir) then
    begin
      if SuppressibleMsgBox(
           'Also delete Purgo''s settings, logs and change history?' + #13#10 + #13#10 +
           'Choose No if you might reinstall Purgo and want to undo changes it made earlier.',
           mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
        DelTree(DataDir, True, True, True);
    end;
  end;
end;

// ---------------------------------------------------------------------------------------------
// Versions before 1.0 installed for all users in Program Files (needing admin). Remove that copy
// first so there's only ever one Purgo. Its uninstaller keeps Purgo's data (settings, change history).
// ---------------------------------------------------------------------------------------------
const
  OldUninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{5D23C684-649A-48F6-AED2-35A4A79918AE}_is1';

function OldUninstallString(var Value: String): Boolean;
begin
  Result := RegQueryStringValue(HKLM64, OldUninstallKey, 'UninstallString', Value)
         or RegQueryStringValue(HKLM32, OldUninstallKey, 'UninstallString', Value);
end;

function OldInstallPresent: Boolean;
begin
  Result := RegKeyExists(HKLM64, OldUninstallKey) or RegKeyExists(HKLM32, OldUninstallKey);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Cmd: String;
  ResultCode, Waited: Integer;
begin
  Result := '';
  if not OldUninstallString(Cmd) then Exit;

  if SuppressibleMsgBox(
       'An older version of Purgo is installed for all users. Setup will remove it first, then install the new one for your account.' + #13#10 + #13#10 +
       'Windows will ask for permission once. Your settings and change history are kept.',
       mbInformation, MB_OKCANCEL, IDOK) <> IDOK then
  begin
    Result := 'Setup stopped, so the older version of Purgo is still installed.';
    Exit;
  end;

  Cmd := RemoveQuotes(Cmd);
  if not ShellExec('runas', Cmd, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
  begin
    Result := 'The older version of Purgo could not be removed (' + SysErrorMessage(ResultCode) + '). Remove it from Settings > Apps, then run this setup again.';
    Exit;
  end;

  // Inno's uninstaller hands off to a temporary copy and returns early, so wait for it to finish.
  Waited := 0;
  while OldInstallPresent and (Waited < 120) do
  begin
    Sleep(500);
    Waited := Waited + 1;
  end;
  if OldInstallPresent then
    Result := 'The older version of Purgo is still being removed. Wait a moment, then run this setup again.';
end;
