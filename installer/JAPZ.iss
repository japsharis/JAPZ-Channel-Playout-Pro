#define MyAppName "JAPZ Channel Playout Pro V6"
#define MyAppVersion "5.0.0-preview"
[Setup]
AppId={{F6325A73-CA2F-44F6-BE18-2F3F44D86B13}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\JAPZ Channel Playout Pro V6
DefaultGroupName={#MyAppName}
OutputDir=output
OutputBaseFilename=JAPZ-V6-Offline-Setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autodesktop}\JAPZ Playout Pro V6"; Filename: "{app}\JAPZ.Studio.exe"
Name: "{group}\JAPZ Playout Pro V6"; Filename: "{app}\JAPZ.Studio.exe"
[Run]
Filename: "{app}\JAPZ.Studio.exe"; Description: "Launch JAPZ Studio"; Flags: nowait postinstall skipifsilent
