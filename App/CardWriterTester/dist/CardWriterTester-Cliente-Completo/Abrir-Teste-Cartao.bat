@echo off
cd /d "%~dp0"
echo ==============================================
echo   Teste de Cartao RFID - Hotel
echo ==============================================
echo.
echo Menu do Hub:
echo 1. start
echo 2. teste
echo 3. config
echo 4. checkout
echo 5. aumento de estadia
echo.
echo Primeiro use 3.config para informar o Cartao Master.
echo.
CardWriterTester.exe
echo.
pause
