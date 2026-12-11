@echo off
chcp 65001 >nul
title MCSV New Server (Arclight 1.20.1)

set "JAVA17=C:\Program Files\Eclipse Adoptium\jdk-17.0.11.9-hotspot\bin\java.exe"
if not exist "%JAVA17%" (
    set "JAVA17=java"
)

echo =======================================================
echo  Starting MCSV New Server (Arclight Forge 1.20.1)
echo  Java: %JAVA17%
echo =======================================================
"%JAVA17%" -Xms4G -Xmx8G -jar server.jar nogui
pause