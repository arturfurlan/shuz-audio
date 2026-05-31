; Shuz Audio Installer â€” Inno Setup Script
; Compile with Inno Setup 6+

#define MyAppName "Shuz Audio"
#define MyAppVersion "1.0.1"
#define MyAppPublisher "Shuz Technologies"
#define MyAppURL "https://shuzaudio.vercel.app/"
#define MyAppExeName "Shuz Audio.exe"

[Setup]
AppId={{B3F8D4A2-1C5E-4A9B-8F7D-2E6C3B9A1D5F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=installer_output
OutputBaseFilename=SHUZ_AUDIO_Setup
SetupIconFile=shuzaudio-taskbar-2.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startupentry"; Description: "Start Shuz Audio with Windows"; GroupDescription: "Startup:"

[Files]
Source: "publish\\Shuz Audio.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\\Shuz Audio.pdb"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\shuzaudio.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\shuzaudio-taskbar-2.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "shuzaudio-taskbar-2.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\shuzaudio-taskbar-2.ico"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon; IconFilename: "{app}\shuzaudio-taskbar-2.ico"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startupentry
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Shuz Audio"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\\Shuz Audio\\Settings"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\\Shuz Audio"; Flags: uninsdeletekeyifempty

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C taskkill /F /IM ""Shuz Audio.exe"" >nul 2>&1"; Flags: runhidden

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runascurrentuser

