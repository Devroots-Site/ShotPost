; Inno-Setup-Skript fuer den Windows-Installer. Aufruf ueber src/ShotPost/installer/windows/build.ps1.
; Installiert pro Benutzer (ohne Admin-Rechte) nach %LocalAppData%\Programs\ShotPost.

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
; Die AppId nie aendern: daran erkennt Windows ein Update derselben App.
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
; Benutzerdaten und Debug-Symbole nie ausliefern (build.ps1 prueft das zusaetzlich).
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "settings.json,*.db,*.pdb,install.id"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\ShotPost"; Filename: "{app}\ShotPost.exe"
Name: "{autodesktop}\ShotPost"; Filename: "{app}\ShotPost.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ShotPost.exe"; Description: "{cm:LaunchProgram,ShotPost}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Ohne Marker gilt die naechste Installation als frisch (Einstellungen werden zurueckgesetzt).
Type: files; Name: "{app}\install.id"

[Code]
// install.id nur bei der ersten Installation anlegen; ein Update laesst sie stehen,
// dadurch behaelt die App bei Updates die Einstellungen (siehe InstallationService).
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

// Beim Deinstallieren anbieten, auch Einstellungen und Sync-Verlauf zu loeschen.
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
