@echo off
rem Собирает клиент и открывает 4 окна игры
dotnet build "%~dp0src\Reversi4.Client" -v q
for /f "delims=" %%f in ('dir /s /b "%~dp0src\Reversi4.Client\bin\Debug\Reversi4.Client.exe"') do set EXE=%%f
for /l %%i in (1,1,4) do start "" "%EXE%"
