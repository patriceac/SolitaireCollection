#define Name "Solitaire Collection"
#define ExeName "SolitaireCollection.exe"
#ifdef SignedPayload
  #define Payload SignedPayload
#else
  #define Payload AddBackslash(SourcePath) + "..\Release\" + ExeName
#endif
#define ProductVersion GetFileProductVersionString(Payload)

[Setup]
AppId={{A8CD70C5-78A3-48B6-A13D-F249CB48D7E1}
AppName={#Name}
AppVersion={#ProductVersion}
VersionInfoVersion={#GetVersionNumbersString(Payload)}
VersionInfoDescription={#Name} Setup
VersionInfoProductName={#Name}
VersionInfoCompany={#Name}
AppPublisher={#Name}
SetupArchitecture=x64
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#Name}
DisableProgramGroupPage=yes
UninstallDisplayName={#Name}
UninstallDisplayIcon={app}\{#ExeName}
SetupIconFile=..\Desktop\Assets\Solitaire.ico
#ifdef SignedPayload
SignTool=SolitaireAuthenticode
SignedUninstaller=yes
#endif
WizardStyle=modern
WizardSmallImageFile=..\Design\Icon-proposals\01-Classic-spade.png
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=yes
OutputDir=..\Release
OutputBaseFilename=SolitaireCollection-{#ProductVersion}-x64-Setup
Compression=lzma2/fast
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
Type: files; Name: "{autoprograms}\Clover Solitaire.lnk"; Check: UpgradingPreviousName
Type: files; Name: "{autodesktop}\Clover Solitaire.lnk"; Check: UpgradingPreviousName
Type: files; Name: "{app}\CloverSolitaire.exe"; Check: UpgradingPreviousName

[Files]
Source: "{#Payload}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#Name}"; Filename: "{app}\{#ExeName}"
Name: "{autodesktop}\{#Name}"; Filename: "{app}\{#ExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#ExeName}"; Description: "{cm:LaunchProgram,{#Name}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{A8CD70C5-78A3-48B6-A13D-F249CB48D7E1}_is1';

function UpgradingPreviousName: Boolean;
var
  PreviousName, PreviousDir: String;
begin
  Result := RegQueryStringValue(HKCU, UninstallKey, 'DisplayName', PreviousName) and
    (PreviousName = 'Clover Solitaire') and
    RegQueryStringValue(HKCU, UninstallKey, 'InstallLocation', PreviousDir) and
    (CompareText(AddBackslash(PreviousDir), ExpandConstant('{app}\')) = 0);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  OldData, NewData: String;
begin
  if CurStep <> ssPostInstall then Exit;
  OldData := ExpandConstant('{localappdata}\CloverSolitaire');
  NewData := ExpandConstant('{localappdata}\SolitaireCollection');
  if FileExists(OldData + '\library.json') and not DirExists(NewData) then
    if not RenameFile(OldData, NewData) then
      Log('Could not move the saved games. The original folder was preserved.');
end;
