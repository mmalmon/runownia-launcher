#define AppVersion "1.2.0"
[Setup]
AppId={{00B668C8-1F51-45D1-A3EC-6C12650A81C9}
AppName=Runownia Launcher
AppVersion={#AppVersion}
AppPublisher=Runownia
AppPublisherURL=https://runownia.master-homelab.pl
DefaultDirName={localappdata}\Programs\Runownia
DisableDirPage=no
DefaultGroupName=Runownia
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=Local\RunowniaLauncher
CloseApplications=no
OutputDir=artifacts
OutputBaseFilename=RunowniaSetup-{#AppVersion}-beta
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\RunowniaLauncher.exe
LicenseFile=LICENSE
SetupLogging=yes

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "desktopicon"; Description: "Utwórz skrót na pulpicie"; Flags: unchecked

[Files]
Source: "RunowniaLauncher.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Runownia"; Filename: "{app}\RunowniaLauncher.exe"; WorkingDir: "{app}"
Name: "{group}\Odinstaluj launcher"; Filename: "{uninstallexe}"
Name: "{userdesktop}\Runownia"; Filename: "{app}\RunowniaLauncher.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\RunowniaLauncher.exe"; Description: "Uruchom Runownię"; Flags: nowait postinstall skipifsilent

; No UninstallDelete: downloaded game versions, Config.ini and saves belong to the user.
[Messages]
polish.FinishedLabel=Launcher został zainstalowany. Pierwsze uruchomienie pobierze klienta gry. Odinstalowanie launchera zachowuje pobraną grę i ustawienia w podfolderze .runownia.
