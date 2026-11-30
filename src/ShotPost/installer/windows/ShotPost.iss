; Inno Setup script for the Windows installer. Invoked via src/ShotPost/installer/windows/build.ps1.
; Installs per user (without admin rights) to %LocalAppData%\Programs\ShotPost.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\obj\publish\win-x64"
#endif
#ifndef OutputDir
  #define OutputDir "..\out"
#endif

[Setup]
; Never change the AppId: Windows uses it to recognize an update of the same app.
AppId={{6F3C2B8E-4D1A-4E7B-9C55-2A9F0D7E1B43}
AppName=ShotPost
AppVersion={#AppVersion}
AppVerName=ShotPost {#AppVersion}
AppPublisher=Devroots
AppPublisherURL=https://github.com/Devroots-Site/ShotPost
DefaultDirName={autopf}\ShotPost
DefaultGroupName=ShotPost
DisableProgramGroupPage=yes
UsePreviousAppDir=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=ShotPost-{#AppVersion}-win-x64-setup
SetupIconFile=..\..\ShotPost.Desktop\Assets\avalonia-logo.ico
UninstallDisplayIcon={app}\ShotPost.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Never ship user data or debug symbols (build.ps1 checks this as well).
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "settings.json,*.db,*.pdb,install.id"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\ShotPost"; Filename: "{app}\ShotPost.exe"
Name: "{autodesktop}\ShotPost"; Filename: "{app}\ShotPost.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ShotPost.exe"; Description: "{cm:LaunchProgram,ShotPost}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Without the marker the next install counts as fresh (settings are reset).
Type: files; Name: "{app}\install.id"

[Code]
// Create install.id only on the first install; an update leaves it in place,
// so the app keeps its settings across updates (see InstallationService).
procedure CurStepChanged(CurStep: TSetupStep);
var
  Marker: String;
begin
  if CurStep = ssPostInstall then
  begin
    Marker := ExpandConstant('{app}\install.id');
    if not FileExists(Marker) then
      SaveStringToFile(Marker,
        GetDateTimeString('yyyymmddhhnnss', #0, #0) + '-' + IntToStr(Random(2147483647)),
        False);
  end;
end;

// On uninstall, offer to delete the settings and sync history as well.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}\ShotPost');
    if DirExists(DataDir) and not UninstallSilent then
      if MsgBox('Sollen auch die Einstellungen und der Sync-Verlauf gelöscht werden?' + #13#10 +
                '(' + DataDir + ')', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(DataDir, True, True, True);
  end;
end;
