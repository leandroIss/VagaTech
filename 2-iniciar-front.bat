@echo off
title VagaTech - Front-end
cd /d "%~dp0frontend"
if not exist node_modules (
  echo Instalando dependencias, aguarde...
  call npm install
)
echo Abrindo o front em http://localhost:4200 ...
call npm start
