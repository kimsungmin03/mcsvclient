# mcsvclient

Minecraft Forge 1.20.1 전용 모드 배포, 커스텀 런처, 디스코드 인증 봇 저장소입니다.

## 다운로드
- 전용 런처 (`McsvLauncher.exe`): [Releases에서 다운로드](https://github.com/kimsungmin03/mcsvclient/releases/latest)

## 구성
- `mods/` & `mods.json`: 클라이언트 모드팩 및 SHA-1 매니페스트 (`https://kimsungmin03.github.io/mcsvclient/mods.json`)
- `launcher/`: C# WPF (`CmlLib.Core`) 런처 소스 코드
- `bot/`: 디스코드 학과/닉네임 인증 봇 (`bot/.env.example`을 복사해 `.env` 작성 후 실행)
- `server/`: 미인증 유저 통제 스크립트(`auth_lobby.sk`) 및 서버 실행 스크립트(`start.bat`)