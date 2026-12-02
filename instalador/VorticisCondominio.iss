; Instalador independente do Vorticis Condomínio (Inno Setup 6). Gerado pelo CI (job "instalador-windows").
; Entrada: ..\publish (VorticisCondominio.exe + pasta pgsql com os binários do PostgreSQL).
; Compilar: iscc /DVersao=1.4.3 instalador\VorticisCondominio.iss

#ifndef Versao
  #define Versao "0.0.0"
#endif

[Setup]
AppId={{C9E4F2A1-6D83-4B27-8E51-7A1C9D3E5F42}
AppName=Vorticis Condomínio
AppVersion={#Versao}
AppVerName=Vorticis Condomínio {#Versao}
AppPublisher=Vorticis Tecnologia Financeira
DefaultDirName={autopf}\Vorticis Condominio
DefaultGroupName=Vorticis Condomínio
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\saida
OutputBaseFilename=Setup-Vorticis-Condominio-{#Versao}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
SetupIconFile=icone\VorticisCondominio.ico
UninstallDisplayIcon={app}\VorticisCondominio.ico
UninstallDisplayName=Vorticis Condomínio
CloseApplications=yes

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
ptbr.FinishedLabel=O Vorticis Condomínio foi instalado e o banco de dados local foi configurado automaticamente.%n%nVocê pode usar o banco local neste computador ou conectar ao mesmo servidor PostgreSQL da Vorticis Suite na rede.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\pgsql\*"; DestDir: "{app}\pgsql"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\publish\VorticisCondominio.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "icone\VorticisCondominio.ico"; DestDir: "{app}"; Flags: ignoreversion

#ifexist "..\publish\vc_redist.x64.exe"
Source: "..\publish\vc_redist.x64.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: not VcRuntimeInstalado
#endif

[Dirs]
Name: "{app}\Backups"; Permissions: users-modify; Flags: uninsneveruninstall

[Icons]
Name: "{autoprograms}\Vorticis Condomínio"; Filename: "{app}\VorticisCondominio.exe"; IconFilename: "{app}\VorticisCondominio.ico"
Name: "{autodesktop}\Vorticis Condomínio"; Filename: "{app}\VorticisCondominio.exe"; IconFilename: "{app}\VorticisCondominio.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\VorticisCondominio.exe"; Description: "{cm:LaunchProgram,Vorticis Condomínio}"; Flags: nowait postinstall skipifsilent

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
  Progresso.SetText('Configurando o banco de dados do Vorticis Condomínio (pode levar até um minuto)...', '');
  Progresso.SetProgress(0, 0);
  if (not Exec(ExpandConstant('{app}\VorticisCondominio.exe'), '--configurar-banco', ExpandConstant('{app}'), SW_HIDE,
               ewWaitUntilTerminated, Codigo)) then
    Codigo := -1;
  Log('Configuração automática do banco: código de saída ' + IntToStr(Codigo));
  if Codigo = 0 then
    Progresso.SetText('Banco de dados configurado com sucesso.', '')
  else
  begin
    Progresso.SetText('O banco de dados não pôde ser configurado agora.', '');
    MsgBox('Não foi possível configurar o banco de dados automaticamente (código ' + IntToStr(Codigo) + ').' + #13#10#13#10 +
           'A instalação foi concluída. Ao abrir o Vorticis Condomínio, a tela de Conexão mostrará o botão "Configurar automaticamente" ' +
           'para tentar de novo.' + #13#10#13#10 + 'Detalhes no registro: ' + ArquivoLog, mbInformation, MB_OK);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then Exit;
  Progresso := CreateOutputProgressPage('Configurando o Vorticis Condomínio', 'Preparando o runtime e o banco de dados');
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
