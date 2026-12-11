# mcsvclient

Minecraft Forge 1.20.1 전용 모드 배포, 커스텀 런처, 디스코드 인증 봇 저장소입니다.

## 구성
- `McsvLauncher.exe`: Windows용 단일 파일 전용 런처 (Microsoft 정품 인증, RAM 설정, GitHub 모드 자동 동기화, Forge 1.20.1 자동 설치)
- `mods/` & `mods.json`: 클라이언트 모드팩 및 SHA-1 매니페스트 (`https://kimsungmin03.github.io/mcsvclient/mods.json`)
- `launcher/`: C# WPF (`CmlLib.Core`) 런처 소스 코드
- `bot/`: 디스코드 학과/닉네임 인증 봇 (`bot/.env.example`을 복사해 `.env` 작성 후 실행)
- `server/`: 미인증 유저 통제 스크립트(`auth_lobby.sk`) 및 서버 실행 스크립트(`start.bat`)