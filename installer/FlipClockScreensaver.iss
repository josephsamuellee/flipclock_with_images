#define MyAppName "Flip Clock Screensaver"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Flip Clock Screensaver"
#define MyScrName "FlipClockScreensaver.scr"

[Setup]
AppId={{7E11D8A5-060B-476A-9B4C-9E8A99328731}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Flip Clock Screensaver
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=FlipClockScreensaverSetup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyScrName}

[Files]
Source: "..\publish\{#MyScrName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\publish\{#MyScrName}"; DestDir: "{sys}"; Flags: ignoreversion

[Dirs]
Name: "C:\images"; Permissions: users-modify

[Registry]
Root: HKCU; Subkey: "Control Panel\Desktop"; ValueType: string; ValueName: "SCRNSAVE.EXE"; ValueData: "{sys}\{#MyScrName}"
Root: HKCU; Subkey: "Control Panel\Desktop"; ValueType: string; ValueName: "ScreenSaveActive"; ValueData: "1"

[Icons]
Name: "{group}\Open Image Folder"; Filename: "C:\images"
Name: "{group}\Screen Saver Settings"; Filename: "{sys}\rundll32.exe"; Parameters: "shell32.dll,Control_RunDLL desk.cpl,,1"

[Run]
Filename: "{sys}\rundll32.exe"; Parameters: "shell32.dll,Control_RunDLL desk.cpl,,1"; Description: "Open Screen Saver Settings"; Flags: postinstall skipifsilent nowait

[UninstallDelete]
Type: files; Name: "{sys}\{#MyScrName}"
