#define MyAppName "FlipClock Images Screen Saver"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "FlipClock Images"
#define MyAppExeName "FlipClockImages.scr"

[Setup]
AppId={{B68F8D6D-A1AB-43AF-9B9D-F90336C15F95}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\FlipClockImages
DefaultGroupName=FlipClock Images
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=FlipClockImagesSetup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={sys}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\bin\x64\Release\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\x64\Release\{#MyAppExeName}"; DestDir: "{sys}"; Flags: ignoreversion

[Dirs]
Name: "C:\images"; Permissions: users-modify

[Registry]
Root: HKCU; Subkey: "Control Panel\Desktop"; ValueType: string; ValueName: "SCRNSAVE.EXE"; ValueData: "{sys}\{#MyAppExeName}"
Root: HKCU; Subkey: "Control Panel\Desktop"; ValueType: string; ValueName: "ScreenSaveActive"; ValueData: "1"

[Icons]
Name: "{group}\Open image folder"; Filename: "explorer.exe"; Parameters: """C:\images"""
Name: "{group}\Screen Saver Settings"; Filename: "{sys}\rundll32.exe"; Parameters: "shell32.dll,Control_RunDLL desk.cpl,,1"

[Run]
Filename: "explorer.exe"; Parameters: """C:\images"""; Description: "Open C:\images"; Flags: postinstall skipifsilent nowait unchecked
Filename: "{sys}\rundll32.exe"; Parameters: "shell32.dll,Control_RunDLL desk.cpl,,1"; Description: "Open Screen Saver Settings"; Flags: postinstall skipifsilent nowait unchecked

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  CurrentSaver: string;
  InstalledSaver: string;
begin
  if CurUninstallStep = usUninstall then
  begin
    InstalledSaver := ExpandConstant('{sys}\{#MyAppExeName}');
    if RegQueryStringValue(HKCU, 'Control Panel\Desktop', 'SCRNSAVE.EXE', CurrentSaver) then
    begin
      if CompareText(CurrentSaver, InstalledSaver) = 0 then
      begin
        RegDeleteValue(HKCU, 'Control Panel\Desktop', 'SCRNSAVE.EXE');
      end;
    end;
  end;
end;
