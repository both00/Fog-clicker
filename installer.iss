#define MyAppName "Fog Clicker"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Fogline"
#define MyAppExeName "FogClicker.exe"

[Setup]
AppId={{A18F7F52-DF70-4D4C-9F2C-0F6C1C4E1000}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Fog Clicker
DefaultGroupName=Fog Clicker
UninstallDisplayIcon={app}\{#MyAppExeName}
OutputDir=installer-output
OutputBaseFilename=Fog-Clicker-Setup-1.0.0
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
DisableProgramGroupPage=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "FogClicker\bin\Release\net8.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Fog Clicker"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\Fog Clicker"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch Fog Clicker"; Flags: postinstall nowait skipifsilent
