; Per-user on purpose: ewr.exe keeps backups, its log and database updates beside itself.
#ifndef EngineDir
  #error Pass /DEngineDir=<folder with ewr.exe and database.json>
#endif
#define AppVersion GetVersionNumbersString("build\app\EWR-GUI.exe")

[Setup]
AppId={{6E0F3B52-6C0B-4B0E-9A55-2D1C7E0B8A41}
AppName=EWR - Epson Waste Reset
AppVersion={#AppVersion}
AppPublisher=EWR-GUI
DefaultDirName={localappdata}\Programs\EWR
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; Never let setup end a run that may be writing to a printer: ask for it to be closed instead.
CloseApplications=no
AppMutex=EWR-GUI.Running,EpsonWasteReset.PrinterRun
SetupIconFile=src\icon.ico
UninstallDisplayIcon={app}\EWR-GUI.exe
OutputDir=build
OutputBaseFilename=EWR-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "build\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "{#EngineDir}\ewr.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#EngineDir}\database.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "THIRD-PARTY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\EWR - Epson Waste Reset"; Filename: "{app}\EWR-GUI.exe"
Name: "{autodesktop}\EWR - Epson Waste Reset"; Filename: "{app}\EWR-GUI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\EWR-GUI.exe"; Description: "{cm:LaunchProgram,EWR}"; Flags: nowait postinstall skipifsilent

; The backups folder is left behind: it is what undoes a reset.
[UninstallDelete]
Type: files; Name: "{app}\ewr_trace.log"
Type: files; Name: "{app}\*.anterior"
Type: filesandordirs; Name: "{app}\atualizacao"
