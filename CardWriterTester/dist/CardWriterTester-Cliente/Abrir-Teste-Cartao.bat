@echo off
cd /d "%~dp0"
echo ==============================================
echo   Teste de Cartao RFID - Hotel
echo ==============================================
echo.
echo Siga os passos no console para gravar o cartao.
echo.
CardWriterTester.exe
echo.
pause
