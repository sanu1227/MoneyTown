# 실력겜 · 막차 원정

**Windows 64비트 개발판 0.24.0** · [턴과 사건](docs/fortune-turns.md) · [원정과 빌드](docs/fortune-expedition.md) · [조작과 초대](docs/fortune-start.txt) · [등장인물](docs/fortune-world.md) · [전투 규칙](docs/reboot-concept.md) · [개발 기록](docs/development-log.md)

시후가 말했다. “한 방 컷!” 울보 촛대가 체력을 2 회복했다. 건우가 물었다. “거기 정규직 나왔어?”

파도랜드 폐장조의 **2~4인 동시 선택 턴제 협동 게임**. 한 사람당 한 장씩 고르면 다 같이 200장 중 한 장을 뽑는다. 누구를 때리고 살릴지, 어떤 장비를 얻을지 전부 운이다. 체력도, 퇴근도 같이 한다.

![실제 판정으로 만든 세 컷 블랙박스](docs/art-concepts/play/turns-medic.png)

## 바로 해 보기

Windows에서 **Sillyeok-PC-0.24.0-preview.zip**을 한 폴더에 모두 풀고 `Sillyeok.exe`를 실행한다. `Relay` 폴더도 같이 둔다.

| 하고 싶은 일 | 첫 화면에서 시작 |
|---|---|
| 인계품 오배송 | **F2 → F10 → 5 마지막 공연 → 터질 풍선**에서 시후의 짐을 건우가 대신 맞는다. [25개 인계품](docs/fortune-carry.md)은 다음 구역에서 다른 직원이 연다. |
| 경품 대포의 두 결말 | **F2 → F9 → 경품 대포**에서 보리와 시후를 번갈아 고른다. 정규 원정에서는 한 턴에 1억 분의 1이다. |
| 열두 번 방송 사고 내기 | **N → F9**로 [특집 방송](docs/fortune-broadcast.md)을 켠다. 첫 길과 보스전 첫 턴에 하나씩 나온다. 온라인에선 방장이 바꾼다. 특집은 수첩과 보상에서 제외된다. |
| 신발을 던졌다가 돌려받기 | **F2 → F8 → 발사반 → 04 반품화**. 시후가 건우를 때린 뒤 [자기 신발에 맞는다](docs/art-concepts/play/gear-return.png). |
| 친구를 막차 문에 끼우기 | **F2 → F7 → 막차 돌진 → 문에 끼임**. 시연이 끝나면 **F5**에서 [시후의 반응](docs/fortune-guide/strips/21.jpg)을 본다. |
| 친구를 보스로 만들기 | **F2 → G → 199-D 보스 대역**. 천만 분의 일로 이런 일이 생긴다. [금박 표 네 장의 규칙](docs/fortune-turns.md#199번의-금박-표)을 확인할 수 있다. |
| 내 사원증 만들기 | **막차 원정 → 근무 수첩 → 7 도장판 → 사원증**에서 칭호와 인물을 골라 **P**로 저장한다. |
| 아주 드문 사건 체험 | **F2 → B**에서 200-K 칼퇴 승인, 200-L 단체 해고를 고른다. 한 턴에 각각 10만 분의 1이다. |
| 큰소리쳤다가 사고 친 장면 보기 | 카드에 적힌 한마디를 고른다. 사고가 나면 다음 선택 때나 결산에서 **F5**를 누른다. R로 결말을 바꾸고 P로 세 컷을 저장한다. |
| 난이도 바꾸기 | 첫 화면이나 대기실에서 **F4**. 소풍부터 지옥까지 여섯 가지다. 온라인은 방장이 고른다. |
| 체력 1에서 살아나는 순간 보기 | **F2 → 005 체력 압류**. 한 장을 골라 끝까지 본다. Space로 같은 턴을 다시 보거나 Esc로 12가지 사건과 30곳의 장치를 골라 본다. |
| 좋아하는 구역부터 둘러보기 | **N → 일반전 연습 → 구역 고르기 → 이 구역 일반전 연습**. 모든 구역이 처음부터 열린다. 첫길에서 R로 다시 뽑고 Space로 출발한다. |
| 완성 빌드로 보스 한 명 상대하기 | **막차 원정 → 보스 연습**. 선수 선택 뒤 Enter로 뽑고 R로 다시 뽑는다. Space로 시작한다. |
| 동료 셋과 퇴근하기 | **막차 원정 → 혼자 원정**. 30구역 중 여섯 곳을 지나 막차에 오른다. |
| 각자 집에서 같이 하기 | **막차 원정 → 친구랑 출발하기**. 한 명이 원정 방을 만들고 12자리 코드를 보낸다. 친구들은 같은 버전에서 Ctrl+V → Enter로 접속한다. 전원 준비가 끝나면 출발한다. |
| 짧게 경품 한 장 따기 | **빠른 한판**으로 혼자, **친구랑 한판**으로 함께 한다. 기존 세 경기와 [영수증, 빙고, 명장면 보관함](docs/fortune-play.md)을 이용한다. |

**J 휘두르기 · Space 점프 · Q 돌진 · E 내려찍기**. 원하는 동작을 누르거나 아래 카드를 클릭한다. 혼자면 선택할 때까지 기다린다. 온라인은 다 고르면 바로 공개하고 8초가 지나면 빈 자리만 자동으로 채운다. **F3**로 내 자동 선택을 켜고 끈다. 1~4로 응원하고, Tab으로 친구의 사고를 다시 본다.

## 005번은 제발

정규 원정 매 턴 **대박 2% · 쪽박 2% · 기묘 2% · 장치 20% · 검은 표 0.5% · 금박 표 0.00004% · 방송 사고 0.000006% · 보통 73.499954%**. 빠른 한판에는 방송이 없고 보통은 73.49996%다. 005번이 뜨면 남은 팀 체력은 1, 합동기는 0이다. 그래도 첫 동작이 회복이면 살 수 있다. 009번이면 우리 팀과 적의 남은 체력 비율이 바뀐다. [사건 12종은 하나당 0.5%](docs/fortune-turns.md)다. 경기 전 **P**로 승률을, 경기 중 **F2**로 추첨표와 실제로 뽑힌 사건을 본다.

![핀볼 지하실에서 세 동료가 선택을 마친 상태](docs/art-concepts/play/turns-pick.png)

## 셋을 잡았는데 왜 또 나와?

![폐쇄 실험실의 빈자리로 뛰어드는 새 적](docs/art-concepts/play/streets-rush.png)

세 자리에 여섯 마리가 줄을 섰다면 **연속 난입**이다. **열쇠 사냥**에서는 네 마리 중 열쇠를 든 둘이 쓰러지자마자 길이 열린다. [일반전 다섯 종류](docs/fortune-expedition.md#세-길을-지나서)마다 승리 조건과 배치가 다르다. 몬스터는 각자 체력과 고유기가 있다. 두 배나 합동기가 적에게 피해를 주면 다른 적도 함께 맞는다.

장치가 움직이면 전투 규칙도 달라진다. 수상 경주장에선 보트가 한쪽의 남은 체력을 깎고 유령의 집에선 등불이 회복 방향을 정한다. 한 판에 30구역 중 여섯 곳을 지나간다. 세 길 끝에는 [구역 보스 전용 경기장](docs/art-concepts/play/expedition-arena.png)이 있다. 선택 대기 없이 건너뛰지 않은 모의 원정은 약 12분(2인), 15분(3인), 18분(4인·혼자)이다.

## 오늘 뽑은 12칸

![순환열차를 앞두고 네 명의 장비와 승률을 보여 주는 보스 연습](docs/art-concepts/play/expedition-trial.png)

첫 경기에는 각자 기질, 무기와 스킬을 하나씩 뽑는다. 퇴근할 때쯤이면 스킬 둘, 특성 셋, 장비 세 부위, 궁극기와 [친구가 대신 뽑은 유물](docs/art-concepts/play/expedition-parcels.png)까지 채워진다. 무기에 따라 같은 스킬이 다른 기술로 변하고, 옷을 두세 부위 맞춰 입으면 세트 효과가 열린다.

- **F10**으로 이전 구역에서 넘어온 짐의 주소, 네 가지 확률과 실제 결과를 본다. 결산에서도 열 수 있다.
- **F9**에서 이번 구간의 [남은 방송](docs/art-concepts/play/signal-last.png)을 본다. 수첩에서는 정규 원정에서 목격한 방송을 본다.
- **F8**에서 [짝짝이 장비](docs/fortune-expedition.md#짝짝이-장비)를 본다. 장비 세 부위가 모두 다른 계열이면 표적 × 효과 × 신발로 64가지 추가타가 생긴다. 도장판에는 직접 쓴 조합과 동료가 쓴 조합이 각각 남는다.
- **F7**에서 [돌발 탑승](docs/fortune-expedition.md#돌발-탑승)을 본다. 첫 적이 퇴장한 뒤 보통 표로 움직이는 직원 한 명이 실제로 기구에 탄다. 부서와 장비 단계에 따라 위력이 바뀐다.
- **F6**에서 [부업과 합작기](docs/fortune-expedition.md#부업-도장과-합작기)를 본다. 일반전에서 동료를 때려 부업 도장을 받았다면 보스전의 합작기가 한 번 늘어난다. 주력과 보조가 16가지 조합을 만들고 무기 변형과 세트가 합작기를 키운다.
- **[직원증](docs/art-concepts/play/expedition-chances.png)**에서 다음 부품, 스킬 변형과 세트 확률을 본다. 경기 전에는 우리 팀의 행동 확률과 이번 경기 예상 승률이 함께 나온다.
- **[근무 수첩](docs/fortune-expedition.md#내일도-남는-것)**에는 부품 224종, 전투 120곳의 기록, 명찰 16개, 엽서 12장과 선물 사진이 남는다. 보스에게 져도 근무 한 칸을 받는다.
- **막차원정-도감.html**을 열면 인터넷 없이 빌드를 비교하고 부품을 검색할 수 있다. 원정 지도에서 구역을 고르면 전투 화면과 고유기, 직접 뽑아 볼 수 있는 턴 추첨표가 나온다. 소스에서는 [직원증 도감](docs/fortune-guide.html)을 브라우저로 연다.

[구간별 보상과 16계열의 조합표](docs/fortune-expedition.md) · [빠른 한판의 합동기 5초 보기](docs/preview/Sillyeok-PC-0.15.0-Duet.gif) · [폐장조 원화](docs/art-concepts/closing-crew-prompts.md)

인터넷 방은 [iroh 공개 중계망](https://www.iroh.computer/pricing)을 사용한다. 방장이 게임을 종료하면 방이 닫힌다. 같은 사설망이면 **LAN · 직접 연결**을 쓸 수 있다.

빌드에는 Unity 6.3 LTS, .NET 10 SDK와 Rust MSVC x64가 필요하다. Windows에서 `./Build-Unity.ps1 -Target Festival`을 실행하면 `dist/Festival/Sillyeok.exe`가 나온다. 도감을 넣어 압축할 때는 Node.js도 쓴다. [빌드와 검사 방법](docs/fortune-play.md#로컬-빌드) · [이전 버전 기록](https://github.com/sanu1227/MoneyTown/blob/02129e8/README.md)

---

## 기존 버전 보관 · MoneyTown 0.33.0

아래 소개와 화면, 거래 규칙은 기존 투자 게임에 해당한다. Unity의 기존 Main 씬과 빌드 명령은 그대로 사용할 수 있다.

<div align="center">
  <img src="assets/branding/banner.svg" alt="MoneyTown — 정보를 읽고, 당신의 판단으로 투자하세요" width="100%" />
  <p><strong>뉴스 속 단서를 해석하고, 가상 기업에 투자해 자산을 키우는 싱글 플레이 투자 게임.</strong></p>
  <p>
    <a href="#게임-화면">게임 화면</a> ·
    <a href="docs/player-guide.md">플레이 가이드</a> ·
    <a href="docs/development-guide.md">실행·빌드</a> ·
    <a href="docs/README.md">자료실</a> ·
    <a href="docs/roadmap.md">개발 계획</a>
  </p>
</div>

| 12개 가상 기업 | 3,000개 정보 상품 | 10단계 정보 등급 | 50,000원 일당 |
| :---: | :---: | :---: | :---: |
| 업종별 종목을 골라 거래 | 300개 사건 × 10등급 | 가격과 취재 깊이가 다른 단서 | 물류센터에서 다음 투자를 준비 |

## 게임 화면

<table>
  <tr><th align="center">거래소</th><th align="center">정보 가판대</th><th align="center">내 자산</th></tr>
  <tr>
    <td><img src="assets/screenshots/v0.20.0/exchange.png" alt="거래소: 주가 차트, 갱신 시간, 보유 주식과 주문 버튼" width="260" /></td>
    <td><img src="assets/screenshots/v0.20.0/information.png" alt="정보 가판대: 등급, 신뢰도와 가격을 표시한 봉인 정보" width="260" /></td>
    <td><img src="assets/screenshots/v0.20.0/portfolio.png" alt="내 자산: 포트폴리오, 물류센터 알바와 정기 예금" width="260" /></td>
  </tr>
  <tr><td align="center">차트를 보고 거래 수량 선택</td><td align="center">불확실한 단서의 가치를 판단</td><td align="center">자산을 관리하고 다음 투자를 준비</td></tr>
</table>

<table>
  <tr><th align="center">기업 분석</th><th align="center">다음 날 브리핑</th><th align="center">물류센터 알바</th></tr>
  <tr>
    <td><img src="assets/screenshots/v0.20.0/company-report.png" alt="신문 지면처럼 읽는 기업 지정 분석서" width="260" /></td>
    <td><img src="assets/screenshots/v0.20.0/daily-briefing.png" alt="뉴스 원인과 실제 주가 변동률을 함께 보여 주는 결산 창" width="260" /></td>
    <td><img src="assets/screenshots/v0.20.0/warehouse.png" alt="상자를 나르는 물류센터 작업 애니메이션의 한 장면" width="260" /></td>
  </tr>
  <tr><td align="center">근거와 조건을 읽는 투자</td><td align="center">왜 움직였는지 확인하는 시장</td><td align="center">하루를 써서 다시 마련하는 자금</td></tr>
</table>

2026-10-16, **v0.20.0 Windows 검증용 Unity Player**에서 새로 촬영한 실제 화면입니다. 테스트 데이터를 사용했으며 이미지 보정이나 UI 합성 없이 원본을 제공합니다. Android 실기기 캡처는 아닙니다. [원본 갤러리와 촬영 정보](docs/gallery.md)

## 어떻게 플레이하나요?

**단서를 읽고 → 종목을 고르고 → 거래하고 → 다음 날 결과를 확인합니다.**

‘게임박람회가 열린다’는 정보에서 게임 기업의 기회를 떠올릴 수 있습니다. 다만 정보의 신뢰도, 이미 반영된 가격, 거래 비용까지 판단해야 합니다. 더 비싼 정보는 기업명·사업 지표·조건을 구체적으로 보여 줍니다.

| 선택 | 게임에서 할 수 있는 일 |
| --- | --- |
| 주식 거래 | 12기업의 차트를 보고 매수·매도. 수량 직접 입력, **+10주**, 최대 매수, 보유 수량 선택 |
| 투자 성장 | 새 게임은 **1천~600만원**의 종목 가격. 저가·중가 6기업에서 시작해 고가 종목에 필요한 자금을 모으기 |
| 정보 구매 | 매일 무작위 봉인 정보 9건, 기업 지정 분석, 구매한 자료 보관과 후속 보도 |
| 시장 진행 | 30초부터 1시간까지 자동 갱신 간격 선택. 다음 날에는 더 큰 개장 변동과 원인 뉴스 |
| 자산 관리 | 포트폴리오, 거래·결산 기록, 3일 정기 예금, 성장 목표 |
| 다시 시작할 자금 | 현금 제한 없이 물류센터 알바. **일당 50,000원**, 하루 소모 후 결산 |
| 성장 이야기 | 도입부와 총자산 구간별 5장, 일러스트·전환 애니메이션·건너뛰기·다시 보기 |
| 첫 투자 안내 | 실제 거래소·정보·자산 화면의 버튼을 직접 사용하는 13단계 안내, 예금은 선택 |
| 소리와 움직임 | 원곡 배경음악 4곡 직접 선택·랜덤 재생, 효과음 8종. **설정**에서 음악·효과음 음량과 동작 줄이기 선택 |

[처음 플레이하는 사람을 위한 가이드](docs/player-guide.md)에서 화면별 조작과 첫 거래를 확인하세요.

## 실행하기

**Unity 6000.3.26f1 / C# / uGUI** 기반입니다. Android가 주 개발 대상이며 Windows 설치형 테스트 버전도 빌드합니다.

1. 저장소를 내려받습니다.

   ```bash
   git clone https://github.com/sanu1227/MoneyTown.git
   ```

2. Unity Hub에서 **`MoneyTown/unity` 폴더**를 프로젝트로 추가합니다.
3. `Assets/Scenes/Main.unity`를 열고 **Play**를 누릅니다. Game 뷰는 세로 비율로 설정합니다.

| 원하는 결과 | 프로젝트 루트의 PowerShell 명령 |
| --- | --- |
| Windows 설치 EXE | `.\Build-Installer.ps1` |
| Android APK | `.\Build-Unity.ps1 -Target Android` |
| Unity 없이 코어 검사 | `dotnet run --project tests/unity-core/UnityCoreChecks.csproj` |

Unity 라이선스·플랫폼 모듈과 각 빌드 도구가 필요합니다. 설치 EXE와 APK는 Git 소스에 포함하지 않습니다. [개발 환경·빌드·설치 가이드](docs/development-guide.md)에 준비물, 결과 경로와 저장 위치를 정리했습니다.

## 개발 자료

| 문서 | 담고 있는 내용 |
| --- | --- |
| [플레이 가이드](docs/player-guide.md) | 처음 시작하기, 거래, 정보 해석, 날짜 진행, 알바 |
| [게임 기획서](docs/game-design.md) | 경제 규칙, 콘텐츠 설계, 화면 기준, 확장 방향 |
| [구조 안내](docs/architecture.md) | Unity UI·게임 규칙·저장·정보 생성 흐름 |
| [정보 자료집](docs/information-catalog/README.md) | 등급별 3,000개 정보, [CSV](docs/information-catalog.csv), [매체별 문체 샘플](docs/information-catalog/style-samples.md) |
| [효과음 자료](docs/audio-assets.md) | 원본 효과음 8종, 미리듣기, 생성 코드와 파형 검사 |
| [스토리 자료](docs/story.md) | 장별 해금 기준·재감상·기존 진행 적용 |
| [이전 내레이션 기록](docs/opening-audio.md) | 0.27.0에서 제거한 음성 기능의 과거 제작 자료 |
| [배경음악 자료](docs/music-assets.md) | 원곡 4곡, 음악 구성, 생성 코드와 파형 검사 |
| [참고 자료 조사](docs/references.md) | 참고한 게임과 엔진·플랫폼 자료, 조사 당시 적용 아이디어 |
| [개발 계획](docs/roadmap.md) | 구현 완료, 검증할 부분, 향후 확장 후보 |
| [개발 노트](docs/development-log.md) | 날짜별 변경, 결정 이유, 검증과 남은 작업 |

## 현재 상태

**v0.33.0** — 눌러야 할 버튼 바로 옆에 **짧은 말풍선**이 나타납니다. 밝은 말풍선의 꼬리와 금빛 테두리로 현재 행동을 알려 주며, 실제 버튼을 바로 눌러 진행합니다. 상단에는 작은 진행도와 중단 버튼만 남겨 차트와 기사를 넓게 볼 수 있습니다. 첫 선언·카툰 도입부, 실제 자산을 사용하는 13단계 행동과 선택 예금은 유지합니다. [이야기 구성](docs/story.md) · [플레이 가이드](docs/player-guide.md)

<img src="assets/screenshots/v0.27.1/opening-title.png" width="280" alt="첫 멘트를 중앙의 세 줄 자막과 금빛 강조로 보여 주는 도입부" />
<img src="assets/screenshots/v0.33.0/buy-bubble.png" width="280" alt="매수 버튼 옆의 짧은 말풍선과 금빛 강조" />
<img src="assets/screenshots/v0.33.0/next-day-bubble.png" width="280" alt="다음 날 버튼을 가리키며 주변 버튼을 피하는 말풍선" />

효과음 8종과 짧은 화면 움직임도 유지합니다. 배경음악 카드 아래의 **소리와 애니메이션**에서 효과음 음량(기본 50%)과 동작 줄이기를 별도로 조절합니다. 동작 줄이기에서는 알바도 정지 장면으로 표시하며 작업 시간과 보상은 같습니다. [효과음 미리듣기와 원본](docs/audio-assets.md)

v0.20.1의 가격표 적용과 자산 보존도 유지합니다. 보유 평가액을 새 가격의 정수 주식과 나머지 현금으로 환산해 **총자산과 날짜를 보존**합니다. 초기 100만원으로 6기업에 투자할 수 있고 나머지는 자금을 모아 구매합니다.

기존 저장은 원본 사본을 남긴 뒤 한 번만 변환합니다. 과거 거래·결산·구매 정보는 당시 가격을 유지하고 전환 전 자료임을 표시합니다. 새 게임으로 초기화할 필요가 없습니다. [가격표와 적용 안내](docs/player-guide.md#저가-종목에서-고가-종목으로)

아래 표는 **v0.33.0**의 검증 결과입니다. [스토리 화면](docs/gallery.md) · [배경음악 듣기](docs/music-assets.md) · [효과음 미리듣기](assets/audio/preview.wav)

| 검증 | 확인 범위 |
| --- | --- |
| Unity 코어 **84개** | 실제 거래와 안내 진도 동시 저장, 형식 13과 형식 1~12 호환, 이야기·자산·가격 이전·거래 규칙 검사 통과 |
| 기존 수익 규칙 비교 | 0.20.0 가격표로 1,536건 가격 비교·구매 가능한 768건 왕복 거래 검사. [측정 조건과 결과](tests/investment-growth/README.md) |
| UI **744개 × 2개 화면 크기** | 480×960·360×800 실제 Windows Player 검사 통과. 두 줄 말풍선·안전 영역·대상/주변 활성 버튼 비중첩, 13단계 실제 포인터 도달, 스크롤·레이아웃 변경·기사 위치·저장·재개 검사 |
| Windows 설치·업데이트 | 0.33.0 설치·재설치의 배포 파일 146개 일치, 기존 저장·설정 보존 확인 |
| Android APK | v0.33.0 ARM64 빌드 완료. **실제 Android 기기 검증은 진행 전** |

다음 단계는 Android 기기의 터치·안전 영역 확인과 장기 플레이 밸런스 점검입니다. 사업·부동산·채권 등은 [확장 후보](docs/roadmap.md)이며 아직 구현하지 않았습니다.

## 저장소 둘러보기

```text
unity/       현재 Unity 게임 · 씬 · 리소스 · 프로젝트 설정
content/     사건 원안과 매체별 정보 본문
tests/       코어 검사 · 사건 연관성 측정 · 전략 비교
scripts/     정보·효과음·배경음악 생성 · UI 검사 · 설치 검증
packaging/   Windows 설치 프로그램 설정
docs/        기획 · 플레이/개발 가이드 · 개발 노트
assets/      브랜드 배너 · 실제 게임 캡처 · 오디오 미리듣기
android/     이전 Kotlin 구현 보관
prototype/   이전 웹 프로토타입 보관
```

작업은 **변경 → 검증 → 개발 노트 → 한국어 커밋 → GitHub 업로드** 순서로 기록합니다. `main`에서 개발하며 첫 기준 태그는 [`v0.18.2`](https://github.com/sanu1227/MoneyTown/tree/v0.18.2)입니다. [개발 규칙](AGENTS.md)

---

모든 기업과 뉴스는 게임용 창작입니다. 실제 주식 거래·실시간 금융 데이터는 연결하지 않습니다. 포함된 한국어 글꼴의 라이선스는 [SIL Open Font License](unity/Assets/Resources/OFL.txt)를 확인하세요.
