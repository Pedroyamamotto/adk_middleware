#define AppName "CardOps Agent"
#define AppVersion "1.0.0"
#define AppPublisher "CardOps"
#define AppExeName "CardOpsTrayAgent.exe"
#define AppURL "https://cardops.com.br"

[Setup]
AppId={{5E603278-31F6-4D5C-B3B8-BF88B84D652F}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
DefaultDirName={autopf}\CardOps Agent
DefaultGroupName=CardOps Agent
DisableProgramGroupPage=yes
LicenseFile=..\assets\TERMS.txt
OutputDir=..\output
OutputBaseFilename=CardOps-Agent-Installer-v{#AppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
SetupLogging=yes
ShowLanguageDialog=no
UsedUserAreasWarning=no

; Textos em portugues
[Languages]
Name: "portuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
portuguese.WelcomeLabel1=Bem-vindo ao instalador do CardOps Agent
portuguese.WelcomeLabel2=Este assistente instalará o CardOps Agent no seu computador.%n%nO CardOps Agent fica em segundo plano e processa automaticamente a gravação de cartões RFID ao receber comandos da API.%n%nClique em Próximo para continuar.
portuguese.FinishedLabel=A instalação do CardOps Agent foi concluída com sucesso.%n%nO agente pode ser acessado pelo ícone na bandeja do sistema (próximo ao relógio).

[Tasks]
Name: "autostart"; Description: "Iniciar o CardOps Agent automaticamente com o Windows"; GroupDescription: "Opções adicionais:"
Name: "desktopicon"; Description: "Criar atalho na Área de Trabalho"; GroupDescription: "Opções adicionais:"; Flags: unchecked

[Files]
Source: "..\build\tray\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "..\build\cardwriter\*"; DestDir: "{app}\CardWriterTester-Demo"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "..\..\yamamotto.ico"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{autoprograms}\CardOps Agent"; Filename: "{app}\{#AppExeName}"; Comment: "CardOps Agent - Gravacao de Cartoes RFID"
Name: "{autodesktop}\CardOps Agent"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon; Comment: "CardOps Agent"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "CardOps Agent"; ValueData: """{app}\{#AppExeName}"""; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Iniciar o CardOps Agent agora"; Flags: postinstall nowait skipifsilent
