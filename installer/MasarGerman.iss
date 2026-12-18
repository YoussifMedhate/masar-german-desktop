; Inno Setup script for Masar German, for building a single setup.exe on Windows.
; Build: iscc installer\MasarGerman.iss  (after publishing to publish\win-x64)
; The PowerShell installer in this folder does the same job without Inno Setup.

#define AppName "Masar German"
#define AppVersion "1.0.2"
#define AppPublisher "Youssif Medhate"
#define AppExe "Masar.Desktop.exe"

[Setup]
AppId={{9C1E2A55-7F3B-4E1A-9E2D-1A2B3C4D5E6F}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\MasarGerman
DefaultGroupName={#AppName}
OutputBaseFilename=masar-german-setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Open {#AppName}"; Flags: nowait postinstall skipifsilent
