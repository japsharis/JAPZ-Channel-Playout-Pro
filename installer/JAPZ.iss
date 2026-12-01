#define MyAppName "JAPZ Channel Playout Pro V5"
#define MyAppVersion "5.0.0-preview"
[Setup]
AppId={{B0A31CF1-6E9C-4C5B-A42F-55C779E1F503}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\JAPZ Channel Playout Pro V5
DefaultGroupName={#MyAppName}
OutputDir=output
OutputBaseFilename=JAPZ-V5-Offline-Setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autodesktop}\JAPZ Playout Pro V5"; Filename: "{app}\JAPZ.Studio.exe"
Name: "{group}\JAPZ Playout Pro V5"; Filename: "{app}\JAPZ.Studio.exe"
[Run]
Filename: "{app}\JAPZ.Studio.exe"; Description: "Launch JAPZ Studio"; Flags: nowait postinstall skipifsilent