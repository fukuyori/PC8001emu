; SPDX-License-Identifier: GPL-3.0-or-later
#ifndef AppVersion
  #error Supply AppVersion using scripts/build-installer.ps1
#endif
#ifndef ReleaseDirectory
  #error Supply ReleaseDirectory using scripts/build-installer.ps1
#endif

[Setup]
AppId={{01EC33A8-1495-43F8-B871-52B70A103BC5}
AppName=PC8001emu
AppVersion={#AppVersion}
AppPublisher=fukuyori
DefaultDirName={localappdata}\Programs\PC8001emu
DefaultGroupName=PC8001emu
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=PC8001emu-{#AppVersion}-windows-x64-setup
LicenseFile=..\LICENSE
UninstallDisplayIcon={app}\PC8001emu.exe
DisableProgramGroupPage=yes
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
#ifdef EnableSigning
SignTool=pc8001
SignedUninstaller=yes
#else
SignedUninstaller=no
#endif

[Files]
; Deliberate allowlist: never package roms, media, temporary files or whole trees.
Source: "{#ReleaseDirectory}\PC8001emu.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\sigma.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\SDL3.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\SDL3-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\pc8001.fs"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\build-app.fs"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\VERSION"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\src\*.fs"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\src\*.tcl"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\vendor\sigma\*.fs"; DestDir: "{app}\vendor\sigma"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\vendor\sigma\LICENSE"; DestDir: "{app}\vendor\sigma"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\vendor\ym2203\*.fs"; DestDir: "{app}\vendor\ym2203"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\vendor\ym2203\README.md"; DestDir: "{app}\vendor\ym2203"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\vendor\ym2203\LICENSE-MIT.txt"; DestDir: "{app}\vendor\ym2203"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\vendor\ym2203\LICENSE-BSD-3-Clause.txt"; DestDir: "{app}\vendor\ym2203"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\tests\*.fs"; DestDir: "{app}\tests"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\tests\*.py"; DestDir: "{app}\tests"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\scripts\*.ps1"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\scripts\*.fs"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\docs\*.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\docs\patches\*.patch"; DestDir: "{app}\docs\patches"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\installer\*.iss"; DestDir: "{app}\installer"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\include\*.fs"; DestDir: "{app}\include"; Flags: ignoreversion skipifsourcedoesntexist
Source: "{#ReleaseDirectory}\licenses\sigma\LICENSE"; DestDir: "{app}\licenses\sigma"; Flags: ignoreversion
Source: "{#ReleaseDirectory}\licenses\sigma\THIRD_PARTY_NOTICES.md"; DestDir: "{app}\licenses\sigma"; Flags: ignoreversion

[Icons]
Name: "{group}\PC8001emu"; Filename: "{app}\PC8001emu.exe"; WorkingDir: "{app}"
Name: "{group}\PC8001emu (Sigma source)"; Filename: "{app}\sigma.exe"; Parameters: """{app}\pc8001.fs"""; WorkingDir: "{app}"
Name: "{group}\Uninstall PC8001emu"; Filename: "{uninstallexe}"
