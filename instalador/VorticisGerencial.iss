; Instalador independente do Vorticis Gerencial (Inno Setup 6). Gerado pelo CI (job "instalador-windows").
; Entrada: ..\publish (VorticisGerencial.exe + pasta pgsql com os binários do PostgreSQL).
; Compilar: iscc /DVersao=1.4.3 instalador\VorticisGerencial.iss

#ifndef Versao
  #define Versao "0.0.0"
#endif

[Setup]
AppId={{B7A3E1D4-8C52-4F19-9A61-3E2D4C5B6A78}
AppName=Vorticis Gerencial
AppVersion={#Versao}
AppVerName=Vorticis Gerencial {#Versao}
AppPublisher=Vorticis Tecnologia Financeira
DefaultDirName={autopf}\Vorticis Gerencial
DefaultGroupName=Vorticis Gerencial
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\saida
OutputBaseFilename=Setup-Vorticis-Gerencial-{#Versao}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
SetupIconFile=icone\VorticisGerencial.ico
UninstallDisplayIcon={app}\VorticisGerencial.ico
UninstallDisplayName=Vorticis Gerencial
CloseApplications=yes

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
ptbr.FinishedLabel=O Vorticis Gerencial foi instalado e o banco de dados local foi configurado automaticamente.%n%nPara integrar com o escritório contábil, use o menu Integrações › Exportar para a contabilidade (ou conecte ao mesmo banco PostgreSQL na rede).

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\pgsql\*"; DestDir: "{app}\pgsql"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\publish\VorticisGerencial.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "icone\VorticisGerencial.ico"; DestDir: "{app}"; Flags: ignoreversion

#ifexist "..\publish\vc_redist.x64.exe"
Source: "..\publish\vc_redist.x64.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: not VcRuntimeInstalado
#endif

[Dirs]
Name: "{app}\Backups"; Permissions: users-modify; Flags: uninsneveruninstall

[Icons]
Name: "{autoprograms}\Vorticis Gerencial"; Filename: "{app}\VorticisGerencial.exe"; IconFilename: "{app}\VorticisGerencial.ico"
Name: "{autodesktop}\Vorticis Gerencial"; Filename: "{app}\VorticisGerencial.exe"; IconFilename: "{app}\VorticisGerencial.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\VorticisGerencial.exe"; Description: "{cm:LaunchProgram,Vorticis Gerencial}"; Flags: nowait postinstall skipifsilent

[Code]
procedure PararBancoLocal();
var
  Codigo: Integer;
  PgCtl, Dados: String;
begin
  PgCtl := ExpandConstant('{app}\pgsql\bin\pg_ctl.exe');
  Dados := ExpandConstant('{localappdata}\VorticisEmpresarial\banco');
  if FileExists(PgCtl) and FileExists(Dados + '\postmaster.pid') then
    Exec(PgCtl, 'stop -D "' + Dados + '" -m fast -w -t 60', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
end;

var
  Progresso: TOutputProgressWizardPage;

function VcRuntimeInstalado(): Boolean;
var
  Instalado: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64', 'Installed', Instalado) and (Instalado = 1);
  if not Result then
    Result := FileExists(ExpandConstant('{sys}\vcruntime140_1.dll')) and FileExists(ExpandConstant('{sys}\msvcp140.dll'));
end;

procedure InstalarVcRuntime();
var
  Codigo: Integer;
  Arquivo: String;
begin
  Arquivo := ExpandConstant('{tmp}\vc_redist.x64.exe');
  if (not FileExists(Arquivo)) or VcRuntimeInstalado() then Exit;
  Progresso.SetText('Instalando o Microsoft Visual C++ Redistributable (x64)...', '');
  ShellExec('runas', Arquivo, '/install /quiet /norestart', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
end;

procedure ConfigurarBanco();
var
  Codigo: Integer;
  ArquivoLog: String;
begin
  ArquivoLog := ExpandConstant('{localappdata}\VorticisEmpresarial\logs\configuracao-banco.log');
  Progresso.SetText('Configurando o banco de dados do Vorticis Gerencial (pode levar até um minuto)...', '');
  Progresso.SetProgress(0, 0);
  if (not Exec(ExpandConstant('{app}\VorticisGerencial.exe'), '--configurar-banco', ExpandConstant('{app}'), SW_HIDE,
               ewWaitUntilTerminated, Codigo)) then
    Codigo := -1;
  Log('Configuração automática do banco: código de saída ' + IntToStr(Codigo));
  if Codigo = 0 then
    Progresso.SetText('Banco de dados configurado com sucesso.', '')
  else
  begin
    Progresso.SetText('O banco de dados não pôde ser configurado agora.', '');
    MsgBox('Não foi possível configurar o banco de dados automaticamente (código ' + IntToStr(Codigo) + ').' + #13#10#13#10 +
           'A instalação foi concluída. Ao abrir o Vorticis Gerencial, a tela de Conexão mostrará o botão "Configurar automaticamente" ' +
           'para tentar de novo.' + #13#10#13#10 + 'Detalhes no registro: ' + ArquivoLog, mbInformation, MB_OK);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then Exit;
  Progresso := CreateOutputProgressPage('Configurando o Vorticis Gerencial', 'Preparando o runtime e o banco de dados');
  Progresso.Show;
  try
    InstalarVcRuntime();
    ConfigurarBanco();
  finally
    Progresso.Hide;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  PararBancoLocal();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  PararBancoLocal();
  Result := True;
end;
