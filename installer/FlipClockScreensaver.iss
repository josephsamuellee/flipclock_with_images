; Build on Windows, from repo root:
;   dotnet publish .\FlipClockScreensaver\FlipClockScreensaver.csproj -c Release -r win-x64
;
; Compile this script with Inno Setup 6+ (ISCC.exe).

#define MyAppName "Flip Clock Screensaver"
#define MyAppVersion "1.0.0"
#define PublishDir "..\\FlipClockScreensaver\\bin\\Release\\net8.0-windows\\win-x64\\publish"

[Setup]
AppId={{CD8C5F61-3A2B-4B4F-9E1C-2D3E4F5A6070}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=FlipClockScreensaver
DefaultDirName={autopf}\FlipClockScreensaver
DisableProgramGroupPage=yes
OutputDir=.
OutputBaseFilename=FlipClockScreensaverSetup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Dirs]
Name: "c:\images"; Flags: uninsneveruninstall

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PublishDir}\FlipClockScreensaver.exe"; DestDir: "{app}"; DestName: "FlipClockScreensaver.scr"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName} (configure)"; Filename: "{app}\FlipClockScreensaver.scr"; Parameters: "/c"

[Run]
Filename: "{sys}\rundll32.exe"; Parameters: "desk.cpl,InstallScreenSaver {app}\FlipClockScreensaver.scr"; Description: "Open Windows screen saver settings"; Flags: postinstall nowait skipifsilent unchecked
