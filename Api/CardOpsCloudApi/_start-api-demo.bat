@echo off
:: Janela interna da API - nao executar diretamente
title CardOps API  -  SERVIDOR RODANDO  (nao feche esta janela)
color 0B
cls
echo.
echo  ==================================================================
echo     CardOps API  -  Servidor Cloud  -  PORTA 5072
echo     Banco de Dados: PostgreSQL Supabase
echo  ==================================================================
echo.
echo  Iniciando servidor... aguarde.
echo.
set ASPNETCORE_URLS=http://localhost:5072
echo  URL fixa da demo: %ASPNETCORE_URLS%
echo.
dotnet bin\Release\net9.0\CardOpsCloudApi.dll
pause
