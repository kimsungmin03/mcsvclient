@echo off
title Sunlit Valley - Discord Bot Manager
:: 디스코드 봇 프로젝트 폴더로 강제 이동 후 python bot.py 실행
cd /d "%~dp0"
echo Starting Sunlit Valley Discord Bot...
python bot.py
pause
