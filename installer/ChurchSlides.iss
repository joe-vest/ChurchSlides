; ChurchSlides installer (C9.6, PLT-001, PLT-009). Compiled by scripts/publish.ps1 with Inno Setup 6:
;   ISCC.exe /DAppVersion=<version> /DSourceDir=<published ChurchSlides folder> /O<publish> /FChurchSlides-<version>-setup
; Per-user (no admin), into %LOCALAPPDATA%\Programs\ChurchSlides, no questions but the desktop shortcut. Running a
; newer (or older) setup updates in place. Uninstall leaves %LOCALAPPDATA%\ChurchSlides and the Library alone.

#ifndef AppVersion
  #error Pass /DAppVersion=<version> (scripts/publish.ps1 does)
#endif
#ifndef SourceDir
  #error Pass /DSourceDir=<published ChurchSlides folder> (scripts/publish.ps1 does)
#endif

; Written once, never changed: it is what makes an update land on the previous install (C9.6 decision 3).
#define AppGuid "9769CC90-A1E1-48A8-986C-1EC432700869"
#define AppExe "ChurchSlides.App.exe"

[Setup]
AppId={{{#AppGuid}}
AppName=ChurchSlides
AppVersion={#AppVersion}
UninstallDisplayName=ChurchSlides
UninstallDisplayIcon={app}\{#AppExe}
PrivilegesRequired=lowest
DefaultDirName={autopf}\ChurchSlides
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
Compression=lzma2
SolidCompression=yes
OutputDir=..\publish
OutputBaseFilename=ChurchSlides-{#AppVersion}-setup
; The single-instance mutex the app holds while it runs (src/ChurchSlides.App/SingleInstance.cs, "Local\" + AppName +
; ".SingleInstance"). Unprefixed, Inno opens it in the session namespace, which is Local\. Keep the two in step.
AppMutex=ChurchSlides.SingleInstance
; Never let Windows' Restart Manager close a running ChurchSlides: a live service must not be closed by an installer.
CloseApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"

[InstallDelete]
; The app keeps nothing in its folder, so an update starts from an empty one: no file of an older version lingers.
Type: filesandordirs; Name: "{app}\*"

[Dirs]
; That delete takes the previous uninstall log with it, so the new log wouldn't count {app} as created by setup and
; uninstall would leave it behind, empty.
Name: "{app}"; Flags: uninsalwaysuninstall

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#SourceDir}\..\Read me first.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\ChurchSlides"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\ChurchSlides"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Start ChurchSlides"; Flags: nowait postinstall skipifsilent
Filename: "{app}\Read me first.txt"; Description: "Open Read me first"; Flags: shellexec nowait postinstall skipifsilent; Check: not IsUpdate
Filename: "{app}\Read me first.txt"; Description: "Open Read me first"; Flags: shellexec nowait postinstall skipifsilent unchecked; Check: IsUpdate

[Code]
var
  Update: Boolean;

function InitializeSetup: Boolean;
begin
  // Read before anything is installed: by the Finish page this install's own entry exists.
  Update := RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{' + '{#AppGuid}' + '}_is1', 'UninstallString');
  Result := True;
end;

function IsUpdate: Boolean;
begin
  Result := Update;
end;
