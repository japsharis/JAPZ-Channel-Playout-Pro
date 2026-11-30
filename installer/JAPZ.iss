#define MyAppName "JAPZ Channel Playout Pro V4"
#define MyAppVersion "4.0.0-preview"
[Setup]
AppId={{74EA28E4-31A3-4368-8A88-390B4D86A234}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\JAPZ Channel Playout Pro V4
DefaultGroupName={#MyAppName}
OutputDir=output
OutputBaseFilename=JAPZ-V4-Offline-Setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autodesktop}\JAPZ Playout Pro V4"; Filename: "{app}\JAPZ.Studio.exe"
Name: "{group}\JAPZ Playout Pro V4"; Filename: "{app}\JAPZ.Studio.exe"
[Run]
Filename: "{app}\JAPZ.Studio.exe"; Description: "Launch JAPZ Studio"; Flags: nowait postinstall skipifsilent