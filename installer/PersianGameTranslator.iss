#define MyAppName "PersianGameTranslator"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "PersianGameTranslator"
#define MyAppExeName "PersianGameTranslator.exe"
#ifndef AppArch
  #error AppArch must be provided (win-x86 or win-x64)
#endif
#ifndef PublishDir
  #define PublishDir "publish"
#endif

[Setup]
AppId={{D9B6F3C1-3E52-4C8A-AF41-7C21C0F2A5D7}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir=..\installer-output
OutputBaseFilename=PersianGameTranslator-Setup-{#AppArch}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\PersianGameTranslator.App\Assets\PersianGameTranslator.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
#if AppArch == "win-x64"
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#else
ArchitecturesAllowed=x86 x64compatible
; The x86 build must stay in the 32-bit Program Files location even on 64-bit Windows.
#endif
SetupLogging=yes
CloseApplications=force
RestartApplications=no
VersionInfoVersion=1.0.0.0
VersionInfoProductName={#MyAppName}
VersionInfoCompany={#MyAppPublisher}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: postinstall nowait skipifsilent
