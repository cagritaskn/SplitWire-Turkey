; SplitWire-Turkey Setup Script
; Inno Setup 6

; Build with src\build.ps1, which passes the version and the staged folder:
;   ISCC /DMyAppVersion=1.5.8 /DSourceDir=<repo>\dist\stage /O<repo>\dist SplitWire-Turkey-Setup.iss
; Without /DSourceDir the script can still be compiled from inside a staged
; release folder (the old workflow).

#define MyAppName "SplitWire-Turkey"
#ifndef MyAppVersion
  #define MyAppVersion "1.5.9"
#endif
#ifndef SourceDir
  #define SourceDir SourcePath
#endif

; Resolve the bundled .NET Desktop Runtime installers (any patch level of NetMajor;
; build.ps1 passes /DNetMajor from the csproj TargetFramework).
#ifndef NetMajor
  #define NetMajor "8"
#endif
#define NetVer NetMajor + ".0"
#define NetDir AddBackslash(SourceDir) + "Prerequisites\.NET " + NetVer + "\"
#define NetX64Handle FindFirst(NetDir + "windowsdesktop-runtime-" + NetVer + ".*-win-x64.exe", 0)
#if NetX64Handle
  #define NetX64File FindGetFileName(NetX64Handle)
  #expr FindClose(NetX64Handle)
#else
  #error .NET Desktop Runtime x64 installer not found in Prerequisites\.NET <NetMajor>.0
#endif
#define NetX86Handle FindFirst(NetDir + "windowsdesktop-runtime-" + NetVer + ".*-win-x86.exe", 0)
#if NetX86Handle
  #define NetX86File FindGetFileName(NetX86Handle)
  #expr FindClose(NetX86Handle)
#else
  #error .NET Desktop Runtime x86 installer not found in Prerequisites\.NET <NetMajor>.0
#endif
#define MyAppPublisher "SplitWire-Turkey"
#define MyAppURL "https://github.com/cagritaskn/SplitWire-Turkey"
#define MyAppExeName "SplitWire-Turkey.exe"

; Çoklu dil desteği
[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
; Türkçe mesajlar (varsayılan)
turkish.WelcomeLabel2=Bu sihirbaz [name/ver] uygulamasını bilgisayarınıza kuracaktır.%n%n[name], Discord için DPI aşımı ve tünelleme çözümleri sunan bir araçtır.%n%nKuruluma devam etmek için İleri'ye tıklayın.
turkish.ClickInstall=Kuruluma başlamak için Kurulum'a tıklayın.
turkish.ClickNext=Devam etmek için İleri'ye tıklayın.
turkish.AdditionalIcons=Ek simgeler:
turkish.CreateDesktopShortcut=Masaüstünde kısayol oluştur
turkish.CreateQuickLaunchShortcut=Hızlı başlat çubuğunda kısayol oluştur
turkish.LaunchAfterInstall=Kurulum tamamlandıktan sonra SplitWire-Turkey'i çalıştır
turkish.InstallingDotNet=.NET {#NetVer} Runtime kuruluyor...
turkish.UninstallProgress=Kaldırma işlemi devam ediyor...

; İngilizce mesajlar
english.WelcomeLabel2=This wizard will install [name/ver] on your computer.%n%n[name] is a tool that provides DPI bypass and tunneling solutions for Discord.%n%nClick Next to continue with the installation.
english.ClickInstall=Click Install to begin the installation.
english.ClickNext=Click Next to continue.
english.AdditionalIcons=Additional icons:
english.CreateDesktopShortcut=Create a desktop shortcut
english.CreateQuickLaunchShortcut=Create a quick launch shortcut
english.LaunchAfterInstall=Launch SplitWire-Turkey after installation
english.InstallingDotNet=Installing .NET {#NetVer} Runtime...
english.UninstallProgress=Uninstall in progress...

; Rusça mesajlar
russian.WelcomeLabel2=Этот мастер установит [name/ver] на ваш компьютер.%n%n[name] - это инструмент, который предоставляет решения для обхода DPI и туннелирования для Discord.%n%nНажмите Далее, чтобы продолжить установку.
russian.ClickInstall=Нажмите Установить, чтобы начать установку.
russian.ClickNext=Нажмите Далее, чтобы продолжить.
russian.AdditionalIcons=Дополнительные значки:
russian.CreateDesktopShortcut=Создать ярлык на рабочем столе
russian.CreateQuickLaunchShortcut=Создать ярлык в панели быстрого запуска
russian.LaunchAfterInstall=Запустить SplitWire-Turkey после установки
russian.InstallingDotNet=Установка .NET {#NetVer} Runtime...
russian.UninstallProgress=Удаление выполняется...

; İspanyolca mesajlar
spanish.WelcomeLabel2=Este asistente instalará [name/ver] en su computadora.%n%n[name] es una herramienta que proporciona soluciones de bypass DPI y tunelización para Discord.%n%nHaga clic en Siguiente para continuar con la instalación.
spanish.ClickInstall=Haga clic en Instalar para comenzar la instalación.
spanish.ClickNext=Haga clic en Siguiente para continuar.
spanish.AdditionalIcons=Iconos adicionales:
spanish.CreateDesktopShortcut=Crear un acceso directo en el escritorio
spanish.CreateQuickLaunchShortcut=Crear un acceso directo en la barra de inicio rápido
spanish.LaunchAfterInstall=Ejecutar SplitWire-Turkey después de la instalación
spanish.InstallingDotNet=Instalando .NET {#NetVer} Runtime...
spanish.UninstallProgress=Desinstalación en progreso...


[Setup]
; NOTE: The value of AppId uniquely identifies this application.
; Do not use the same AppId value in installers for other applications.
AppId={{06b842bd-739c-4958-841e-b398791dfaf6}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
UsePreviousAppDir=yes
DirExistsWarning=no
LicenseFile=
InfoBeforeFile=
InfoAfterFile=
SourceDir={#SourceDir}
OutputDir=Output
OutputBaseFilename=SplitWire-Turkey-Setup-Windows-{#MyAppVersion}
SetupIconFile=res\splitwire.ico
VersionInfoVersion={#MyAppVersion}
VersionInfoProductVersion={#MyAppVersion}
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible x86
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=commandline
; Dil ayarları
LanguageDetectionMethod=locale
ShowLanguageDialog=yes

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopShortcut}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "quicklaunchicon"; Description: "{cm:CreateQuickLaunchShortcut}"; GroupDescription: "{cm:AdditionalIcons}"; Check: not IsAdminInstallMode

[InstallDelete]
; WireSock 3.8.2.1 replaced the 3.4.8.1 installer; remove the old copy on upgrade.
Type: files; Name: "{app}\res\wiresock-secure-connect-x64-3.4.8.1.exe"

[Files]
Source: "SplitWire-Turkey.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "SplitWire-Turkey.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "SplitWire-Turkey.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "MaterialDesignThemes.Wpf.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "MaterialDesignColors.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "Microsoft.Xaml.Behaviors.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "res\*"; DestDir: "{app}\res"; Flags: ignoreversion recursesubdirs
Source: "Prerequisites\VC_redist.x64.exe"; DestDir: "{app}\Prerequisites"; Flags: ignoreversion
Source: "Prerequisites\Windows.Packet.Filter.3.6.1.1.x64.msi"; DestDir: "{app}\Prerequisites"; Flags: ignoreversion
; .NET Framework Runtime Installers
Source: "Prerequisites\.NET {#NetVer}\{#NetX64File}"; DestDir: "{tmp}"; DestName: "windowsdesktop-runtime-{#NetVer}-win-x64.exe"; Flags: deleteafterinstall; Check: Is64BitInstallMode
Source: "Prerequisites\.NET {#NetVer}\{#NetX86File}"; DestDir: "{tmp}"; DestName: "windowsdesktop-runtime-{#NetVer}-win-x86.exe"; Flags: deleteafterinstall; Check: not Is64BitInstallMode

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\SplitWire-Turkey'i Kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: quicklaunchicon

[Registry]
Root: HKCU; Subkey: "SOFTWARE\SplitWire-Turkey"; ValueType: string; ValueName: "InstallPath"; ValueData: "{app}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "SOFTWARE\SplitWire-Turkey"; ValueType: string; ValueName: "Version"; ValueData: "{#MyAppVersion}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "SOFTWARE\SplitWire-Turkey"; ValueType: string; ValueName: "Language"; ValueData: "{code:GetLanguageCode}"; Flags: uninsdeletekey

[Run]
; Install .NET {#NetVer} Runtime if not present
Filename: "{tmp}\windowsdesktop-runtime-{#NetVer}-win-x64.exe"; Parameters: "/install /quiet /norestart"; StatusMsg: "{cm:InstallingDotNet}"; Flags: runhidden; Check: Is64BitInstallMode and not IsDotNetDetected
Filename: "{tmp}\windowsdesktop-runtime-{#NetVer}-win-x86.exe"; Parameters: "/install /quiet /norestart"; StatusMsg: "{cm:InstallingDotNet}"; Flags: runhidden; Check: not Is64BitInstallMode and not IsDotNetDetected
; Launch application after installation (with admin privileges)
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchAfterInstall}"; Flags: nowait postinstall skipifsilent runascurrentuser

[Code]
// Global değişkenler
var
  UninstallLanguage: String;
  // Programs that run from {app} and lock their files during an upgrade
  TunWasRunning, ByeDPIWasRunning, ProxiFyreWasRunning: Boolean;

// Forward declarations
function IsServiceInstalled(ServiceName: String): Boolean; forward;
function StopAndRemoveService(ServiceName: String): Boolean; forward;
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep); forward;

function IsDotNetDetected: Boolean;
var
  InstallPath: String;
  Key: String;
  Version: String;
  DisplayName: String;
  SubKeyNames: TArrayOfString;
  I: Integer;
begin
  Result := False;
  
  // Check for .NET {#NetVer} Desktop Runtime by enumerating uninstall keys
  Key := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall';
  
  // Check in 64-bit registry
  if RegGetSubkeyNames(HKLM, Key, SubKeyNames) then
  begin
    for I := 0 to GetArrayLength(SubKeyNames) - 1 do
    begin
      if RegQueryStringValue(HKLM, Key + '\' + SubKeyNames[I], 'DisplayName', DisplayName) then
      begin
        // Check if it's .NET {#NetVer} Desktop Runtime
        if (Pos('Microsoft Windows Desktop Runtime - {#NetVer}', DisplayName) > 0) or
           (Pos('Microsoft Windows Desktop Runtime {#NetVer}', DisplayName) > 0) then
        begin
          if RegQueryStringValue(HKLM, Key + '\' + SubKeyNames[I], 'DisplayVersion', Version) then
          begin
            if Pos('{#NetVer}', Version) = 1 then
            begin
              Result := True;
              Exit;
            end;
          end;
        end;
      end;
    end;
  end;
  
  // Check in WOW6432Node (32-bit on 64-bit systems)
  if Is64BitInstallMode then
  begin
    Key := 'SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall';
    if RegGetSubkeyNames(HKLM, Key, SubKeyNames) then
    begin
      for I := 0 to GetArrayLength(SubKeyNames) - 1 do
      begin
        if RegQueryStringValue(HKLM, Key + '\' + SubKeyNames[I], 'DisplayName', DisplayName) then
        begin
          if (Pos('Microsoft Windows Desktop Runtime - {#NetVer}', DisplayName) > 0) or
             (Pos('Microsoft Windows Desktop Runtime {#NetVer}', DisplayName) > 0) then
          begin
            if RegQueryStringValue(HKLM, Key + '\' + SubKeyNames[I], 'DisplayVersion', Version) then
            begin
              if Pos('{#NetVer}', Version) = 1 then
              begin
                Result := True;
                Exit;
              end;
            end;
          end;
        end;
      end;
    end;
  end;
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  
  // Check if .NET {#NetVer} is installed
  if not IsDotNetDetected then
  begin
    // MsgBox('.NET {#NetVer} Desktop Runtime, SplitWire-Turkey için gereklidir.' + #13#10 + 
          // 'Kurulum programı şimdi .NET {#NetVer} Desktop Runtime''ı otomatik olarak kuracaktır.', 
          // mbInformation, MB_OK);
  end;
end;

function InitializeUninstall(): Boolean;
var
  LanguageCode: String;
begin
  Result := True;
  
  // Varsayılan dil
  UninstallLanguage := 'TR';
  
  // Registry'den dil kodunu oku
  if RegQueryStringValue(HKCU, 'SOFTWARE\SplitWire-Turkey', 'Language', LanguageCode) then
  begin
    UninstallLanguage := LanguageCode;
  end;
end;

function GetLanguageCode(Param: String): String;
begin
  // Seçilen dile göre dil kodunu döndür
  case ActiveLanguage of
    'turkish': Result := 'TR';
    'english': Result := 'EN';
    'russian': Result := 'RU';
    'spanish': Result := 'ES';
  else
    Result := 'TR'; // Varsayılan olarak Türkçe
  end;
end;

function GetUninstallLanguage(): String;
begin
  // Uninstaller için dil kodunu döndür
  Result := UninstallLanguage;
end;

function IsProcessRunning(const ExeName: String): Boolean;
var
  ResultCode: Integer;
begin
  // tasklist | find returns 0 when the process is listed; runs hidden (no console window).
  Result := Exec(ExpandConstant('{cmd}'), '/C tasklist /NH /FI "IMAGENAME eq ' + ExeName + '" | find /I "' + ExeName + '"',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

procedure RunHiddenWait(const FileName, Params: String);
var
  ResultCode: Integer;
begin
  Exec(FileName, Params, '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Log(FileName + ' ' + Params + ' -> ' + IntToStr(ResultCode));
end;

// sing-box (TUN), ciadpi (ByeDPI) and ProxiFyre run from {app}\res and keep their files locked,
// so an upgrade failed with "file in use" while they were running. They are stopped here and
// started again after the files are replaced, so the bypass keeps working after the upgrade.
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  TunWasRunning := IsProcessRunning('sing-box.exe');
  ByeDPIWasRunning := IsProcessRunning('ciadpi.exe');
  ProxiFyreWasRunning := IsProcessRunning('ProxiFyre.exe');
  if TunWasRunning then
  begin
    RunHiddenWait('schtasks.exe', '/End /TN "SplitWire-Turkey TUN"');
    RunHiddenWait('taskkill.exe', '/F /IM sing-box.exe');
  end;
  if ProxiFyreWasRunning then
  begin
    RunHiddenWait('sc.exe', 'stop ProxiFyreService');
    RunHiddenWait('taskkill.exe', '/F /IM ProxiFyre.exe');
  end;
  if ByeDPIWasRunning then
  begin
    RunHiddenWait('sc.exe', 'stop ByeDPI');
    RunHiddenWait('taskkill.exe', '/F /IM ciadpi.exe');
  end;
  Sleep(1500);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    if ByeDPIWasRunning then RunHiddenWait('sc.exe', 'start ByeDPI');
    if ProxiFyreWasRunning then RunHiddenWait('sc.exe', 'start ProxiFyreService');
    if TunWasRunning then RunHiddenWait('schtasks.exe', '/Run /TN "SplitWire-Turkey TUN"');
  end;
  if CurStep = ssInstall then
  begin
    // %LOCALAPPDATA%\SplitWire-Turkey is no longer deleted here: services of older versions still
    // run from it, and the app moves those files to %ProgramData%\SplitWire-Turkey (admin-only)
    // on its first start without stopping the bypass. Logs and user profiles stay there.
    Log('=== Kurulum öncesi temizlik işlemi başlatılıyor ===');
    Log('=== Kurulum öncesi temizlik işlemi tamamlandı ===');
  end;
end;



function IsServiceInstalled(ServiceName: String): Boolean;
var
  ResultCode: Integer;
begin
  Result := False;
  // UI'yi güncelle (işlem öncesi)
  try
    if Assigned(WizardForm) then
      Sleep(100);
  except
  end;
  // 5 saniye timeout ile hizmet sorgula
  if Exec('sc', 'query ' + ServiceName, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    Result := (ResultCode = 0);
  end;
  // UI'yi güncelle (işlem sonrası)
  try
    if Assigned(WizardForm) then
    begin
      Sleep(100);
      Sleep(50);
    end;
  except
  end;
end;

function StopAndRemoveService(ServiceName: String): Boolean;
var
  ResultCode: Integer;
begin
  Result := False;
  
  try
    // UI'yi güncelle (işlem öncesi)
    try
      if Assigned(WizardForm) then
        Sleep(100);
    except
    end;
    // Hizmeti durdur (5 saniye timeout)
    if Exec('sc', 'stop ' + ServiceName, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    begin
      // UI'yi güncelle
      try
        if Assigned(WizardForm) then
        begin
          Sleep(100);
          Sleep(100);
        end;
      except
      end;
      // Hizmeti kaldır (5 saniye timeout)
      if Exec('sc', 'delete ' + ServiceName, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      begin
        Result := True;
      end;
      // UI'yi güncelle
      try
        if Assigned(WizardForm) then
        begin
          Sleep(100);
          Sleep(100);
        end;
      except
      end;
    end;
  except
    // Hata durumunda false döndür
    Result := False;
  end;
end;

// Stops and deletes a service if it exists, with logging.
procedure RemoveServiceIfPresent(ServiceName: String);
begin
  if IsServiceInstalled(ServiceName) then
  begin
    if StopAndRemoveService(ServiceName) then
      Log(ServiceName + ' hizmeti basariyla kaldirildi')
    else
      Log('Uyari: ' + ServiceName + ' hizmeti kaldirilamadi');
  end
  else
    Log(ServiceName + ' hizmeti zaten yuklu degil');
end;

// Splits a registry uninstall command line into the program and its arguments.
procedure SplitUninstallCommand(const Cmd: String; var FileName, Params: String);
var
  S: String;
  P: Integer;
begin
  S := Trim(Cmd);
  FileName := '';
  Params := '';
  if S = '' then Exit;
  if S[1] = '"' then
  begin
    Delete(S, 1, 1);
    P := Pos('"', S);
    if P = 0 then Exit;
    FileName := Copy(S, 1, P - 1);
    Params := Trim(Copy(S, P + 1, Length(S)));
  end
  else
  begin
    P := Pos('.exe', Lowercase(S));
    if P = 0 then Exit;
    FileName := Copy(S, 1, P + 3);
    Params := Trim(Copy(S, P + 4, Length(S)));
  end;
end;

// Uninstalls every WireSock product listed under one Uninstall root, using the
// product's own quiet uninstall command (#220). Runs nothing when none is installed,
// so the WireSock setup screen can no longer appear during our uninstall.
procedure UninstallWireSockFromRoot(RootKey: Integer);
var
  Names: TArrayOfString;
  I, P: Integer;
  Key, DisplayName, Cmd, FileName, Params, ProductCode: String;
  SysComp: Cardinal;
  ResultCode: Integer;
begin
  if not RegGetSubkeyNames(RootKey, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall', Names) then Exit;
  for I := 0 to GetArrayLength(Names) - 1 do
  begin
    Key := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\' + Names[I];
    if not RegQueryStringValue(RootKey, Key, 'DisplayName', DisplayName) then Continue;
    if Pos('wiresock', Lowercase(DisplayName)) <> 1 then Continue;
    if RegQueryDWordValue(RootKey, Key, 'SystemComponent', SysComp) and (SysComp = 1) then Continue;

    FileName := '';
    Params := '';
    if RegQueryStringValue(RootKey, Key, 'QuietUninstallString', Cmd) and (Trim(Cmd) <> '') then
      SplitUninstallCommand(Cmd, FileName, Params)
    else if RegQueryStringValue(RootKey, Key, 'UninstallString', Cmd) then
    begin
      P := Pos('{', Cmd);
      if (Pos('msiexec', Lowercase(Cmd)) > 0) and (P > 0) then
      begin
        ProductCode := Copy(Cmd, P, 38);
        FileName := 'msiexec.exe';
        Params := '/x ' + ProductCode + ' /qn /norestart';
      end
      else if Pos('/uninstall', Lowercase(Cmd)) > 0 then
      begin
        SplitUninstallCommand(Cmd, FileName, Params);
        Params := Params + ' /quiet /norestart';
      end;
    end;

    if FileName = '' then
    begin
      Log('WireSock kaldirma komutu bulunamadi: ' + DisplayName);
      Continue;
    end;
    Log('WireSock kaldiriliyor: ' + DisplayName + ' -> ' + FileName + ' ' + Params);
    if Exec(FileName, Params, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      Log('WireSock kaldirma sonucu: ' + IntToStr(ResultCode))
    else
      Log('Uyari: WireSock kaldirilamadi: ' + SysErrorMessage(ResultCode));
  end;
end;

procedure UninstallInstalledWireSock;
begin
  if IsWin64 then
    UninstallWireSockFromRoot(HKLM64);
  UninstallWireSockFromRoot(HKLM32);
end;

// Services/tasks that newer versions create but older uninstallers did not know about.
procedure RemoveNewerServicesAndTasks();
var
  ResultCode: Integer;
begin
  Log('=== Ek hizmetler ve gorevler kaldiriliyor ===');
  // Zapret2 and DnsCrypt-Proxy
  RemoveServiceIfPresent('zapret2');
  RemoveServiceIfPresent('dnscrypt-proxy');
  // (WireSock 3.x services are removed by its own uninstaller in stage 4;
  //  leftovers are cleaned up right after it.)
  // Other WinDivert driver names used by zapret builds
  RemoveServiceIfPresent('WinDivert14');
  RemoveServiceIfPresent('monkey');
  // WireSock repeater scheduled task
  if Exec('schtasks', '/delete /tn "WireSockRefresh" /f', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log('WireSockRefresh gorevi silme sonucu: ' + IntToStr(ResultCode));
  // TUN (sing-box) startup task and its process
  if Exec('schtasks', '/end /tn "SplitWire-Turkey TUN"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log('TUN gorevi durdurma sonucu: ' + IntToStr(ResultCode));
  if Exec('schtasks', '/delete /tn "SplitWire-Turkey TUN" /f', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log('TUN gorevi silme sonucu: ' + IntToStr(ResultCode));
  Exec('taskkill', '/F /IM sing-box.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

// Removes the Drover files SplitWire-Turkey installed in every Discord flavour:
// - Drover 0.10+ replaces the root launcher (Discord.exe -> drover-launcher.bin copy, original kept
//   as Discord_orig.exe) and injects version.dll into Phoenix/app-* processes. Restore the original
//   launcher and delete the root Drover files (version.dll, drover.ini, drover-packet.bin,
//   drover-launcher.bin; drover.dll is the legacy SplitWire shim file).
// - Classic Electron clients also get version.dll, drover.ini, drover-packet.bin (and the legacy
//   drover.dll) next to their exe in app-* folders; clean those up as well.
procedure RemoveDroverFiles();
var
  Roots: array[0..2] of String;
  ExeNames: array[0..2] of String;
  I, J: Integer;
  FindRec: TFindRec;
  RootDir, AppDir, RootExe, OrigPath, RootExePath: String;
begin
  Roots[0] := ExpandConstant('{localappdata}\Discord');
  Roots[1] := ExpandConstant('{localappdata}\DiscordPTB');
  Roots[2] := ExpandConstant('{localappdata}\DiscordCanary');
  ExeNames[0] := 'Discord.exe';
  ExeNames[1] := 'DiscordCanary.exe';
  ExeNames[2] := 'DiscordPTB.exe';
  for I := 0 to 2 do
  begin
    RootDir := Roots[I];
    if DirExists(RootDir) then
    begin
      RootExe := 'Discord.exe';
      for J := 0 to 2 do
        if FileExists(RootDir + '\' + ExeNames[J]) then
        begin
          RootExe := ExeNames[J];
          Break;
        end;
      if not FileExists(RootDir + '\' + RootExe) then
      begin
        if Pos('\DiscordPTB', RootDir) > 0 then
          RootExe := 'DiscordPTB.exe'
        else if Pos('\DiscordCanary', RootDir) > 0 then
          RootExe := 'DiscordCanary.exe';
      end;
      RootExePath := RootDir + '\' + RootExe;
      OrigPath := RootDir + '\Discord_orig.exe';

      // Drover shim'i kok baslaticinin yerine konmussa orijinal baslaticiyi geri yukle.
      if FileExists(OrigPath) then
      begin
        if FileExists(RootExePath) then
          DeleteFile(RootExePath);
        if RenameFile(OrigPath, RootExePath) then
          Log('Orijinal Discord baslaticisi geri yuklendi: ' + RootExePath)
        else
          Log('Uyari: Orijinal Discord baslaticisi geri yuklenemedi: ' + OrigPath);
      end;

      if DeleteFile(RootDir + '\drover-launcher.bin') then Log('Silindi: ' + RootDir + '\drover-launcher.bin');
      if DeleteFile(RootDir + '\version.dll') then Log('Silindi: ' + RootDir + '\version.dll');
      if DeleteFile(RootDir + '\drover.ini') then Log('Silindi: ' + RootDir + '\drover.ini');
      if DeleteFile(RootDir + '\drover-packet.bin') then Log('Silindi: ' + RootDir + '\drover-packet.bin');
      if DeleteFile(RootDir + '\drover.dll') then Log('Silindi: ' + RootDir + '\drover.dll');

      if FindFirst(RootDir + '\app-*', FindRec) then
      begin
        try
          repeat
            if FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0 then
            begin
              AppDir := RootDir + '\' + FindRec.Name;
              if FileExists(AppDir + '\drover.ini') or FileExists(AppDir + '\version.dll') or FileExists(AppDir + '\drover.dll') then
              begin
                DeleteFile(AppDir + '\version.dll');
                DeleteFile(AppDir + '\drover.dll');
                DeleteFile(AppDir + '\drover.ini');
                DeleteFile(AppDir + '\drover-packet.bin');
                Log('Drover dosyalari silindi: ' + AppDir);
              end;
            end;
          until not FindNext(FindRec);
        finally
          FindClose(FindRec);
        end;
      end;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
  LocalAppDataPath: String;
  SplitWireTurkeyPath: String;
  ResetDNSScriptPath: String;
  WireSockUninstallPath: String;
  WireSockMSIPath: String;
  UninstallLogPath: String;
  AppPath: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    // Kaldırma log dosyası yolu
    UninstallLogPath := ExpandConstant('{app}') + '\unins000.log';
    
    // İlerleme çubuğunu başlat ve status mesajını göster
    try
      if Assigned(WizardForm) then
      begin
        if Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 0;
          WizardForm.ProgressGauge.Style := npbstNormal;
          WizardForm.ProgressGauge.Max := 100;
        end;
        // Status mesajını göster
        if Assigned(WizardForm.StatusLabel) then
        begin
          WizardForm.StatusLabel.Caption := CustomMessage('UninstallProgress');
        end;
        Sleep(100);
        Sleep(50);
      end;
    except
      // Progress bar mevcut değilse devam et
    end;
    
    // Dil bilgisini log'a yaz
    Log('Uninstaller dili: ' + UninstallLanguage);
    
    // 1. Aşama: Hizmetleri kaldır (İlerleme: %20)
    Log('=== 1. AŞAMA: Hizmetler kaldırılıyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 5;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // WireSock hizmetini kaldır
    if IsServiceInstalled('wiresock-client-service') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 7;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('wiresock-client-service') then
      begin
        Log('Uyarı: WireSock hizmeti kaldırılamadı');
      end
      else
      begin
        Log('WireSock hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('WireSock hizmeti zaten yüklü değil');
    end;

    // ByeDPI hizmetini kaldır
    if IsServiceInstalled('byedpi') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 9;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('byedpi') then
      begin
        Log('Uyarı: ByeDPI hizmeti kaldırılamadı');
      end
      else
      begin
        Log('ByeDPI hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('ByeDPI hizmeti zaten yüklü değil');
    end;

    // ProxiFyre hizmetini kaldır
    if IsServiceInstalled('ProxiFyreService') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 11;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('ProxiFyreService') then
      begin
        Log('Uyarı: ProxiFyre hizmeti kaldırılamadı');
      end
      else
      begin
        Log('ProxiFyre hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('ProxiFyre hizmeti zaten yüklü değil');
    end;

    // WinWS1 hizmetini kaldır
    if IsServiceInstalled('winws1') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 13;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('winws1') then
      begin
        Log('Uyarı: WinWS1 hizmeti kaldırılamadı');
      end
      else
      begin
        Log('WinWS1 hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('WinWS1 hizmeti zaten yüklü değil');
    end;

    // WinWS2 hizmetini kaldır
    if IsServiceInstalled('winws2') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 15;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('winws2') then
      begin
        Log('Uyarı: WinWS2 hizmeti kaldırılamadı');
      end
      else
      begin
        Log('WinWS2 hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('WinWS2 hizmeti zaten yüklü değil');
    end;

    // Zapret hizmetini kaldır
    if IsServiceInstalled('zapret') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 17;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('zapret') then
      begin
        Log('Uyarı: Zapret hizmeti kaldırılamadı');
      end
      else
      begin
        Log('Zapret hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('Zapret hizmeti zaten yüklü değil');
    end;

    // GoodbyeDPI hizmetini kaldır
    if IsServiceInstalled('GoodbyeDPI') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 19;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('GoodbyeDPI') then
      begin
        Log('Uyarı: GoodbyeDPI hizmeti kaldırılamadı');
      end
      else
      begin
        Log('GoodbyeDPI hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('GoodbyeDPI hizmeti zaten yüklü değil');
    end;

    // WinDivert hizmetini kaldır (en son)
    if IsServiceInstalled('WinDivert') then
    begin
      try
        if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
        begin
          WizardForm.ProgressGauge.Position := 20;
          Sleep(100);
        Sleep(50);
        end;
      except
      end;
      if not StopAndRemoveService('WinDivert') then
      begin
        Log('Uyarı: WinDivert hizmeti kaldırılamadı');
      end
      else
      begin
        Log('WinDivert hizmeti başarıyla kaldırıldı');
      end;
    end
    else
    begin
      Log('WinDivert hizmeti zaten yüklü değil');
    end;

    RemoveNewerServicesAndTasks();
    RemoveDroverFiles();

    Log('1. Aşama tamamlandı - İlerleme: %20');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 20;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 1.5. Aşama: WebCord.exe sürecini sonlandır
    Log('=== 1.5. AŞAMA: WebCord.exe süreçleri sonlandırılıyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 25;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    try
      if Exec('taskkill', '/F /IM webcord.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      begin
        if ResultCode = 0 then
        begin
          Log('WebCord.exe süreçleri başarıyla sonlandırıldı');
        end
        else
        begin
          Log('WebCord.exe süreçleri bulunamadı veya zaten sonlandırılmış (kod: ' + IntToStr(ResultCode) + ')');
        end;
      end
      else
      begin
        Log('Uyarı: WebCord.exe süreçleri sonlandırılamadı');
      end;
    except
      Log('HATA: WebCord.exe süreçleri sonlandırma sırasında exception oluştu');
    end;
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    
    // Kısa bir bekleme süresi ekle (süreçlerin tamamen sonlanması için)
    Sleep(1000);
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    
    Log('1.5. Aşama tamamlandı - İlerleme: %30');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 30;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 2. Aşama: %localappdata%/SplitWire-Turkey klasörünü sil (İlerleme: %40)
    Log('=== 2. AŞAMA: SplitWire-Turkey klasörü siliniyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 35;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    LocalAppDataPath := ExpandConstant('{localappdata}');
    SplitWireTurkeyPath := LocalAppDataPath + '\SplitWire-Turkey';
    
    if DirExists(SplitWireTurkeyPath) then
    begin
      if DelTree(SplitWireTurkeyPath, True, True, True) then
      begin
        Log('SplitWire-Turkey klasörü başarıyla silindi');
      end
      else
      begin
        Log('Uyarı: SplitWire-Turkey klasörü silinemedi');
      end;
    end
    else
    begin
      Log('SplitWire-Turkey klasörü bulunamadı');
    end;

    // Service files (Zapret, Zapret2, GoodbyeDPI, dnscrypt-proxy, sing-box config)
    if DirExists(ExpandConstant('{commonappdata}\SplitWire-Turkey')) then
    begin
      if DelTree(ExpandConstant('{commonappdata}\SplitWire-Turkey'), True, True, True) then
        Log('ProgramData\SplitWire-Turkey klasörü silindi')
      else
        Log('Uyarı: ProgramData\SplitWire-Turkey klasörü silinemedi');
    end;

    Log('2. Aşama tamamlandı - İlerleme: %40');
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 40;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 2.5. Aşama: WebCord masaüstü kısayolunu kaldır
    Log('=== 2.5. AŞAMA: WebCord masaüstü kısayolu kaldırılıyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 42;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // Kullanıcı masaüstü klasörü
    if FileExists(ExpandConstant('{userdesktop}\WebCord.lnk')) then
    begin
      if DeleteFile(ExpandConstant('{userdesktop}\WebCord.lnk')) then
      begin
        Log('WebCord.lnk kullanıcı masaüstünden başarıyla kaldırıldı');
      end
      else
      begin
        Log('Uyarı: WebCord.lnk kullanıcı masaüstünden kaldırılamadı');
      end;
    end
    else
    begin
      Log('WebCord.lnk kullanıcı masaüstünde bulunamadı');
    end;
    
    // Ortak masaüstü klasörü
    if FileExists(ExpandConstant('{commondesktop}\WebCord.lnk')) then
    begin
      if DeleteFile(ExpandConstant('{commondesktop}\WebCord.lnk')) then
      begin
        Log('WebCord.lnk ortak masaüstünden başarıyla kaldırıldı');
      end
      else
      begin
        Log('Uyarı: WebCord.lnk ortak masaüstünden kaldırılamadı');
      end;
    end
    else
    begin
      Log('WebCord.lnk ortak masaüstünde bulunamadı');
    end;
    
    Log('2.5. Aşama tamamlandı - İlerleme: %45');
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 45;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 3. Aşama: reset_dns_settings.bat çalıştır (İlerleme: %60)
    Log('=== 3. AŞAMA: DNS ayarları sıfırlanıyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 50;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    ResetDNSScriptPath := ExpandConstant('{app}') + '\res\reset_dns_settings.bat';
    if FileExists(ResetDNSScriptPath) then
    begin
      try
        if Exec(ResetDNSScriptPath, '', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
        begin
          Log('DNS ayarları başarıyla sıfırlandı');
        end
        else
        begin
          Log('Uyarı: DNS sıfırlama scripti çalıştırılamadı');
        end;
      except
        Log('HATA: DNS sıfırlama scripti çalıştırma sırasında exception oluştu');
      end;
    end
    else
    begin
      Log('Uyarı: DNS sıfırlama scripti bulunamadı');
    end;

    Log('3. Aşama tamamlandı - İlerleme: %60');
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 60;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 4. Aşama: kurulu WireSock sürümlerini sessiz kaldır (İlerleme: %80)
    Log('=== 4. AŞAMA: WireSock kaldırılıyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 70;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // Installed WireSock products (any version) are removed with their own quiet
    // uninstall command; the bundled installer is no longer run here (#220).
    UninstallInstalledWireSock;
    // Leftover WireSock 3.x services (e.g. product uninstall failed or was missing)
    RemoveServiceIfPresent('WireSockConnectService');
    RemoveServiceIfPresent('WireSockAppService');

    Log('4. Aşama tamamlandı - İlerleme: %80');
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 80;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 5. Aşama: WireSock 1.4.7.1'i sessiz kaldır (İlerleme: %100)
    Log('=== 5. AŞAMA: WireSock 1.4.7.1 kaldırılıyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 85;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // WireSock 1.4.7.1 (MSI) is also an Uninstall entry, so stage 4 already handled it.
    Log('WireSock 1.4.7.1: 4. asamada kayit uzerinden kaldirildi (kuruluysa)');

    Log('5. Aşama tamamlandı - İlerleme: %100');
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 90;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    // 6. Aşama: Program Files klasörünü tamamen sil
    Log('=== 6. AŞAMA: Program Files klasörü siliniyor ===');
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 95;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    
    AppPath := ExpandConstant('{app}');
    
    if DirExists(AppPath) then
    begin
      Log('Program Files\SplitWire-Turkey klasörü siliniyor...');
      try
        if DelTree(AppPath, True, True, True) then
        begin
          Log('Program Files\SplitWire-Turkey klasörü başarıyla silindi');
        end
        else
        begin
          Log('Uyarı: Program Files\SplitWire-Turkey klasörü tamamen silinemedi (bazı dosyalar kullanımda olabilir)');
        end;
      except
        Log('HATA: Program Files\SplitWire-Turkey klasörü silinirken exception oluştu');
      end;
    end
    else
    begin
      Log('Program Files\SplitWire-Turkey klasörü bulunamadı');
    end;
    
    Log('6. Aşama tamamlandı - İlerleme: %100');
    try
      if Assigned(WizardForm) then
        Sleep(100);
        Sleep(50);
    except
    end;
    try
      if Assigned(WizardForm) and Assigned(WizardForm.ProgressGauge) then
      begin
        WizardForm.ProgressGauge.Position := 100;
        Sleep(100);
        Sleep(50);
      end;
    except
    end;
    Log('Tüm kaldırma aşamaları tamamlandı. SplitWire-Turkey kaldırılıyor...');
  end;
end;

 

