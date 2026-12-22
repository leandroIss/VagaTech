@echo off
title VagaTech - Banco de dados
cd /d "%~dp0backend"
echo Subindo o PostgreSQL (Docker)...
docker compose up db -d
echo.
echo Banco no ar em localhost:5432. Agora abra backend\VagaTech.sln no Visual Studio e aperte F5.
pause
