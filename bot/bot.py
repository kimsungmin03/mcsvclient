import sys
import os
from types import ModuleType

# 윈도우 CMD 환경에서의 RCON 한글 깨짐 방지 강제 설정
os.environ["PYTHONIOENCODING"] = "utf-8"

# audioop 호환성 패치 (Python 3.13+ 대비)
try:
    import audioop
except ImportError:
    try:
        import audioop_lts
        sys.modules['audioop'] = audioop_lts
    except ImportError:
        pass

# pkg_resources 호환성 패치 (Python 3.13+ / setuptools 70+ 대비)
try:
    import pkg_resources
except ImportError:
    class MockPkgResources(ModuleType):
        class DistributionNotFound(Exception):
            pass
        def get_distribution(self, name):
            class MockDistribution:
                version = "2.6.0"
            return MockDistribution()
    mock_pkg = MockPkgResources("pkg_resources")
    sys.modules["pkg_resources"] = mock_pkg

import re
import nextcord
from nextcord.ext import commands, tasks
from nextcord import Interaction
from mcrcon import MCRcon
from dotenv import load_dotenv
import aiohttp # 모장 API 조회를 위한 비동기 HTTP 클라이언트

# .env 파일 로드
load_dotenv()

TOKEN = os.getenv("DISCORD_BOT_TOKEN")
RCON_HOST = os.getenv("RCON_HOST", "127.0.0.1")
RCON_PORT = int(os.getenv("RCON_PORT", "25575"))
RCON_PASSWORD = os.getenv("RCON_PASSWORD")
GUILD_ID = os.getenv("DISCORD_GUILD_ID")
if GUILD_ID:
    GUILD_ID = int(GUILD_ID)

# 모장(Mojang) API를 통해 정품 닉네임 및 정확한 대소문자 확인 함수
async def get_exact_minecraft_name(name: str) -> str:
    url = f"https://api.mojang.com/users/profiles/minecraft/{name}"
    try:
        async with aiohttp.ClientSession() as session:
            async with session.get(url, timeout=5) as response:
                if response.status == 200:
                    data = await response.json()
                    return data.get("name") # 모장 DB에 등록된 대소문자가 정확한 닉네임 반환
                elif response.status == 404:
                    return None # 존재하지 않는 계정
    except Exception as e:
        print(f"[Mojang API Error] Failed to verify nickname '{name}': {e}")
        # API 장애 대비용 폴백: 검증을 건너뛰고 입력값 그대로 반환
        return name
    return None

# RCON 명령어 전송 헬퍼 함수
def send_rcon_command(command: str) -> str:
    if not RCON_PASSWORD or RCON_PASSWORD == "YOUR_RCON_PASSWORD_HERE":
        print("[RCON Warning] RCON password is not set or using default template. Skipping command.")
        return ""
    try:
        with MCRcon(RCON_HOST, RCON_PASSWORD, port=RCON_PORT, timeout=5) as mcr:
            resp = mcr.command(command)
            return resp
    except Exception as e:
        print(f"[RCON Error] Failed to execute '{command}': {e}")
        return ""
# 비동기 이벤트 루프 멈춤을 방지하기 위한 스레드 격리 비동기 RCON 래퍼
async def send_rcon_command_async(command: str) -> str:
    return await asyncio.to_thread(send_rcon_command, command)

# asyncio 이벤트 루프 확보 및 주입 (Python 3.10+ get_event_loop 에러 해결)
import asyncio
try:
    loop = asyncio.get_event_loop()
except RuntimeError:
    loop = asyncio.new_event_loop()
    asyncio.set_event_loop(loop)

intents = nextcord.Intents.default()
intents.members = True
intents.message_content = True

bot = commands.Bot(intents=intents)

# 동양미래대학교 학과 목록 정의 (가나다 순 정렬)
DEPARTMENTS = {
    "ARVR콘텐츠디자인과": "ARVR콘텐츠디자인과",
    "건축과": "건축과",
    "경영학과": "경영학과",
    "경영정보학과": "경영정보학과",
    "기계공학과": "기계공학과",
    "기계설계공학과": "기계설계공학과",
    "바이오융합공학과": "바이오융합공학과",
    "반도체전자공학과": "반도체전자공학과",
    "빅데이터경영과": "빅데이터경영과",
    "로봇소프트웨어과": "로봇소프트웨어과",
    "생명화학공학과": "생명화학공학과",
    "세무회계학과": "세무회계학과",
    "소방안전관리과": "소방안전관리과",
    "시각디자인과": "시각디자인과",
    "실내건축디자인과": "실내건축디자인과",
    "웹응용소프트웨어공학과": "웹응용소프트웨어공학과",
    "유통마케팅학과": "유통마케팅학과",
    "인공지능소프트웨어학과": "인공지능소프트웨어학과",
    "자동화공학과": "자동화공학과",
    "자율전공": "자율전공",
    "전기공학과": "전기공학과",
    "정보통신공학과": "정보통신공학과",
    "컴퓨터소프트웨어공학과": "컴퓨터소프트웨어공학과",
    "호텔관광학과": "호텔관광학과"
}

# 닉네임 입력 모달
class NicknameModal(nextcord.ui.Modal):
    def __init__(self, department: str):
        super().__init__(
            title=f"{department} 학과 인증",
            timeout=5 * 60
        )
        self.department = department
        
        self.minecraft_name = nextcord.ui.TextInput(
            label="마인크래프트 정품 닉네임",
            placeholder="대소문자 구분 없이 입력하셔도 자동 보정됩니다.",
            min_length=3,
            max_length=16,
            required=True
        )
        self.add_item(self.minecraft_name)

    async def callback(self, interaction: Interaction):
        raw_mc_name = self.minecraft_name.value
        guild = interaction.guild
        member = interaction.user

        await interaction.response.defer(ephemeral=True)

        # [핵심 자동화] 1. 모장 API를 통해 실제 정품 계정인지 검증 및 정확한 대소문자 닉네임 획득
        exact_mc_name = await get_exact_minecraft_name(raw_mc_name)
        
        if exact_mc_name is None:
            # 닉네임 자체가 존재하지 않는 복제/비정품 또는 오타 계정 차단
            embed_err = nextcord.Embed(
                title="❌ 인증 실패",
                description=f"입력하신 닉네임 `{raw_mc_name}`은(는) 존재하지 않는 마인크래프트 정품 계정입니다.\n"
                            f"대소문자 오타가 있는지 확인하고 다시 입력해 주세요.",
                color=nextcord.Color.red()
            )
            await interaction.followup.send(embed=embed_err, ephemeral=True)
            return

        # 2. RCON을 통해 마크 서버 화이트리스트 및 권한 등록 (보정된 exact_mc_name 사용)
        whitelist_res = await send_rcon_command_async(f"whitelist add {exact_mc_name}")
        lp_res = await send_rcon_command_async(f"lp user {exact_mc_name} parent add {self.department}")
        # 인증 완료 권한 노드 주입 추가 (Skript 대기실 차단 해제용)
        await send_rcon_command_async(f"lp user {exact_mc_name} permission set server.verified true")
        # default 그룹을 강제 제거하여 Skript의 default 차단망에서 완전 탈출시킴
        await send_rcon_command_async(f"lp user {exact_mc_name} parent remove default")
        # 인증 완료와 즉시 도시 스폰 구역으로 텔레포트시켜 탈출 보증
        await send_rcon_command_async(f"spawn {exact_mc_name}")
        # 유저에게 걸려있는 구속(움직임 차단) 포션 디버프를 즉시 제거
        await send_rcon_command_async(f"effect clear {exact_mc_name}")

        rcon_success = True
        if not whitelist_res and not lp_res:
            rcon_success = False
            print(f"[Warning] RCON connection failed for {exact_mc_name}. Commands skipped.")

        # 3. 디스코드 역할(Role) 부여
        role_name = DEPARTMENTS.get(self.department, self.department)
        role = nextcord.utils.get(guild.roles, name=role_name)
        
        role_status = ""
        if role:
            try:
                await member.add_roles(role)
                role_status = f"그리고 `{role_name}` 역할이 정상 부여되었습니다."
            except nextcord.Forbidden:
                role_status = f"\n⚠️ [디스코드 권한 오류] 봇의 역할 순위가 `{role_name}`보다 낮아 역할을 부여할 수 없습니다."
        else:
            role_status = f"\n⚠️ [디스코드 역할 설정 오류] 서버 내에 `{role_name}` 역할이 존재하지 않습니다."

        # 4. 디스코드 별명(Nick) 변경: [학과명] 마크닉네임 (보정된 대소문자로 세팅)
        new_nickname = f"[{self.department}] {exact_mc_name}"
        if len(new_nickname) > 32:
            new_nickname = new_nickname[:32]

        nick_status = ""
        try:
            await member.edit(nick=new_nickname)
            nick_status = f"디스코드 별명이 `{new_nickname}`(으)로 변경되었습니다."
        except nextcord.Forbidden:
            nick_status = f"⚠️ [디스코드 권한 오류] 봇의 권한 부족으로 디스코드 별명을 직접 변경하지 못했습니다."

        # 5. 최종 결과 안내 임베드
        embed = nextcord.Embed(
            title="🏰 학과 인증 및 화이트리스트 등록 완료",
            description=f"안녕하세요, **{member.mention}**님! 성공적으로 인증 절차가 진행되었습니다.\n\n"
                        f"📌 **인증 결과 리포트**\n"
                        f"• **마크 정품 닉네임:** `{exact_mc_name}` (대소문자 자동 교정 완료)\n"
                        f"• **학과 구분:** `{self.department}`\n\n"
                        f"⚙️ **서버 동기화 상태**\n"
                        f"• **디스코드 별명:** {nick_status}\n"
                        f"• **디스코드 역할:** {role_status}\n"
                        f"• **마크 whitelist 및 LP 권한:** " + 
                        ("✅ 연동 완료 (RCON 전송 성공)" if rcon_success else "⚠️ [RCON 실패] 마크 서버가 닫혀있거나 RCON 설정이 필요합니다."),
            color=nextcord.Color.gold()
        )
        embed.set_footer(text="동양미래대 DISCORD 동아리")
        
        await interaction.followup.send(embed=embed, ephemeral=True)


# 드롭다운 메뉴
class DepartmentDropdown(nextcord.ui.Select):
    def __init__(self):
        options = [
            nextcord.SelectOption(
                label=dept,
                description=f"{dept} 인증 단계를 시작합니다.",
                emoji="🎓"
            )
            for dept in DEPARTMENTS.keys()
        ]
        super().__init__(
            placeholder="본인의 소속 학과를 선택해 주세요.",
            min_values=1,
            max_values=1,
            options=options
        )

    async def callback(self, interaction: Interaction):
        selected_dept = self.values[0]
        await interaction.response.send_modal(NicknameModal(selected_dept))


class VerificationView(nextcord.ui.View):
    def __init__(self):
        super().__init__(timeout=None)
        self.add_item(DepartmentDropdown())


@bot.event
async def on_ready():
    print("=" * 50)
    print(f"🤖 디스코드 봇 온라인: {bot.user.name} ({bot.user.id})")
    print("🎓 동양미래대학교 학과 인증 시스템이 준비되었습니다.")
    print("=" * 50)
    
    bot.add_view(VerificationView())
    update_status.start()


# RCON을 이용한 마크 서버 인원수 상태창 자동 업데이트 루프
@tasks.loop(seconds=30.0)
async def update_status():
    player_info = await send_rcon_command_async("list")
    status_text = "🏰 선릿밸리 서버 준비 중..."
    
    if player_info:
        match = re.search(r"(\d+)\s*(?:of a max|/)\s*(\d+)", player_info, re.IGNORECASE)
        if match:
            current_players = int(match.group(1))
            max_players = int(match.group(2))
            status_text = f"🎮 {current_players}/{max_players}명 동접 중!"
        else:
            numbers = re.findall(r"\d+", player_info)
            if len(numbers) >= 1:
                current_players = int(numbers[0])
                if len(numbers) >= 2:
                    max_players = int(numbers[1])
                    status_text = f"🎮 {current_players}/{max_players}명 동접 중!"
                else:
                    status_text = f"🎮 {current_players}명 플레이 중!"
            else:
                status_text = "🎮 마크 서버 온라인"
    else:
        status_text = "❌ 서버 오프라인 또는 점검 중"

    await bot.change_presence(
        activity=nextcord.Game(name=status_text)
    )

@update_status.before_loop
async def before_update_status():
    await bot.wait_until_ready()


@bot.slash_command(
    name="인증창생성",
    description="[관리자] 디스코드 학과 인증 드롭다운 임베드를 현재 채널에 생성합니다.",
    guild_ids=[GUILD_ID] if GUILD_ID else None
)
async def create_verification_panel(interaction: Interaction):
    if not interaction.user.guild_permissions.administrator:
        await interaction.response.send_message(
            "❌ 이 명령어는 관리자(Administrator) 권한이 있는 멤버만 실행할 수 있습니다.",
            ephemeral=True
        )
        return

    embed = nextcord.Embed(
        title="🏰 동양미래대학교 X 선릿밸리 학과 인증 🏰",
        description=(
            "본 마인크래프트 서버는 학교 구성원 전용 학과 기반 중세풍 서버입니다.\n"
            "아래의 드롭다운 메뉴에서 본인의 **학과**를 정확히 클릭한 후, "
            "마인크래프트 **정품 닉네임**을 기입하여 등록을 진행해 주세요.\n\n"
            "⚠️ **필독 사항**\n"
            "1. 반드시 **마인크래프트 정품 닉네임**을 입력해야 화이트리스트가 적용됩니다.\n"
            "2. 인증 시 디스코드 역할이 자동으로 지급되며, 닉네임이 `[학과명] 마크닉네임`으로 변경됩니다.\n"
            "3. RCON 연동을 통해 인게임 학과 칭호(접두사) 권한이 자동으로 동기화됩니다."
        ),
        color=nextcord.Color.from_rgb(212, 175, 55)
    )
    embed.set_footer(text="동양미래대 DISCORD 동아리 • v1.2")
    
    await interaction.response.send_message(embed=embed, view=VerificationView())

if __name__ == "__main__":
    if not TOKEN or TOKEN == "YOUR_DISCORD_BOT_TOKEN_HERE":
        print("❌ 실행 실패: .env 파일에 유효한 DISCORD_BOT_TOKEN을 설정해야 합니다.")
    else:
        bot.run(TOKEN)
