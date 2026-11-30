#define MyAppName "JAPZ Channel Playout Pro V3"
#define MyAppVersion "3.0.0-preview"
[Setup]
AppId={{ED6FB4BA-7A29-47CC-84BE-4DA14E27935F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\JAPZ Channel Playout Pro V3
DefaultGroupName={#MyAppName}
OutputDir=output
OutputBaseFilename=JAPZ-V3-Offline-Setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autodesktop}\JAPZ Playout Pro V3"; Filename: "{app}\JAPZ.Studio.exe"
Name: "{group}\JAPZ Playout Pro V3"; Filename: "{app}\JAPZ.Studio.exe"
[Run]
Filename: "{app}\JAPZ.Studio.exe"; Description: "Launch JAPZ Studio"; Flags: nowait postinstall skipifsilent