# mcsvclient

동양미래대 DISCORD 동아리 마인크래프트 서버(**Forge 1.20.1 / Arclight**)의 전용 클라이언트 모드팩 배포, 커스텀 런처, 디스코드 인증 봇 저장소입니다.

---

## 다운로드 및 접속 방법

1. **전용 런처 다운로드**: [Releases에서 `McsvLauncher.exe` 받기](https://github.com/kimsungmin03/mcsvclient/releases/latest)
2. 런처 실행 시 바닐라 1.20.1, Java 런타임, Forge, 최신 모드팩(`mods.json`)이 **자동으로 동기화**됩니다.
3. 디스코드 서버에서 **학과 및 마인크래프트 닉네임 인증**을 완료하면 즉시 이동 및 플레이가 가능합니다.

---

## 주요 모드팩 구성 (Forge 1.20.1 · 총 77개)

### 포켓몬 (Cobblemon 1.5.2)
- **코어 & 확장팩**: Cobblemon 1.5.2, AllTheMons + Legends 통합팩 (962종 포켓몬 / 85종 전설), Myths and Legends, Megamons
- **전투 & 콘텐츠**: Radical Cobblemon Trainers(RCT) & Cobblemon Trainers, Eclipse's CobbleBadges, Fight or Flight, Cobblemon Legendary Structures, Hunt, GTS
- **육성 & 편의**: Cobbreeding(교배), SimpleTMs, Cobblemon Rider(라이딩), Cobbledex, Cobblepedia, Cobblemon Move Inspector, Unimplemented Items

### 기계 & 자동화 (Create 6.0.6)
- Create 6.0.6, Create: Crafts & Additions, Create Cobblemon
- Create: Central Kitchen, Create Food, Slice & Dice, Delightful Creators, Garnished

### 농사 · 요리 · 건축
- **Farmer's Delight**: Farmer's Delight, Crabber's Delight, Veggies Delight, Vintage Delight
- **Let's Do 시리즈**: Farm & Charm, Bakery, Brewery, Candlelight, HerbalBrews, Meadow, Vinery, NetherVinery
- **건축 & 인테리어**: Handcrafted, Another Furniture, Beautify

### 편의 · UI · 최적화
- **가방 & 레시피**: Sophisticated Backpacks (+ Curios), EMI + JEI (Let's Do / Loot / Ores / Effect 호환), Polymorph, JER, JEP
- **HUD & 지도**: Xaero's Minimap & World Map, Jade (+ Addons), AppleSkin, Neat, Mouse Tweaks
- **성능 & 셰이더**: Embeddium, Oculus, ModernFix, FerriteCore, EntityCulling, ImmediatelyFast

---

## 주요 서버 기능 및 명령어

| 명령어 | 설명 |
|---|---|
| `/메뉴` (`Shift + F`) | 서버 메인 메뉴 GUI (포켓몬/Create/씨앗 상점, 작물·공산품 판매, 홈, 리더보드, 보스 도전, 가방) |
| `/레이드` (`/raid`) | 코블몬 협동 레이드 및 주간 보스 (공유 HP) |
| `/청크등록`, `/청크등록권` | 개인 청크 보호 (첫 청크 무료, 추가 시 누진 가격 또는 등록권 사용) |
| `/청크초대`, `/청크해제`, `/청크정보` | 보호 청크 친구 초대·권한 관리 및 정보 확인 |
| `/shop` (`/상점`), `/판매` | 일반 상점 및 판매 GUI |
| `/기본템` (`/starter`) | 초반 정착 기본템 수령 (계정당 1회, 인증 완료 시 자동 지급) |

---

## 저장소 구조

- `mods/` & `mods.json`: 클라이언트 모드팩 및 SHA-1 매니페스트 (`https://kimsungmin03.github.io/mcsvclient/mods.json`)
- `launcher/`: C# WPF (`CmlLib.Core`) 기반 전용 런처 소스 코드
- `bot/`: 디스코드 학과·닉네임 인증 봇 (`bot/.env.example`을 복사해 `.env` 작성 후 실행)
- `server/`: 서버 실행 스크립트(`start.bat`) 및 아이콘 리소스

---

## 업데이트 기록 (Changelog)

- **2026-12-21**
  - 공식 포켓몬 통합팩 **962/1025종 (전설 85/91종)**으로 확장 및 Cobblemon 1.5.2 스폰 호환성 수정
  - **EMI** 호환 애드온(`Let's Do`, `Loot`, `Ores`, `Effect`, `fzzy_config`) 및 Create 6.0.6 농사/요리 애드온 추가
  - 서버 부팅 최적화 및 Skript 6종 대체용 경량 플러그인(`McsvCore`) 적용
- **2026-12-20**
  - `AllTheMons + Legends` 통합팩 및 클라이언트 편의/코블몬 애드온 추가
  - `Polymorph` JEI 호환 버전(`0.49.10`) 수정
  - **Sophisticated Backpacks** (+ Core, Curios) 추가
- **2026-12-15**
  - **Create 6.0.6** + `Central Kitchen` 추가
  - **Farmer's Delight** 애드온 및 **Let's Do** 시리즈(`Farm & Charm` 등) 추가 (`Supplementaries`/`Moonlight` 제거)
- **2026-12-13**
  - Cobblemon 1.5.2 애드온 추가 (`Cobbreeding`, `SimpleTMs`, `RCT` + `CobblemonTrainers`, `MythsAndLegends`, `LegendsUntold`, `Counter`, `Cobbledex`)
- **2026-12-11 ~ 12-12**
  - 전용 런처(`McsvLauncher.exe` Releases 배포), 디스코드 인증 봇, 서버 스크립트 구축
  - 바닐라 1.20.1 / Java / Forge 자동 설치 및 모드팩(`mods.json`) 자동 동기화 구현
  - 커스텀 앱/서버 아이콘 적용 및 보이스챗 모드 제거
