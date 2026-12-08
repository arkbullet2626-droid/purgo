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
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 22H2 (build 19045) or newer
MinVersion=10.0.19045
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
; Setup already runs as admin, so start Purgo the same way (no second permission prompt).
Filename: "{app}\{#AppExeName}"; Description: "Open Purgo now"; Flags: nowait postinstall skipifsilent runascurrentuser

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
