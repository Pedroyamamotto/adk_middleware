CARDOPS AGENT - INSTALADOR

Como gerar o instalador unico:
1. Instale Inno Setup 6 no computador de build.
2. Abra PowerShell na pasta Installer.
3. Execute: .\build-installer.ps1
4. O instalador sera gerado em: Installer\output\CardOps-Agent-Installer.exe

Fluxo do cliente apos instalar:
- Aceita termos de uso
- Escolhe pasta de instalacao
- Instala app tray + card writer
- Pode iniciar imediatamente
- Opcional de iniciar automaticamente com Windows

Sem assinatura digital:
- O Windows SmartScreen pode exibir aviso de aplicativo desconhecido.
- O usuario deve clicar em "Mais informacoes" e depois "Executar assim mesmo".
