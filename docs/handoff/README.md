# 실력겜 개발 이어서 하기

2026-12-30 KST. [12월 22일 14시 26분의 인수인계](2026-12-22/README.md)는 재개 전 기록이다. 그 문서의 세 항목을 이미 마쳤다. `crew-spring.patch`를 다시 적용하거나 `gear-preview.tsv`를 게임 파일 위에 덮지 않는다.

## 최근 변경 찾기

- [0.96 첫 플레이 점검](../fortune-qa.md#096-처음부터-끝까지)과 [조작 안내](../fortune-start.txt)를 먼저 본다. 첫 솔로 플레이와 홈의 T에서 한 턴을 연습한다. 오프닝을 봤는지와 튜토리얼을 끝냈거나 건너뛰었는지는 따로 저장한다. 난이도는 새 경기가 시작될 때 한 번만 뽑고 재접속 때 유지한다. 이전 버전 방장은 기존 설정을 쓴다.
- Unity 빌드 후 `Build-Unity.ps1`이 게임 코드, 중계소, 연결 프로그램의 해시를 한 번에 기록한다. QA와 패키징은 이 기록을 대조한다. 새 빌드를 만들 때 예전 중계기 폴더를 복사하지 않는다.

- [0.93](#093에-포함한-작업)에서 [카드 허세와 오발](../fortune-review.md#093-허세와-오발), [피해와 회복](../art-concepts/play/turn-mixed-hp.png), [장비와 리본](../art-concepts/play/gear-final-receipt.png)을 확인한다.

- [0.92](#092에-포함한-작업)에서 [강타와 착지](../fortune-review.md#092-강타와-착지), [동작 16장](../art-concepts/play/weight-motion.png)과 [실행판 확인](../fortune-review.md#092-실행판과-성능-확인)을 본다.

- [0.91](#091에-포함한-작업)에서 [카드별 궤적](../fortune-review.md#091-공격-모양과-합동기)과 [합동기, 원정 강타](../fortune-turns.md#누가-같이-쳤어)를 확인한다.

- [0.90](#090에-포함한-작업)에서 네 직원의 타격과 합동기, [승패에 따른 표정](../fortune-review.md#090-전투-연출)과 [화면 효과 설정](../art-concepts/play/fireworks-settings.png)을 확인한다.

- [0.89](#089에-포함한-작업)에서 첫 카드 결과, [반격](../art-concepts/play/counter-answer.png), 지난 턴 느린 재생, 방 코드 붙여넣기와 원정 결말을 확인한다. [자체평가와 증거](../fortune-review.md#089-자체평가)도 있다.
- [0.88](#088에-포함한-작업)에서 타격과 반격, 지난 턴 바로 보기, 장비 설명과 원정 결산을 확인한다. [플레이 점검표](../fortune-review.md)에는 채점 근거와 확인하지 못한 범위가 있다.
- [0.87](#087에-포함한-작업)에서 첫판, 동작 선택, 확률표, 지난 턴과 결산의 기본 화면 및 단축키를 확인한다.
- [0.86](#086에-포함한-작업)에서 순서표와 같은 별명의 친구를 구분하는 방법을 확인한다.
- [0.85](#085에-포함한-작업)에서 일반전의 연쇄 격파, 부스 연출, 다트의 점수 경로와 사진을 확인한다.
- [0.84](#084에-포함한-작업)에서 합동기의 충전과 사용, 배속 타격 연출을 확인한다.
- [0.83](#083에-포함한-작업)에서 이름표, 말풍선, 사진 넘기기를 확인한다.
- [0.82](#082에-포함한-작업)에서 난입과 착지, 타격별 체력 기록을 확인한다.
- [0.81](#081에-포함한-작업)에서 원정의 목표, 일반전 피격, 지난 턴의 열쇠 표시를 확인한다.
- [0.80](#080에-포함한-작업)에서 개인 확률과 카드 공개, [0.79](#079에-포함한-작업)에서 장비 조합과 합동기 오발 연출을 확인한다.
- 현재 실행판과 검증 범위는 [실행판과 작업 브랜치](#실행판과-작업-브랜치), 다시 시작할 지점은 [다음 작업](#다음-작업)을 본다.

## 12월 22일 인수인계 후 처음 마친 작업

| 작업 | 반영 위치 | 확인한 내용 |
|---|---|---|
| 중단했던 이름표와 발밑 표시 검사 | `468f3a1` | Crowd 네 묶음, Actions, Gauges |
| 네 직원의 준비 자세와 장전음 | `a327806` | [합동기](../art-concepts/play/turn-spring-duet.png), 발 고정, 연출 끄기, 배속, 4인 방 |
| 첫 원정 장비 줄여 읽기 | `cffb2fd` | [두 줄 요약](../art-concepts/play/opening-hand-tips.png)과 [전체 설명](../art-concepts/play/opening-hand-detail.png), 112장, 키보드·마우스, 동료 화면 |
| 배속 타격 정지와 비교 영상 | `b89365d` | [2배속 강타](../art-concepts/play/turn-fast-pop.png), 2,880가지 프레임 배치, 4인 방, 선택 자막 |
| 긴 이름표와 응원 말풍선 | `a365e5a` | [DJ 콩 얼굴](../art-concepts/play/turn-clear-dj.png), 18,428장, 말풍선 63,600개, 가림 및 가로 거리 212 초과 0건 |

## 유지할 방향

- 콘텐츠 수를 늘리는 작업은 보류한다. 전투 타격감, 눈에 띄는 한 가지 연출, 초보자가 읽기 쉬운 UI, 캐릭터 동작, 기존 규칙을 활용한 빌드 순서로 살핀다.
- 파도랜드 폐장조, 순수 운, 팀 체력, 동시 선택 턴제, 개인별 결과 공개를 유지한다. 준비 동작이나 배속이 추첨과 실제 체력에 영향을 주지 않는다. 대상과 결과는 맞는 순간에 보여 준다.
- 사용자에게는 완료, 지금, 남은 작업을 짧게 나눠 알려 준다. 전체 기록은 로컬 `dist/실력겜-완료작업.html`에 있다. 커밋 뒤 `node scripts/Build-FestivalHistory.cjs`로 다시 만든다.
- 루트 AGENTS.md를 따른다. 검사용 플레이어와 배포판을 구분한다. Unity 실행은 로컬 PC에서 한다. 같은 PC에서 중계소를 거친 네 클라이언트 검증과 다른 집 PC 사이의 검증을 구분한다.

## 재개할 때

먼저 `git status -sb`, `git log -5 --oneline`, `Get-PSDrive C`를 확인하고 [개발 기록](../development-log.md)의 마지막 항목을 읽는다. 화면 검사는 `scripts/Test-Festival.ps1`을 이용한다. 영상은 `-MovieName`에 기존 파일과 겹치지 않는 이름을 준다. 완료된 검사의 임시 캡처는 스크립트가 정리하므로 기본 실행에 `-KeepCaptures`를 붙이지 않는다.

## 실행판과 작업 브랜치

- 현행 Windows 개발판 `v0.96.0-preview`의 실행 파일은 `dist/Festival/Sillyeok.exe`다. `dist/Sillyeok-PC-0.96.0-preview.zip`은 341,257,191바이트다. 소스와 태그는 GitHub에 올리고 실행판과 영상은 로컬에 둔다.
- SHA-256은 `FCB0C319F595FF7C0F07EB2E1EB1491F22874680E524CD45BDB166CA2AC31244`이다. ZIP의 491개 파일과 일반판 시작을 확인했다.
- `scripts/Test-Festival.ps1`에서 `-Mode Tutorial`은 한 턴 연습, `-Mode Brief`는 실전과 직전 전투 열기, `-Mode Pictures`는 도장과 판정 결과를 확인한다. [새 프로필로 직접 해 보기](../fortune-qa.md#검사판에서-화면만-보고-플레이하기)는 검사판 전용이다.
- 이전 Windows 개발판 `v0.95.0-preview`의 압축본 `dist/Sillyeok-PC-0.95.0-preview.zip`은 341,254,813바이트다. SHA-256은 `6C155682D56F3C89EDAFC5AC0A5877073B0E9C7E2F299935B6D80820F34DFC32`이다.
- 이전 Windows 개발판 `v0.94.0-preview`의 압축본 `dist/Sillyeok-PC-0.94.0-preview.zip`은 341,252,490바이트다.
- SHA-256은 `144C182C3A893A11EF2463A2BFA6A21782E0EC6EC5815AF00A549A4EB0AD7B7B`다. 491개 항목의 내용이 실행 폴더와 일치한다. 시작 안내, 상세 안내, `모험-도감.html`이 포함된다. 게임과 중계 프로그램은 같은 ZIP에서 꺼내 쓴다.
- [입장, 전투, 모험과 결과 검증](../fortune-qa.md)에 실제 화면과 테스트 범위를 남겼다. 일반판의 Direct3D 11 시작과 그림 119개, 동봉 중계소의 응답도 확인했다.
- 이전 Windows 개발판 `v0.93.0-preview`의 압축본 `dist/Sillyeok-PC-0.93.0-preview.zip`은 341,292,371바이트다.
- 이전 Windows 개발판 `v0.92.0-preview`의 압축본 `dist/Sillyeok-PC-0.92.0-preview.zip`은 341,289,160바이트다. 첫 타격을 미리 준비하는 `8039c37`이 포함됐다.
- ZIP의 SHA-256은 `5A26902B11B6D72DC2B730A468525CCB1545B112582D317F2CE9498502F15988`이다. 일반판의 Direct3D 11 시작, 그림 119개 로드, ZIP 491개 파일을 확인했다. 빌드 표시 파일과 중계소 디버그 심볼은 압축에서 제외한다. [실행 및 첫 타격 검사](../fortune-review.md#092-실행판과-성능-확인)를 참고한다.
- [0.92 영상 안내](../fortune-review.md#092-영상으로-비교하기)에서 양쪽 버전의 동작을 나란히 담은 18초 영상과 24장면의 53.5초 영상을 확인한다. `dist/Power-092.gif`는 6.45초 미리보기다. 실행판과 영상 파일은 Git에 넣지 않는다.

- 이전 Windows 개발판 `v0.91.0-preview`의 압축본 `dist/Sillyeok-PC-0.91.0-preview.zip`은 338,312,278바이트다. 소스는 버전 태그에서 찾는다. GitHub Releases에 실행 파일을 올리지는 않았다.
- ZIP의 SHA-256은 `0A16A4683DFA0B17DEDDC8E634F45ACAE9CD011C622FF67C633D6593D115CC31`다. 491개 파일이 실행 폴더와 일치한다. 시작 안내 24줄, 상세 안내 840줄, 도감과 라이선스를 포함한다. 일반판의 Direct3D 11 시작과 그림 115개 로드, 중계소 응답을 확인했다.
- 같은 PC의 Windows 검사판으로 2·4인 2배속과 3인 1.5배속 경기, 손님 재접속과 재경기를 마쳤다. 동봉 중계소의 2·3·4인 방에서 카드 입력 75건과 결과 239건을 대조했다. [4인 방의 마지막 합동기](../art-concepts/play/duets-room.png)와 [성능 검사 범위](../fortune-review.md#091-실행판과-성능-확인)를 참고한다.
- 일반 설정에서 720p와 1080p 성능 검사를 마쳤다. 예전 임시 CPU 제한은 해제했다. 다음 검사는 프로젝트의 기본 빌드와 검사 스크립트를 그대로 쓴다.
- 0.91 영상은 `dist/Sillyeok-PC-0.91.0-Duets.mp4`(53.5초), 합동기만 모은 무음 미리보기는 `dist/Duets-091.gif`(9초)다. 건우와 시후의 성공은 33.5초, 오발은 49.5초에서 시작한다.

- 이전 Windows 개발판 `v0.90.0-preview`의 압축본은 `dist/Sillyeok-PC-0.90.0-preview.zip`이다. 크기는 338,298,153바이트다. 버전은 `main`과 태그에 보존한다. GitHub Releases에 파일을 올리지는 않았다.
- SHA-256은 `441454FFE8EB24680C8758651F59EB61E932ABD34928EBEEF56FA73ED71AB795`이다. ZIP의 491개 파일과 실행 폴더의 내용이 일치했다. 시작 안내 24줄, 상세 안내 836줄과 도감, 라이선스를 확인했다. 일반판은 Direct3D 11에서 그림 115개를 읽고 버전 0.90.0으로 시작했다.
- Windows 검사판에서 960×540과 1024×768 두 창으로 2배속 전투, 재접속, 결과와 재경기를 확인했다. [전투 영상과 검사 결과](../fortune-review.md#090-전투-연출)에 수치와 한계를 기록했다.
- 동봉한 `FortuneRelay.exe`에 같은 PC의 C# 검사 클라이언트를 붙였다. 2인 10턴, 3인 19턴, 4인 10턴에서 선택 117건과 각 참가자에게 공개한 371건이 일치했다. 방장과 손님은 합계 6회 복귀했고 중복 입력 6건은 무시됐다. 2인 방에서 결승 장면을 함께 재생했다. 다른 집과의 연결은 별도 확인이 필요하다.
- 28초 영상은 `dist/Sillyeok-PC-0.90.0-Fireworks.mp4`에, 마지막 4.5초 무음 미리보기는 `dist/Fireworks-duet-090.gif`에 있다. 첫 화면에서 **F2 → / → #716 → Enter**로 회복 시연을 연다. 오발은 **#717**로 검색한다.

- 이전 개발판 `v0.89.0-preview`의 압축본은 `dist/Sillyeok-PC-0.89.0-preview.zip`이다. 338,273,526바이트다. 소스는 `main`과 버전 태그로 보존하고 GitHub Releases에는 파일을 올리지 않았다.
- 압축 파일의 SHA-256은 `A8E83A1FF070EBED8831F3B4003C5559A392E634A6628D5FBDE2CBDD900AACD0`다. 491개 파일의 내용이 실행 폴더와 일치했다. 시작 안내 24줄, 상세 안내 834줄, 도감과 라이선스를 포함한다. 일반판에서 Direct3D 11, 그림 115개와 버전 0.89.0, 로컬 중계소의 응답을 확인했다.
- 동봉한 `FortuneRelay.exe`에 같은 PC의 C# 검사 클라이언트를 연결했다. 2인 21턴, 3인 11턴, 4인 14턴에서 카드 131장과 각자 본 결과 407건이 일치했다. 방장과 손님이 총 6회 복귀했고 중복 입력 6건은 무시됐다. 2인 방에서 마지막 장면도 같이 봤다.
- Windows 검사판에서 초대 후 전투와 결산에 각각 재접속했다. 인터넷을 거친 두 창과 로컬 중계소의 네 창을 같은 PC에서 실행했다. [두 명의 원정 기록](../fortune-review.md#두-창으로-막차-원정-완주), [인터넷 방에서 결산 복귀](../fortune-review.md#인터넷-초대부터-결산-복귀까지)를 참고한다.
- 0.89의 영상은 `dist/Sillyeok-PC-0.89.0-Replay.mp4`와 `dist/Sillyeok-PC-0.89.0-Counter.mp4`다. [검사 방법과 자막](../fortune-review.md#비교-영상-두-편)은 점검표에서 찾는다.
- 이전 개발판 `v0.88.0-preview`의 압축본은 `dist/Sillyeok-PC-0.88.0-preview.zip`이다. 338,261,276바이트다.
- 0.88 ZIP의 SHA-256은 `F42F928F7FDB4418F300B47BE21F560DB09FA0404393AA598969D021D33BF1E1`이다. 실행 폴더와 대조한 491개 파일이 일치했다. 시작 안내는 24줄, 상세 안내는 825줄이다. Windows 일반판에서 Direct3D 11로 시작해 그림 115개와 버전 0.88.0을 읽고 로컬 중계소의 응답을 확인했다.
- 0.88 묶음에 든 `FortuneRelay.exe`에 같은 PC의 C# 검사 클라이언트를 연결했다. 2인 방 9턴, 3인 방 20턴, 4인 방 17턴에서 카드 146장과 각자 본 결과 488건을 대조했다. 세 방에서 방장과 친구가 각각 한 번씩 복귀했고 중복 제출 6건을 무시했다. 2인 방에서 마지막 장면도 공유했다.
- 이전 실행판 `v0.87.0-preview`의 압축본은 `dist/Sillyeok-PC-0.87.0-preview.zip`이다. ZIP의 491개 파일을 대조하고 Windows에서 실행했다. GitHub Releases에 파일을 올리지 않았다.
- 0.87 패키지의 중계소에 같은 PC에서 C# 검사 클라이언트를 붙였다. 2·3·4인 방을 열어 선택 108건과 공개 332건, 재접속과 중복 방지를 확인했다. 2인 방에서 마지막 장면도 공유했다. 이와 별도로 같은 PC에서 Windows 검사 앱 두 개로 재접속과 재경기를 확인했다. 서로 다른 집에서의 접속은 확인하지 않았다.
- 타격 영상은 `dist/Sillyeok-PC-0.69.0-Pace-KO.mp4`에 있다. 0초에 1배, 6초에 1.5배, 10초에 2배로 같은 턴을 재생한다. 자막이 안 보이면 플레이어에서 한국어 트랙을 켠다. [자막 원본](../preview/Sillyeok-PC-0.69.0-Pace.ko.srt)도 있다.
- 검사용 빌드는 `dist/FestivalQA`이며 이후 작업을 담고 있을 수 있다.

## 0.70에서 추가한 작업

[다음 장비의 조합 미리보기](../fortune-expedition.md#다음-장비가-내-조합을-어떻게-바꿀까)를 반영했다. 직원증의 **조합 확률**이나 다음 빈칸의 **뽑힐 후보 보기**로 진입한다. 16계열 후보 1,008건과 실제 지급 32건, 4인 방의 개별 고정을 검증했다. 0.70부터 실행판에 포함되어 있다.

[동작별 타격](../art-concepts/play/turn-gesture-press.png)도 반영했다. 0.70.0 비교 영상 `dist/Sillyeok-PC-0.70.0-Gesture-KO.mp4`에서 6초마다 직원이 바뀐다. 같은 직원을 네 번 재생하며 피해와 발표 시점을 고정해 모양과 소리를 비교했다.

## 0.71에서 추가한 작업

[선택 안내](../fortune-turns.md#내-표가-찍혔을까)를 고쳤다. 마우스와 방향키의 확정 방법, 자동 선택과 일시 정지, 방에서 표를 받기 전후를 구별한다. 800×450 전투와 크기가 다른 네 창의 방장·손님 검사를 마쳤다.

[추첨 표](../art-concepts/play/ticket-press.png)의 아랫단이 소리에 맞춰 여섯 번 잘린다. 손이나 번호로 결과를 바꿀 수 없다. 0.71.0 작업본의 첫 경기는 `dist/Sillyeok-PC-0.71.0-Opening.mp4`다. 같은 폴더에 자막 파일도 있다. 이 영상은 0.71 버전 번호를 붙이기 전 녹화했다. 영상 이후에 지난 턴 사진과 합동기 게이지가 바뀌었다.

[지난 턴의 행동 확률](../fortune-turns.md#지난-턴을-한-타씩)을 반영했다. 빠른 한판의 일반 표에서 첫 타만 다룬다. 4인 오발 20% 중 건우에게 맞을 확률은 5%다. 인기 폭발이면 지정된 한 명에게 모두 간다. 2~4인 60경기와 재접속 시점의 기록을 검사했다.

[한 타씩](../art-concepts/play/turn-photo-arc.png)에서 전투와 같은 동작을 보여 준다. 보통 한쪽의 체력만 남기고 [완장 폭탄](../art-concepts/play/turn-photo-bomb.png)처럼 두 쪽이 바뀌면 양쪽을 표시한다. [2.5%처럼 정확히 나누어지는 값](../art-concepts/play/turn-odds-capped.png)에 붙던 약도 제거했다.

[자동 합동기](../art-concepts/play/team-auto-ready.png)와 [실제로 둘이 뛸 때](../art-concepts/play/team-duet-link.png)를 구분했다. 다음 차례의 표적이나 피해가 미리 보이면 안 된다. 게이지와 두 초상화는 현재 보이는 순서를 기준으로 그린다.

## 0.72에서 추가한 작업

일반 플레이와 같은 동시 선택 턴제 검사는 `-Mode TurnMarathon -Minutes 6`으로 돌린다. 사진을 열어 자동 선택을 멈추고 닫은 뒤, 결산에서 바로 재경기하거나 보관함으로 돌아가 다시 시작한다. 예전 실시간 방 검사는 `-Mode Marathon`으로 유지한다. [두 화면의 기록 대조](../fortune-play.md#화면-크기나-원화가-바뀐-뒤-비교하기)는 같은 모드끼리만 한다.

[자기 공격이 되돌아오는 장면](../art-concepts/play/turn-rebound.png)은 기본 동작의 첫 타격 중 장비와 합동기가 없는 경우다. V를 줄이면 화살촉부터 사라진다. 소리는 효과음 설정을 따른다. `-Mode Actions`로 네 명의 동작을, `-Mode Sound`로 고무줄 소리와 음소거를 확인한다.

[결정타](../art-concepts/play/quick-last-eye.png)는 맨 위에, 각 경기에서 고른 명장면은 아래 카드에 표시한다. `-Mode Highlights`가 추첨 번호 826366247의 첫 턴 탈락, 합동기, 즉시 판정, 금박과 긴 이름을 검사한다. 전투 기록과 재생할 명장면은 건드리지 않았다.

검사용 인쇄물도 완료한 화면과 같은 기준으로 보관한다. `-Mode Stamps`로 사원증과 사고첩을, `-Mode Press`로 신문과 기념사진을, `-Mode Turns`로 블랙박스를 확인한다. 개인 및 예전 검사 폴더의 `FrontPages`는 보존한다. [세부 기준](../fortune-play.md#검증-저장공간)

[공격 대상 비교 영상의 자막](../preview/Sillyeok-Return-Compare.ko.srt)과 `dist/Sillyeok-Return-Compare-KO.mp4`가 있다. 0초 건우, 4.5초 해나, 9초 보리, 13.5초 시후 순이다. 같은 직원이 같은 동작으로 상대와 동료, 자신을 차례로 맞힌다. 일반 전투의 추첨 번호를 골라 찍었다. `-Mode ReturnClip`으로 다시 녹화할 수 있다.

결산의 **0 결정타** 또는 **0 판정**을 누르면 [승패를 가른 마지막 연쇄](../art-concepts/play/quick-finish-play.png)가 재생된다. **F**로 보관하고 **C**로 [신문](../art-concepts/play/quick-finish-press.png)을 뽑는다. 추첨으로 끝났다면 검은 표와 시간 초과를 구별한다. 이유가 없는 예전 파일에는 최종 판정으로 표시한다.

**0 → G**로 [결정타를 같이 보자고 초대](../art-concepts/play/quick-finish-invite.png)한다. 같은 방에서 **G**로 참여한 친구만 [마지막 연쇄](../art-concepts/play/quick-finish-together.png)를 함께 본다. 구버전이 섞였을 때는 원래 명장면과 빙고 초대만 열린다.

[칼퇴 승인](../art-concepts/play/ruling-approved.png)은 금색 체크, [단체 해고](../art-concepts/play/quick-finish-draw.png)는 빨간 가위표, [시간 초과](../art-concepts/play/ruling-timeout.png)는 동전이다. V를 약하게 하면 표가 멈추고 끄면 큰 표가 사라진다. 실제 당첨, 재생, 신문은 각각 Pictures, Highlights, Press로 검증한다.

## 0.73에서 추가한 작업

[첫 선택](../art-concepts/play/turn-first-choice.png) 때 버튼 옆에 네 장 모두 확률이 같다고 쓴다. 마우스나 방향키로 미리 봐도 안내가 남는다. [온라인 제한 시간과 준비 인원](../art-concepts/play/turn-first-countdown.png)을 함께 확인한다.

판정 소리는 체크에서 올라가고 가위표에서 내려간다. 시간 초과에는 동전이 세 번 튄다. 과거 판정이 불분명하면 짧은 타격만 쓴다. 자동 검사는 Sound와 Highlights, Pictures에 있다.

판정 비교 영상 `dist/Sillyeok-Rulings-KO.mp4`는 0초 칼퇴 승인, 5초 단체 해고, 10초 끝장 추첨 순서다. [자막](../preview/Sillyeok-Rulings.ko.srt)을 확인한다. 테스트용 `RulingClip`은 음성과 화면을 함께 녹화한다.

[적 차례](../art-concepts/play/turn-rival-focus.png)와 [동료 합동기](../art-concepts/play/turn-friend-focus.png)를 비교한다. 공개 때만 대사를 전부 보여 주고 전투로 넘어가면 대기 중인 사람의 대사를 접는다. 결과는 해당 차례 한 곳에 기록한다.

[점프](../art-concepts/play/ticket-try-jump.png)에서 [착지](../art-concepts/play/ticket-try-land.png)까지 확인한다. 동작을 미리 볼 때 준비와 복귀는 이 컴퓨터에서만 재생한다. 네 명이 표를 다 찍은 뒤부터 함께 보인다. 동작이 끝나도 초점이 같은 카드에 있으면 반복하지 않는다.

0.73 묶음의 SHA256은 `7E0A65A95FB12A4AD68273BD290D5A23AED92F91821D9A41D8673D28ABE9EC58`이다. 첫 동작 안내, 결승 판정음, 동료 대사와 착지가 포함된다. 압축본에서 재현하려면 시작하기.txt 첫 네 단계를 따라간다. [배포 커밋](https://github.com/sanu1227/MoneyTown/commit/36073fa)과 태그를 확인했다.

## 0.73 이후 작업

[원정 사진의 카드 확률](../fortune-turns.md#지난-턴을-한-타씩)을 추가했다. 빠른 한판의 행동 확률과 구분한다. 직전 카드 한 장과 사용 직후의 남은 패로 계산한다. 다음 손패로 다시 섞인 패는 세지 않는다.

[동시 선택 검사](../fortune-play.md#연속-플레이-검사)는 `--stamps all`로 실행한다. 배포 중계소 경로를 덧붙이면 해당 파일로 같은 PC의 세 방을 검사한다. 실제 입력과 다른 사람의 화면에 공개된 동작을 대조한다.

[한 명의 4타](../art-concepts/play/turn-four-punches.png)와 [두 사람의 3연쇄](../art-concepts/play/turn-two-pass.png)를 비교한다. 같은 사람이 이어서 행동할 때만 이름 대신 타수와 홈을 보여 준다. 지나간 차례를 보려면 다음 손패에서 직전 턴을 연다.

[해저 터널의 보리](../art-concepts/play/turn-bori-self-three.png)를 본다. 위에서 보리가 자신을 맞힌 사실과 팀 피해 2가 보이고, 아래에서는 보리 발밑에 −2가 뜬다. `-Mode Gauges -GaugeSets 6`으로 모든 일반전 조합을 검사한다. `FESTIVAL_GAUGE_TARGET`의 closer는 다른 인물의 몸이 숫자에 더 가까운 표본 수다.

[유령의 집](../art-concepts/play/street-fan-guard.png)에서 직격 10 중 3을 막았다. 주 표적은 −7, 노란 표 셋은 각 −1, 순서표의 적 피해는 −10이다. `-Mode Actions -SavePrefixes signs`에서 야근과 철야를 비교한다.

[보호받는 적의 머리 위로 가는 안전모](../art-concepts/play/street-fan-guard.png)와 [자기 열쇠 위의 하트](../art-concepts/play/street-heart-key.png)를 확인한다. 반장 방어는 `-Mode Bands`, 추가 피해와 함께 움직일 때는 `-Mode Actions -SavePrefixes signs`로 검사한다.

노란 표 하나당 한 번씩 짧게 종이를 찍는다. 직격 뒤 45ms에 첫 소리가 나고 이어지는 소리는 52ms 간격이다. `-Mode Sound`로 세 파형을 검사하고 `-Mode Actions`로 실제 전투에서 표의 장수와 퇴장음 우선순위를 확인한다.

직격과 추가 피해의 비교 영상은 `dist/Sillyeok-Splash-KO.mp4`다. 0초와 3초부터 각각 한 장, 두 장이다. 6초에 안전모, 9초에 체력 1로 버티는 반장과 노란 표 세 장을 본다. 다시 찍으려면 [영상 검사](../fortune-play.md)의 SplashClip을 사용한다.

## 2026-12-22 KST 중단 위치

중단 당시에는 검사용 `dist/FestivalQA`에만 0.73 이후 변경이 있었다. 일반 실행판과 배포 ZIP에 반영한 버전은 **0.74.0**이다. 영상과 오프라인 완료 목록은 이 PC의 `dist`에 보관한다. 새로 받은 저장소에서는 위 명령으로 영상을 다시 녹화하고 [한국어 자막](../preview/Sillyeok-Splash.ko.srt)을 같이 쓸 수 있다.

## 2026-12-23 KST 재개

`node scripts/Build-FestivalHistory.cjs`로 만든 완료 목록에서 **플레이 영상**을 연다. 직격과 주변 피해, 결승 판정, 공격이 돌아오는 대상의 순서로 자막판과 원본을 나란히 골라 볼 수 있다. 한국어 자막판은 브라우저에서도 자막을 켜서 연다. 개수는 이 PC의 `dist`에 보관한 영상에 따라 달라진다.

[친구 방 참가](../art-concepts/play/letter-ready.png) 버튼은 입력이 끝나야 보인다. 남은 칸과 바꿀 글자의 번호는 같은 자리에서 안내한다. `-Mode Entrance -SavePrefixes partial,correct,filled`로 확인한다.

[직격 피해](../art-concepts/play/street-fan-guard.png)는 짙은 바탕에 큰 숫자, 주변 피해는 노란 표에 작은 숫자로 표시한다. `-Mode Actions -SavePrefixes signs3,signs4`와 `FESTIVAL_DIRECT_PLATE_OK`를 확인한다.

## 0.74의 확인 지점

묶음의 SHA256은 `9C45373A29F9E5F2CB912618AFE11F4B570CCFCA0392938B7794F3B616441343`이다. 0.73의 기준 커밋은 `36073fa`다. 새 실행판에서는 `-Mode Entrance`, `-Mode Actions`, `-Mode Sound`로 초대, 직격과 추가 피해, 효과음을 확인했다. 개발 작업의 CPU를 제한할 때 `-ProbeTimeoutMultiplier 5`로 검사용 대기 시간만 늘릴 수 있다.

## 0.75에 포함한 작업

첫 화면에서 F2, /를 누른 뒤 [야매 수리 10억 분의 1](../art-concepts/play/cinema-find-repair-rate.png)로 두 결말을 비교한다. `1%`는 0편, `1억 분의 1`과 `10억 분의 1`은 각각 14편이다. `-Mode Search`에서 1,413편과 정확히 환산되는 희귀 확률 116개를 확인한다. 0.75부터 Windows 실행판에 포함했다.

[완전 방어](../art-concepts/play/guard-press.png) 때 자세를 낮춘 직원이 [다음 걸음](../art-concepts/play/guard-step.png)으로 이어 간다. `-Mode Actions -SavePrefixes bumper0,bumper4,bumper5`로 살핀다. `FESTIVAL_DEFLECT_OK`는 완전 방어 4건, 부분 방어 4건, 적의 발판 48종과 연출 세 단계를 검사한다.

[온라인 설정](../art-concepts/play/settings-live.png)과 [키 변경](../art-concepts/play/settings-listen.png)에서도 내 남은 시간과 확정 여부를 확인한다. `FESTIVAL_MENU_CLOCK_OK`는 Unity 검사판 안에 2인 방 상태를 만들어 확인한다. 실제 연결 검사는 별도다.

[반격 손패](../art-concepts/play/hand-record-friend.png)를 열면 필요한 수만큼 이전 공격을 최신순으로 읽는다. `-Mode Hands -SavePrefixes palm-history`의 `FESTIVAL_HAND_HISTORY_OK`로 무피격, 동료, [연속 자해](../art-concepts/play/hand-record-double.png), 적, 두 공격자, 오래된 기록을 확인한다.

온라인 설정에서 [방 닫기](../art-concepts/play/settings-host-close.png)나 [경기 나가기](../art-concepts/play/settings-guest-leave.png)를 누르면 계속하기가 기본인 확인창이 뜬다. `-Mode Actions -SavePrefixes settings-host,settings-guest`에서 `FESTIVAL_ROOM_EXIT_OK`를 확인한다.

각 직원이 받은 피해를 전투당 최근 세 번까지 기억한다. `-Mode Hands -SavePrefixes palm-history`에서 같은 턴의 [직접 봤을 때](../art-concepts/play/hand-record-kept.png)와 [새로 접속했을 때](../art-concepts/play/hand-record-missing.png)를 대조한다. 네트워크 자료와 저장 형식은 유지했다.

적이 회복하면 [인형](../art-concepts/play/medicine-tiger.png)과 [받침대 위 장난감](../art-concepts/play/medicine-wave.png)의 동작이 달라진다. `-Mode Actions -SavePrefixes medicine-2,medicine-4`와 `FESTIVAL_RIVAL_HEAL_OK`로 연출 세 단계와 한 번만 울리는 회복음을 확인한다.

## 0.75의 확인 지점

앞선 실행판의 기준 커밋은 `af24928`이다. 이번 ZIP의 SHA256은 `04A52C277E180393840AC69B6A4EAD44CC1F4B9EAB4AA1A91968BFC9C4151799`다. 묶음 전에는 `-Mode Search`, `-Mode Hands`, `-Mode Actions`로 확률 표기, 반격 손패, 회복과 방어, 온라인 나가기를 확인한다.

## 0.76에 포함한 작업

- 처음 세 번 중 두 번째 조작 안내가 직전 결과를 숨긴 사람에게 [기록 키](../art-concepts/play/lesson-log-key.png)를, 원정에서 [손패를 펼친 사람](../art-concepts/play/lesson-hand-key.png)에게 Shift를 놓는 방법을 알려 준다. `-Mode Actions`에서 키 변경과 누르는 방법을 확인한다.

- 지난 턴의 [이름표 숫자](../art-concepts/play/friend-turn-total.png)를 누르면 [그 자리의 한 타씩 보기](../art-concepts/play/friend-turn-chain.png)가 열린다. `-Mode Pictures`에서 인원별 클릭과 재접속, `-Mode Hands`에서 초상화의 손패와 직원증을 확인한다.

- [적의 준비 동작](../art-concepts/play/rival-self-wind.png)이 [스스로 맞는 순간](../art-concepts/play/rival-self-hit.png)으로 이어진다. `-Mode Actions -SavePrefixes rival-return`에서 8건의 전투, 세 가지 화면 효과, 984개 자세를 대조한다. [전기 속성 적이 맞을 때](../art-concepts/play/rival-self-electric.png)도 화살표가 적의 몸 쪽을 가리킨다. 상세 수치는 turns.log의 `FESTIVAL_RIVAL_PATH`에 있다.

- 결산의 [자폭 결정타](../art-concepts/play/finish-self.png)에 실제 체력 변화를 넣고 [이 경기 승률](../art-concepts/play/finish-odds.png)을 우승 확률과 구분했다. `-Mode Highlights`에서 합동기와 자폭을 각각 6글자와 10글자 별명으로 확인한다.

- `dotnet run -c Release --project tests/fortune-relay/RelayChecks.csproj -- --package-serial dist/Festival/Relay/FortuneRelay.exe`로 같은 PC에서 마지막 장면 공유와 2·3·4인 방을 한 방씩 검사할 수 있다. 동시에 여러 방을 열어 비교할 때는 기존 `--stamps all`을 쓴다.

## 0.76의 확인 지점

앞선 실행판의 기준 커밋은 `4294267`이다. 이번 ZIP의 SHA256은 `A4D9523DE68FC7EFE8950A7AA5722D51900C150907487318810203E28F595457`다. `-Mode Pictures`, `-Mode Highlights`, `-Mode Actions`를 각각 1024×768에서 실행해 친구별 기록과 결산, 적의 자폭과 첫 조작 안내를 확인했다.

## 0.77에 포함한 작업

[지난 턴 ›](../art-concepts/play/past-shortcut.png)를 누르면 [차례별 합계](../art-concepts/play/past-open-full.png)가 열린다. 재접속해 순서를 받지 못하면 [자리별 합계](../art-concepts/play/past-open-late.png)가 나온다. `-Mode Pictures`로 단추와 친구 기록, `-Mode Actions`로 첫 조작 안내를 확인한다.

[적의 자폭](../art-concepts/play/rival-return-health.png)과 [우리 팀의 자폭](../art-concepts/play/crew-return-health.png)에 한 타 전후의 체력을 표시했다. 로컬 `dist/실력겜-자폭-효과음.html`에서 1, 2, 3으로 소리를 비교한다. `-Mode Actions -SavePrefixes rival-return-audio,rival-return-0-hit`를 쓰면 검사 폴더의 `sound.wav` 첫 1초에 원래 타격음, 다음 1초에 같은 타격과 새 소리가 담긴다. 같은 무기, 음량과 좌우 위치를 재사용한다. `-Mode Sound`는 두 경기의 전체 소리를 검사한다.

[한 마리 자폭](../art-concepts/play/street-return-health.png)은 해당 적의 체력만, [여러 마리](../art-concepts/play/street-return-spread.png)는 완장의 방어 결과 옆에 대상 수와 합산 피해를 보여 준다. `-Mode Actions -SavePrefixes rival-return-3-hit,signs4`에서 비교할 수 있다.

결산의 [우승 확률 변화](../art-concepts/play/finish-odds-path.png)는 각 경기 시작 직전의 전망이다. [예선 한 경기](../art-concepts/play/finish-odds-first.png)와 [한 장면에 마우스를 올린 경우](../art-concepts/play/finish-odds.png)는 경기 이름이 앞에 나온다. `-Mode Highlights`에서 계산 중인 칸과 명장면 선택을 확인한다.

## 0.77의 확인 지점

앞선 실행판의 기준 커밋은 `6f89885`이다. 이번 ZIP의 SHA256은 `E28F0F05A2F4BA1D5930D46E4DA229FEBA40E4931E9F76BA905EEA868525570E`다. `-Mode Pictures`, `-Mode Highlights`, `-Mode Actions`를 각각 1024×768에서 실행해 지난 턴 단추와 친구별 기록, 우승 확률 변화, 적의 자폭과 완장 효과에 붙는 총 피해를 확인했다.

## 0.78에 포함한 작업

자동 선택을 켠 채 혼자 원정할 때 [Shift를 누르면 자동 선택을 잠시 멈춘다](../art-concepts/play/hand-auto-paused.png). 온라인에서는 보낸 뒤 [방에서 응답하기 전](../art-concepts/play/settings-auto-sent.png)과 도착 후를 구분한다. F5에는 선택 상태와 남은 시간이 표시된다. `-Mode Actions`의 두 자리 모의 전송, `-Mode Hands`의 여섯 원정과 `-Mode Pictures`의 지난 턴을 확인한다.

[합동기 오발](../art-concepts/play/duet-miss-friend.png)은 맞은 사람의 피격 동작을 유지하고 두 사람이 순서대로 놀란다. [F5 만화](../art-concepts/play/comic-pick-time.png)에서 공격자 중 한 명이 맞아도 두 사람이 한 번씩 등장한다. `-Mode Actions`에서 합동기 결과 네 가지와 화면 효과 세 단계를 검사한다.

합동기 오발에서는 두 번의 나무 소리를 앞사람과 짝에게 나눴다. `-Mode Actions`에서 실제 발동 위치와 중복, `-Mode Sound`에서 두 음의 합과 음소거를 확인한다.

원정 첫 화면에서 카드를 가리키면 [무기와 변형 전 스킬](../art-concepts/play/opening-skill-source.png)이 나온다. `-Mode Night`에서 실제 네 자리와 가능한 첫 장비 1,536쌍의 문구를 확인한다.

## 0.78의 확인 지점

앞선 실행판의 기준 커밋은 `59f6d1f`이다. 이번 ZIP의 SHA256은 `7C22FEF31494D3A78D85A9BBBC559D235D491D49C2BA09B0AA7E755A7F4C6D44`다. `-Mode Actions`와 `-Mode Sound`에서 오발 상대와 두 음의 위치, `-Mode Night`에서 첫 장비 1,536쌍, `-Mode Hands`, `-Mode Pictures`, `-Mode Highlights`에서 자동 선택과 다시보기를 확인했다.

## 0.79에 포함한 작업

[합동기 발사](../art-concepts/play/duet-cord-break.png) 직전에는 준비선이 가운데에서 양쪽으로 걷힌다. 무기를 휘두른 자국은 모든 인물 뒤로 간다. `-Mode Actions`에서 같은 합동기의 발사, 중간, 명중과 약하게·끄기를 검사한다.

지난 턴의 [합동기 오발](../art-concepts/play/turn-pair-lead.png)에는 두 사람과 피격자를 구분해 표시한다. `-Mode Pictures`에서 별명 길이와 역할 이름, 두 대상의 확률을 확인한다.

원정의 [기본 공격](../art-concepts/play/gear-basic.png)과 [장비가 발동한 타격](../art-concepts/play/gear-weapon.png)을 구별한다. `-Mode Signatures`에서 기본 회복과 합동기, 테이프 공개 시점도 검사한다.

한 타씩에서 [변형](../art-concepts/play/turn-mix-cross.png)과 [비밀 메뉴](../art-concepts/play/turn-mix-menu.png)의 재료, [세트](../art-concepts/play/turn-mix-outfit.png)를 만든 장비를 본다. `-Mode Pictures`에서 해당 타격에 조합이 없어야 하는 경우도 확인한다.

[직원의 착지](../art-concepts/play/landing-bori.png)에는 네 사람의 소품과 소리를 맞췄다. `-Mode Finishes`에서 실제 경기, 다시보기, 연출 약하게·끄기와 음소거를 검사한다. `-Mode Sound`는 첫 18밀리초의 발소리와 그 뒤의 소품 소리를 각각 확인한다.

`dist/Sillyeok-Duet-Landings-KO.mp4`에서 0초와 2초에 합동기 오발을 본다. 4초부터 2.5초마다 건우, 해나, 보리, 시후 순서로 떨어진다. `-Mode FallClip`으로 원본 840장을 재현하고 [한국어 자막](../preview/Sillyeok-Duet-Landings.ko.srt)을 선택해 볼 수 있다. 완료 목록에서는 **플레이 영상 → 합동기 오발과 직원별 착지**를 고른다.

원정에서 [방금 뽑은 카드](../art-concepts/play/draw-live-third.png)는 첫 타가 맞을 때 당시 확률을 표시한다. `-Mode Hands`는 마지막 한 장, 궁극기, 친구의 손패와 명중 전 노출을 검사한다. 재접속 기록은 `DrawPhotoChecks`에서 확인한다.

## 0.79의 확인 지점

앞선 실행판의 기준 커밋은 `e6a70ba`이다. 이번 ZIP의 SHA256은 `6709C9C64313B39ED1D76F1BA4E6AC8ACBCCCD9D05640536940B23C7C6EDCA7F`다. Windows에서 `-Mode Hands`를 800×450과 1024×768로 확인하고 1024×768에서 Pictures, Finishes, Sound, Actions, Signatures를 검사했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 8·13·7턴씩 진행했다.

## 0.80에 포함한 작업

빠른 한판 [F2의 기본 행동](../art-concepts/play/chance-person-four.png)에서 보통 표 기준으로 한 명에게 갈 오발과 회복 확률을 볼 수 있다. `-Mode Pictures`에서 인원, 꼬인 끈, 사탕 시식, 인기 폭발을 확인한다. `-Mode Actions`에서는 장비와 사건이 대상을 바꾸는 원정에서 이 줄을 숨기는지도 확인한다.

합동기 오발이 [참여한 직원에게 돌아오면](../art-concepts/play/duet-return-partner.png) 맞은 직원 색의 선이 휜다. `-Mode Actions`에서 주도자와 짝이 맞는 경우를 각각 확인하고 `-Mode Sight`에서 숫자와 표정을 검사한다.

[카드를 함께 공개할 때](../art-concepts/play/crew-draw-stamp.png) 선택한 동작을 준비부터 복귀까지 0.35초에 보여 준다. `-Mode Actions`에서 네 캐릭터와 네 동작, 양방향, 크기 두 가지를 검사한다. 공개 중에는 고른 동작만 보이고 사건은 추첨이 끝나면서 드러난다.

[동작 미리 보기](../art-concepts/play/step-jump.png)와 추첨 중에는 내 신발 아래에만 짧은 표시가 생긴다. `-Mode Actions -SavePrefixes try-,press-foot-`에서 네 동작과 착지, 연출 설정, 추첨 직후 사라지는 시점을 확인한다.

해저 터널에서 [카드 공개 중 이름표](../art-concepts/play/street-names-ready.png)를 본다. `-Mode Actions`에서 `FESTIVAL_REVEAL_TAGS`가 세 전투에 대해 각 여덟 시점의 머리 위와 발밑 전환 횟수와 캐릭터 기준 이동량을 기록한다. 긴 닉네임과 말풍선은 `-Mode Crowd`에서 확인한다.

`scripts/Package-Festival.ps1`에서 [짧은 안내](../fortune-quick.txt) 위에 버전을 붙여 `시작하기.txt`로 저장한다. [기존 전체 설명](../fortune-start.txt)은 `상세안내.txt`다. 다음 배포 때 두 파일과 `막차원정-도감.html`을 함께 확인한다.

## 0.80의 확인 지점

앞선 실행판의 기준 커밋은 `883239c`다. 이번 ZIP의 SHA256은 `C1CBA14EA8AF9DF999349F6B415AB06962DAF49AA6BCFC33DF1A39D6AF3A4EF7`다. Windows에서 1024×768로 Actions, Crowd, Pictures, Sight를 확인했다. 말풍선 63,600개에서 가림이 없었고, 30개 맵과 21개 목표의 타격 202,318건을 검사했다. 800×450에서도 버전을 올리기 전의 같은 전투 코드로 이름표, 긴 별명과 말풍선을 검사했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 10·10·16턴씩 진행했다. 2인 방에서는 12턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.81에 포함한 작업

[일반 스테이지의 목표](../art-concepts/play/goal-waves-hit.png)를 카드 선택부터 타격까지 같은 자리에 표시한다. 해저 터널의 [이전](../art-concepts/play/street-names-ready.png)과 [수정 뒤](../art-concepts/play/goal-tunnel-draw.png) 화면에서 왼쪽 위를 비교한다. `-Mode Sight`의 `FESTIVAL_STEADY_GOALS`에서 21개 목표와 F2의 여섯 가지 바닥, 최소 글자 크기를 확인한다. 황금 종처럼 한 방에 끝나면 명중 프레임은 이미 `Phase.Replay`다. 이때도 진행 수치와 목표를 같이 본다. `-Mode Actions`에서 빠른 한판의 개인 확률과 합동기 등 기존 표시도 함께 확인한다.

[열쇠 사냥](../art-concepts/play/keys-contact.png)은 피해가 뜨는 순간 적 머리 위 열쇠가 위쪽 자물쇠 칸으로 옮겨간다. 분실물 센터의 [이전](../art-concepts/play/keys-before-float.png)과 [수정 뒤](../art-concepts/play/keys-clear.png)에서 왼쪽 피해 −6을 비교한다. `-Mode Gauges -GaugeSets 1 -SavePrefixes keys-`로 재현할 때는 `night-keys-clear-8313.png`를 본다. `FESTIVAL_STREET_KEYS_OK`는 여섯 가지 배치, 효과 3단계, 획득 전후와 [두 개를 동시에 얻은 타격](../art-concepts/play/keys-together.png)을 확인한다. 발밑 사슬은 `-Mode Decks`에서 함께 점검한다.

[기습전 첫 무리](../art-concepts/play/waves-hold.png)가 쓰러지면 두 번째 쌍 아래에 밑줄이 생기고, 노란 표의 화살표가 실제 등장 방향을 가리킨다. 반품 창구의 [이전](../art-concepts/play/waves-before-return.png)과 [수정 뒤](../art-concepts/play/waves-arrive-left.png), 0번 버스 종점의 [이전](../art-concepts/play/waves-before-bus.png)과 [수정 뒤](../art-concepts/play/waves-arrive-right.png)를 비교한다. `-Mode Gauges -GaugeSets 3 -SavePrefixes waves-`로 확인한다. `FESTIVAL_WAVE_CALLS_OK`에서 두 방향, 세 강도, 타격 결과와 전환 시점을 본다. 핀볼 지하실의 [경품 투하](../art-concepts/play/waves-prize.png)는 별도 결과 창에 피해가 적힌다. 일반 결과 창을 그렸는지만 보지 말고 실제 상단 문구를 검사한다. `-Mode Sight`는 연속 난입에서 같은 자리에 새 적이 들어오는 경우까지 검사한다.

일반전에서 동료가 달려오면 그쪽에 회복이나 피해 숫자가 끼어들지 않도록 첫 위치를 정한다. 분실물 센터에서 보리가 회복되는 순간을 비교한다. 이전에는 [둘 사이](../art-concepts/play/steady-before-gap.png)의 +2가 [발밑](../art-concepts/play/steady-before-feet.png)으로 떨어졌다. 이제 [처음](../art-concepts/play/steady-bori-early.png)부터 [동료가 도착할 때까지](../art-concepts/play/steady-bori.png) 같은 쪽에 남는다. 핀볼 지하실의 [이전](../art-concepts/play/steady-before-run.png)과 [수정 뒤](../art-concepts/play/steady-run.png)도 본다. `-Mode Gauges -GaugeSets 3 -SavePrefixes steady-`로 `FESTIVAL_TIGHT_NUMBERS`의 세 장면, `FESTIVAL_GAUGE_TARGET`의 전체 이동을 확인한다. `step`은 캐릭터 기준으로 두 표본 사이에서 숫자가 움직인 최대 거리다. 좌표는 1600×900 기준이다. `-Mode Sight`에서는 적과 직원, 타격 표시가 서로 가리지 않는지 검사한다.

지난 턴에 열쇠를 얻거나 둘째 무리가 등장하면 [번호가 금색으로 바뀐다](../art-concepts/play/street-book-key.png). 수상 경주장에서 건우의 [4타](../art-concepts/play/street-photo-key.png)와 뒤이은 [5타](../art-concepts/play/street-photo-after.png)를 비교한다. 4타에 열쇠를 얻은 뒤 5타는 시후에게 간 오발이다. 기습전에서는 [11타](../art-concepts/play/street-photo-wave.png)가 첫 무리를 끝냈다. `-Mode Pictures -SavePrefixes goal-list-,goal-frame-,goal-next-`로 재현한다. `FESTIVAL_PHOTO_GOALS_OK`는 직접 맞은 적, 주변 피해, 재접속 뒤 남은 기록과 사라진 기록을 구분한다.

## 0.81의 확인 지점

앞선 실행판의 기준 커밋은 `42dd52a`다. 이번 ZIP의 SHA256은 `B511921ADF17876A274CE7FAC90F13A359183A7A5782E1920DCE5B0FFA40E0E9`다. Windows 1024×768에서 Gauges, Decks, Sight, Actions, Pictures를 확인했다. 30개 맵과 21개 목표, 일반전의 이동과 숫자, 지난 턴의 열쇠와 기습전 사진을 검사했다. 버전 변경 전 800×450에서도 일반전 게이지와 가림, 지난 턴 사진을 확인했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 19·14·18턴씩 진행했다. 별도 2인 경기에서는 15턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.82에 포함한 작업

연속 난입은 상단 진행 칸에서 새로 나온 수를 읽는다. 수상 경주장에서는 [난입 안내가 공격 결과를 덮었다](../art-concepts/play/swap-race-before.png). [수정 뒤](../art-concepts/play/swap-race.png)에는 구명 부표 A가 스스로 받은 −2가 남는다. 반품 창구의 [수정 전](../art-concepts/play/swap-belt-before.png)과 [수정 뒤](../art-concepts/play/swap-belt.png)를 비교해 시후가 세 마리에게 준 총 −7을 확인한다. [택배 분류장](../art-concepts/play/swap-splash.png)에서는 직격과 주변 피해를 더한 값이 위쪽에 남는다. [두 마리가 한 번에 등장](../art-concepts/play/swap-double.png)해도 팀 체력 변화와 구분한다. 다음 장비, 출동 차량이나 놀이기구가 발동하면 해당 예고로 넘어간다.

꼬리잡기 [교대 전](../art-concepts/play/swap-wait-before.png)의 ‘앞에 0마리’를 [오는 중](../art-concepts/play/swap-wait.png)으로 바꿨다. [두 번 나오던 등장 안내](../art-concepts/play/swap-tag-before.png)는 [표적 등장](../art-concepts/play/swap-tag.png) 한 곳에 쓴다. `-Mode Gauges -GaugeSets 3 -SavePrefixes swap-`에서 `FESTIVAL_ENTRY_OK`의 covered와 leftover를 확인한다.

유령의 집 오른쪽 보라색 양초가 [벨트 위로 날아와](../art-concepts/play/belt-air.png) [발을 디디고](../art-concepts/play/belt-contact.png) [발판을 눌렀다가](../art-concepts/play/belt-stop.png) [일어선다](../art-concepts/play/belt-return.png). 효과를 줄이면 뛰는 높이와 반동이 절반으로 줄고, 끄면 다음 적이 제자리에 나타난다. `-Mode Decks -SavePrefixes floor-belt-open,floor-clamp-`의 `FESTIVAL_BELTS_OK`에서 한 번에 둘이 들어와도 각자 발을 딛는지 확인한다.

0.82의 일반전 영상은 `dist/Sillyeok-Street-Entries-KO.mp4`다. 1280×720, 초당 60장, 절반 속도다. 0초 반품 창구의 둘째 무리, 3초 분실물 센터의 열쇠, 6초 빈 벨트에 난입한 적, 9초 꼬리표, 12초 보리 회복 순서다. [한글 자막](../preview/Sillyeok-Street-Entries.ko.srt)은 켜고 끌 수 있다. `-Mode EntryClip -Width 1280 -Height 720 -MovieName` 뒤에 새 파일 이름을 써서 다시 녹화한다. 4초쯤 건우 발밑에 보이는 체력 막대는 뒤쪽 적의 것이다.

지난 턴 [예전 사진](../art-concepts/play/street-photo-key.png)에는 전체 체력 20 → 19만 보였다. 같은 [4타](../art-concepts/play/unit-key.png)에 구명 부표 1 → 0을 함께 표시한다. 폐쇄 실험실에서 [투명 개구리](../art-concepts/play/unit-key-side.png)가 살아남아도 열쇠를 놓친 도망친 도마뱀B의 이름이 나온다. [두더지 형제](../art-concepts/play/unit-splash.png)를 때린 합동기에서는 주 표적과 주변 피해의 합을 비교한다. [우리 팀도 피해를 받으면](../art-concepts/play/unit-team.png) 양쪽 체력을 먼저 보여 준다. `-Mode Pictures -SavePrefixes goal-frame-,frame-split,frame-splash`에서 `FESTIVAL_PHOTO_UNITS_OK`를 본다.

분실물 센터에서 건우와 해나가 합동기를 쓴다. [이전](../art-concepts/play/shoe-attack-before.png)에는 적의 체력 5가 건우 바로 아래에 보였다. [수정 뒤](../art-concepts/play/shoe-attack.png)에는 옆에 있던 장난감이 맞은 쪽에서 멀어지고 막대가 그 장난감을 따라간다. [약한 효과](../art-concepts/play/shoe-light.png)도 확인했다. `-Mode Gauges -SavePrefixes shoes-`에서 `FESTIVAL_SHOES_FOCUS`와 `FESTIVAL_FOOT_BARS`를 본다.

[경품 거리의 발차기](../art-concepts/play/shoe-kick-before.png)에서도 같은 문제가 있었다. 기습전에는 [해나 발밑의 체력 막대](../art-concepts/play/shoe-wave-before.png)를 [위로 옮겨도](../art-concepts/play/shoe-wave-raised.png) 적이 해나 뒤에 숨는 문제가 따로 남았다.

기습전의 [둘째 무리](../art-concepts/play/wave-space.png)가 빈 발판에 착지한다. 해나가 그 위에 있었다면 [새 적이 나타날 때](../art-concepts/play/wave-space-step.png) 자리를 내준다. [화면 효과를 꺼도](../art-concepts/play/wave-space-off.png) 적의 얼굴과 해나를 따로 볼 수 있다. `-Mode Gauges -SavePrefixes wave-step-`에서 `FESTIVAL_WAVE_STEP`과 `FESTIVAL_WAVE_SPACE`를 확인한다.

[시후의 한 방](../art-concepts/play/photo-turn-scope.png)에서 위에는 2턴 합계로 적 −6, 아래에는 네 마리가 한 번에 입은 피해 −7이 나온다. [장면을 넘겨도](../art-concepts/play/photo-turn-next.png) 위쪽의 합계는 유지된다. `-Mode Pictures -SavePrefixes goal-frame-,goal-next-`로 `FESTIVAL_PHOTO_TOTALS_OK`를 확인한다.

## 0.82의 확인 지점

앞선 실행판의 기준 커밋은 `e0b95ca`다. 이번 ZIP의 SHA256은 `533402ED950C7F7C14D426B49A2025444BE61E5062433C28270E320FF76DA349`다. Windows 1024×768에서 Gauges, Decks, Sight, Actions, Pictures를 확인했다. 30개 맵과 21개 목표, 연속 난입과 꼬리잡기, 기습전 발판에서 옆으로 비키는 동작, 합동기 중 직원과 적의 체력 막대 사이의 간격, 지난 턴의 개별 체력과 팀 체력 변화, 턴 합계와 한 방의 피해 표시를 검사했다. 800×450에서도 버전을 올리기 전의 같은 전투 코드로 다시 봤다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 7·15·13턴씩 진행했다. 별도의 2인 방을 열어 11턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.83에 포함한 작업

`-Mode FootworkClip -Width 1280 -Height 720 -MovieName` 뒤에 새 이름을 주면 15초짜리 영상이 만들어진다. 0초 경품 거리의 해나, 4초 분실물 센터의 건우, 7초 폐쇄 실험실의 시후 순으로 절반 속도다. 11초부터 시후의 두 발차기를 ‘한 타씩’에서 본다. 8,510틱의 적 −7과 8,530틱의 팀 −3이 사진과 같고, 2턴 전체의 적 체력은 6 줄었다.

첫 검증본은 `dist/Sillyeok-Street-Footwork.mp4`다. 해나의 착지와 복귀 중에는 동료가 해나의 몸통을 가리지 않았다. 게임 소리 중 효과음만 녹음했다. 시후의 말풍선은 165번째 프레임 부근에서 위치가 갑자기 바뀌었다.

경품 거리에서 시후가 ‘미안!’이라고 한 직후 보리가 앞으로 지나간다. 예전에는 [오른쪽 아래에 있던 이름과 말풍선](../art-concepts/play/apology-start-before.png)이 [보리의 왼쪽으로 건너갔다](../art-concepts/play/apology-end-before.png). 지금은 [지나기 전](../art-concepts/play/apology-start.png)과 [지나간 뒤](../art-concepts/play/apology-end.png) 모두 시후의 오른쪽에 남는다. 시후가 맞은 −2도 보인다.

`-Mode Crowd -CrowdSets 4 -SavePrefixes apology-`로 이 대사의 시작부터 다음 패를 받기까지 본다. `FESTIVAL_APOLOGY`는 294장을 따로 검사한다. 꺼짐, 약하게, 기본, 두 틱마다 한 번씩 그린 경우를 포함한다. 1600×900 좌표에서 한 번에 160 넘게 말한 사람과의 상대 위치가 바뀌면 한 건이다. 전체 난전의 이동량은 `FESTIVAL_MOVING_SPEECH`에 따로 남긴다.

완료 목록에서 ‘해나의 옆걸음과 시후의 두 발차기’를 연다. `dist/Sillyeok-Street-Replies-KO.mp4`와 [한국어 자막 일곱 줄](../preview/Sillyeok-Street-Replies.ko.srt)을 함께 확인한다. 2.8초의 말풍선은 시후 옆에 붙어 있다. 5.1초에 건우와 해나가 네 마리를 합쳐 9만큼 때린다. 7.9초와 9.9초에는 시후가 적 넷과 건우를 차고, 11초와 13초에 같은 장면이 사진으로 나온다.

말풍선 검사는 `-Mode Crowd -SavePrefixes apology-`를 쓰면 사과 장면 두 장만 저장한다. 이름과 말풍선의 충돌, 거리, 빈 화면 검사는 그대로 돈다. `crowd-` 뒤의 이름으로 고른다. 예를 들어 `-SavePrefixes turn-case-765`는 인형 창고의 동시 응원 한 장만 저장한다.

[인형 창고의 시후](../art-concepts/play/shout-run-start.png)가 태엽 병정 앞으로 지나간다. [예전에는](../art-concepts/play/shout-run-before.png) ‘억울해!’가 오른쪽 아래로 튀었다. [지금은](../art-concepts/play/shout-run.png) 이름표와 함께 어깨 위쪽에 남는다. 같은 말을 계속할 때 이름이 붙은 줄에서 빈자리를 먼저 찾는다. 작은 말풍선을 써야 하면 직전 자리와 가장 가까우면서 꼬리가 이름에 닿는 쪽을 쓴다.

`-Mode Crowd -SavePrefixes turn-case-764,turn-case-765,votes-`에서 두 장면과 긴 이름의 결산표를 확인한다. `FESTIVAL_RUNNING_SPEECH_OK`의 stride는 시후가 지나갈 때 화면에서 말풍선이 움직인 거리다. crossings는 네 틱 간격으로 살핀 행동 중 말풍선이 말한 사람과 비교해 160, 화면에서 400을 모두 넘게 움직인 횟수다. 1600×900 게임 좌표를 쓴다.

지난 턴의 ‘한 타씩’에서 사진에 포인터를 두고 휠을 아래로 굴리면 [다음 장](../art-concepts/play/wheel-next.png)이 뜬다. 위로는 이전 장이다. 인물이나 한 사람의 차례를 골랐다면 그 안에서 돈다. [재접속 예시](../art-concepts/play/wheel-rejoin.png)에서는 9번째부터 남은 12장만 오간다. 사진이 한 장이면 양옆에 넘기는 버튼을 그리지 않는다.

`-Mode Pictures -SavePrefixes wheel-,links-one,friend-full`에서 여섯 장면의 `FESTIVAL_PICTURE_WHEEL_OK`를 확인한다. 물리 마우스는 따로 확인할 대상이다. 검사에서는 실제 사진 위치와 휠 방향 값을 이동 처리 함수에 넣는다.

## 0.83의 확인 지점

앞선 실행판의 기준 커밋은 `9752de8`이다. 이번 ZIP의 SHA256은 `D4EA92991A7A3D5FF617D668D7242D3FA274FB69E7A31E9ED50C89DCFEB99136`다. Windows 1024×768에서 Crowd, Actions, Pictures를 확인했다. 게임 좌표상 말풍선과 이름표가 읽히는지, 4인 결산에서 각 영수증 버튼의 범위가 겹치지 않는지, 사진 위에 휠 입력값을 넣으면 남은 사진만 넘기는지 검사했다. 버전을 올리기 전 800×450에서도 확인했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 13·10·13턴씩 진행했다. 2인 방에서는 7턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.84에 포함한 작업

[해나가 꿀꺽통을 회복한 순간](../art-concepts/play/charge-gift.png) 왼쪽 아래 노란 +2는 우리 합동기 충전량이다. [건우가 자기를 맞힌 순간](../art-concepts/play/charge-cap.png)은 한 칸밖에 남지 않아 +1이다. [택배 분류장의 해나](../art-concepts/play/charge-three.png)는 보리를 때린 뒤 한 번에 세 칸을 채운다. 새로 들어온 칸만 표처럼 구멍이 뚫린다.

`-Mode Actions -SavePrefixes charge-,pair-ready,pair-meter-0,meter-spent`에서 `FESTIVAL_EXTRA_CHARGE_OK`를 찾는다. 각 타격이 닿기 전과 닿은 뒤를 나눠 검사한다. 일반 충전, 적 회복, 자폭, 아군 타격, 남은 한 칸, 원정의 추가 충전 세 경우가 있다.

[해나가 상대 체력을 채운 직후](../art-concepts/play/meter-photo-earned.png) 합동기가 1칸에서 3칸으로 찼다. [다음에 둘이 뛴 장면](../art-concepts/play/meter-photo-duet.png)은 3칸에서 0칸으로 줄었다. [럭키 아케이드의 오발](../art-concepts/play/meter-photo-both.png)은 피해가 4에서 3으로 바뀐 설명과 합동기 충전을 한 줄에 나눠 표시한다.

`-Mode Pictures -SavePrefixes meter-photo-,wheel-rejoin`에서 `FESTIVAL_PHOTO_CHARGE_OK`를 확인한다. `DrawPhotoChecks`는 원정에서 각 타격 직후에 저장한 실제 충전량을 전투 내내 지켜본 사람의 기록과 재접속한 사람의 기록에 대조한다.

보리의 내려찍기가 닿은 뒤 게임 시간이 두 틱 지났을 때다. [1배속](../art-concepts/play/park-hit-normal.png)에서는 벌써 꿀꺽통의 붉은색이 빠졌다. [2배속](../art-concepts/play/park-hit-fast.png)에서는 아직 맞는 순간의 자세를 유지한다. 이때 무대 소품, 발판과 카메라 반동도 그 자세를 따라간다. 화면을 비교할 때는 같은 경과 시간과 같은 피격 자세를 구분한다.

`-Mode Actions -SavePrefixes pace-contact-,fixed-win3`의 `FESTIVAL_PACED_PARK_OK`로 같은 자세에서의 반동을 확인한다. `FESTIVAL_PACED_HITS_OK`는 피격 색상, 머리말과 효과음 횟수를 본다. `-Mode Decks`로 30개 구역의 발판을 확인한다.

## 0.84의 확인 지점

앞선 실행판의 기준 커밋은 `51a26e6`다. 이번 ZIP의 SHA256은 `D44A26D77A81BAF39C693C2285D3E63E68D6DF81FA7394DAE293AEEB09F8D87E`다. Windows 1024×768에서 Decks, Actions, Pictures를 확인했다. 합동기를 채운 순간과 쓴 순간, 배속별 무대 반동과 짧은 카메라 움직임을 살폈다. 버전을 올리기 전 800×450에서도 타격과 사진을 확인했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 7·11·18턴씩 진행했다. 2인 방에서는 14턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.85에 포함한 작업

### 여럿이 동시에 쓰러질 때

[2배속 정지](../art-concepts/play/break-pause.png)에서 파편과 퇴장음은 아직 나오지 않는다. [정지가 풀릴 때](../art-concepts/play/break-release.png) 두 장난감이 함께 날아간다. [같은 시각의 1배속](../art-concepts/play/break-normal.png)과 비교한다. 1.5배와 2배에서 함께 맞은 적의 빛과 숫자, 비워진 발판과 줄폭죽도 피격 장면에 맞춘다. 앞 공격으로 이미 떨어지는 적과 다음 적의 등장 시각은 유지한다.

`-Mode Signatures`의 `FESTIVAL_PACED_BREAK_OK`는 원정에서 직접 맞은 적과 옆 적이 함께 쓰러진 경우, 옆 적만 쓰러진 경우를 세 배속으로 재생한다. 효과음은 호출 횟수를 검사한다.

### 부스의 반동과 이동

강타로 멈춘 뒤 [집게가 건너가는 도중](../art-concepts/play/booth-crane-slide.png)과 [새 자리에 멈춘 순간](../art-concepts/play/booth-crane-lock.png)을 비교한다. 표준 연출에서만 집게가 이동 방향에 따라 기운다. [뒤집기 판](../art-concepts/play/booth-flip.png)과 [줄다리기 매듭](../art-concepts/play/booth-tug.png)도 타격 정지가 풀린 다음 움직여 늦어도 다음 공격 전까지 멈춘다.

`-Mode Booths`로 150판을 돌리고 `FESTIVAL_BOOTH_MOTION_OK`에서 세 장면의 1·1.5·2배속 81개 표본을 비교한다. 연출 줄이기는 기울기를 없애고, 끄기는 도착 위치를 바로 보여 준다.

### 다트의 점수 경로

[6점에서 4칸](../art-concepts/play/dart-path.png)이면 7점에서 튕겨 4점에 선다. [정확히 0점](../art-concepts/play/dart-zero.png)에 닿아 멈춘 경우와 [0점에서도 튕긴 경우](../art-concepts/play/dart-twice.png)를 구분한다. `-Mode Booths`의 `FESTIVAL_DART_PATH_OK`에서 도착 전 비공개, 단일·이중 반사, 0점과 7점 도착을 확인한다.

### 지난 턴의 다트 경로

[지난 턴](../art-concepts/play/dart-photo-list.png)에서 다트가 튕긴 타격의 번호를 금색으로 칠한다. [두 번 튕긴 시후의 사진](../art-concepts/play/dart-photo-twice.png)과 [재접속 직후 0점에 도착한 사진](../art-concepts/play/dart-photo-zero.png)을 비교한다. 타격 직전 점수가 확실하지 않으면 경로만 생략한다.

`DrawPhotoChecks`는 100판의 타격 전후를 기록하고, 그때그때 받거나 한꺼번에 받거나 뒤늦게 받은 기록을 대조한다. `-Mode Pictures`의 `FESTIVAL_DART_PHOTOS_OK`에서 세 턴과 사진 다섯 장, 바로 옆 장면, 사진을 닫기 전후의 시각과 입력을 확인한다.

## 0.85의 확인 지점

앞선 실행판의 기준 커밋은 `78b1657`다. 이번 ZIP의 SHA256은 `53D44AAD855A82F5AA2D69355D0C163DD54FD4A6A43C4DE3D5703191FCB90027`다. Windows 1024×768에서 Signatures, Booths, Pictures를 확인했다. 여럿이 쓰러지는 장면, 집게와 매듭의 반동, 다트 점수와 지난 턴 사진을 살폈다. 버전을 올리기 전 800×450에서도 타격과 사진을 확인했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 15·9·12턴씩 진행했다. 2인 방에서는 5턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.86에 포함한 작업

### 순서표에서 내 별명 찾기

[이전 화면](../art-concepts/play/order-nick-before.png)과 [같은 턴의 수정 화면](../art-concepts/play/order-nick-full.png) 하단에서 세 번째 자리의 별명을 비교한다. 4인 방에서 상대 칸의 여백을 나눠 써서 여섯 글자 별명과 노란 ‘나’ 표시가 함께 보인다. 별명이 ‘나’나 ‘상대’면 자리 번호도 붙는다.

`-Mode Actions`의 `FESTIVAL_ORDER_LONG_OK`는 2~4인 18배치의 여섯 글자 별명을 확인한다. `-Mode Pictures`에서 친구와 합동기를 쓰다 자신 또는 친구에게 맞은 두 장면을 연다. 별명은 검사용 가상 이름이다.

### 별명이 같은 친구끼리 합동기를 썼을 때

중계소는 이미 선택된 캐릭터를 요청하면 남은 캐릭터를 배정한다. 같은 별명으로 참가할 수는 있다. [세 명의 지난 턴](../art-concepts/play/duet-name-three.png)과 [네 명의 합동기 오발](../art-concepts/play/duet-name-four.png)을 비교한다. 같은 별명끼리만 순서표와 아래 초상화, 한 타씩 사진에서 **자리 번호와 캐릭터**로 구분한다. 실제 별명과 방 정보는 그대로 둔다.

`-Mode Pictures`의 `FESTIVAL_SAME_NAME_OK`에서 3인과 4인 모두 확인한다. 합동기를 쓴 두 명, 맞은 사람과 확률 문장, 목록, 별명이 다시 고유해질 때 원래 표기가 돌아오는지 검사한다.

### 전투 중 이름표

[네 명이 같은 별명으로 들어온 화면](../art-concepts/play/duet-name-field.png)에서 캐릭터 머리 위, 하단 순서표와 초상화를 비교한다. 둘이 공격할 때는 자리와 캐릭터 사이의 공백만 뺀다. 빠른 한판과 원정 모두 첫 장면을 그리기 전에 이름을 준비한다. 새로 실행한 뒤 `-Mode Crowd`로 원정 첫 진입을, `-Mode Pictures`로 3·4인 별명 구분을 확인한다.

## 0.86의 확인 지점

앞선 실행판의 기준 커밋은 `b2fe00b`다. 이번 ZIP의 SHA256은 `C2FBD6404C10928BD5A8A3E11517FFC70990803FDAA231E6BF2D4B403636C1A0`다. Windows 1024×768에서 Actions, Crowd, Pictures를 확인했다. 여섯 글자 별명과 중복 별명, 머리 위 이름, 합동기 오발 사진을 살폈다. 버전을 올리기 전 800×450에서도 타격과 사진을 확인했다. 패키지의 실제 중계소에서 2·3·4인 방을 각각 11·13·15턴씩 진행했다. 2인 방에서는 7턴 뒤 마지막 장면을 함께 재생했다. [첫판과 친구 초대](../fortune-quick.txt)는 시작하기.txt로, [상세 안내](../fortune-start.txt)는 상세안내.txt로 들어 있다.

## 0.87에 포함한 작업

### 표가 열리는 순간

[수정 전](../art-concepts/play/gold-early-name.png) · [추첨 중](../art-concepts/play/gold-wait.png) · [공개](../art-concepts/play/gold-on-cue.png). 금박은 28틱, 방송과 약관은 29틱에 번호와 이름이 함께 보인다. 공개 전까지 체력과 대역 표시는 그대로다. 연출을 끄면 바로 공개된다. `-Mode Reveals`로 경계 프레임을 보고 `-Mode Broadcast`와 `-Mode Waiver`로 중복 없는 목록을 확인한다.

### 전투 기본 화면

[동작 선택](../art-concepts/play/simple-choice.png) · [오발 순간](../art-concepts/play/simple-contact.png) · [다음 턴](../art-concepts/play/simple-next.png) · [자세히](../art-concepts/play/simple-expanded.png). 기본 화면은 체력과 목표를 위에 모은다. 아래에는 선택할 카드나 현재 차례만 보인다. 오른쪽 위 **자세히**로 순서와 동료별 내역을 펼친다. 원정에서 왼쪽 Shift를 놓거나 지난 턴을 닫으면 원래 보기로 돌아온다. 일반 선택은 `-Mode Simple`, 자세한 정보와 추가 타격은 `-Mode Actions`에서 확인한다.

### 전투 전 한 장

[빠른 한판](../art-concepts/play/brief-quick.png) · [원정 일반전](../art-concepts/play/brief-street.png) · [보스 연습](../art-concepts/play/brief-boss.png)

왼쪽에 예상 승률과 기본 행동 확률, 오른쪽에 상대와 목표가 보인다. 시작은 아래 노란 버튼. 자세히와 간단히는 이번 대기 화면만 전환한다. 동료의 장비와 특성, 규칙별 상세 확률은 펼쳐서 읽을 수 있다. 선물 고르기, 준비 투표와 시간 연장은 유지했다. `-Mode Brief`로 네 상황의 실제 숫자와 시작까지 확인한다.

### 결산 한 장

[빠른 한판](../art-concepts/play/summary-quick.png) · [원정](../art-concepts/play/summary-night.png) · [방 투표](../art-concepts/play/summary-regroup.png)

빠른 한판은 오늘의 직원과 결정타를 먼저 보여 준다. 원정은 결말 사진과 승차권, 새 보상 중 한 가지를 먼저 보여 준다. **전체 기록** 또는 **H**로 통계를 펼친다. **간단히**나 **Esc**로 돌아간다. `-Mode EndCard`에서 승리와 패배, 연습, 결정타 다시 보기, 단체사진, 재경기와 대기실 투표를 확인한다.

### 기록과 일시정지

[기본 키 배치](../art-concepts/play/simple-default.png) · [친구 한 명의 차례](../art-concepts/play/simple-chain.png) · [오발 확률](../art-concepts/play/simple-misfire.png) · [리본](../art-concepts/play/simple-ribbon.png)

지난 턴을 눌러도 카드 위치가 바뀌지 않는다. 보통 행동과 장비의 확률은 타격 순간 진행 점 대신 한 번 보여 준다. 메뉴를 열면 계속, 자동 선택, 재생 속도, 설정과 나가기가 보인다. 친구 방에서는 방의 시계를 유지하며 개인 속도 조절은 숨긴다. F1은 전체 설정이다.

### 처음과 원정 출발

[첫 화면](../art-concepts/play/home-simple.png) · [더 보기](../art-concepts/play/home-more.png) · [원정](../art-concepts/play/departure-simple.png) · [연습과 특집](../art-concepts/play/departure-more.png)

기본 버튼은 각각 여섯 개다. 1은 혼자, 2는 친구랑, N은 원정이다. 수첩·보관함·시연·난이도는 더 보기에 있고, 원정의 연습·특집을 열면 세 규칙과 연습을 고를 수 있다. 접어도 3, F, F2, F4, F9, Y는 각 화면에서 작동한다. `-Mode Entrance`가 접힌 자리와 펼친 자리의 입력 범위를 확인한다.

### 첫 세 장과 지난 턴

[지난 턴](../art-concepts/play/simple-past.png) · [혼자 할 때의 메뉴](../art-concepts/play/pause-simple.png) · [방의 메뉴](../art-concepts/play/pause-room.png)

첫 선택은 동작, 둘째는 지난 턴, 셋째는 확률표를 가리킨다. 직접 고른 동작이 승인돼야 한 단계씩 넘어간다. **T**로 다시 켤 수 있다. 지난 턴에서는 팀과 상대 체력의 전후 숫자를 먼저 본다. 아래에서 한 명을 고르면 그 사람이 한 일이 보인다. 모르는 장면은 입력을 받지 않는다. `-Mode Brief`는 첫 게임을 처음부터 끝까지 클릭하고 `-Mode Simple`은 2~4인 방에서 선택 전후에 지난 턴을 확인한다.

### 마지막 타격

[일반전](../art-concepts/play/last-street.png) · [빠른 한판](../art-concepts/play/last-quick.png) · [보스전](../art-concepts/play/last-night.png)

마지막 일격부터 경기 상태는 이미 리플레이지만 평소 체력과 목표 위치를 유지한다. 승패는 다시 보는 마지막 타격이 닿은 뒤에만 표시한다. 저장한 영상과 결산에서 직접 여는 결정타 재생은 기존 조작을 사용한다. `-Mode EndCard`에서 실제 표시된 체력 숫자와 결과 시점을 확인한다.

### 원정 첫길부터 막차까지

[첫 무기와 스킬](../art-concepts/play/brief-first-gear.png) · [선물 희망](../art-concepts/play/brief-wish.png) · [친구 선물 개봉](../art-concepts/play/brief-unwrap.png) · [막차의 급출발](../art-concepts/play/brief-last-bus.png)

`-Mode Brief`에서 정규 원정 24개 전투의 승률과 네 행동 확률을 읽고 다섯 번째 보스에서 선물의 선택·취소, 개봉 전 입력 차단, 네 명의 수령을 확인한다. 선물을 뽑은 뒤에는 마지막 구간으로 넘어갈 때까지의 시간이 뜬다.

### 지난 턴과 보기 전환

- 지난 턴에서 ↑ ↓로 사진이 있는 줄을 고른다. Enter로 한 사람의 기록을 열고 ← →로 타격을 넘긴다. Enter로 목록에 돌아올 때 아래 카드가 선택되지 않는다. 동작 카드는 기존처럼 클릭하거나 해당 키를 눌러 선택할 수 있다.
- / 또는 숫자판 ÷로 경기 전, 전투, 결산의 상세 보기를 전환한다. 원정에서 H는 출동 기록, 빠른 한판에서는 다른 동작에 지정하지 않은 H도 보기 전환이다. 다른 창을 열면 그 창이 우선한다.

### 직원 선택에 필요한 버튼

[빠른 한판](../art-concepts/play/staff-simple.png)과 [막차 원정](../art-concepts/play/staff-night.png)에서 직원 네 명, 시작, 뒤로, 더 보기만 먼저 보여 준다. 현재 난이도는 위에 표시한다. [더 보기](../art-concepts/play/staff-options.png)를 열면 F4로 난이도를 바꾸거나 T로 조작 안내를 켜고 끌 수 있다. 빠른 한판에서는 사연도 다시 볼 수 있다. 설정을 펼치지 않아도 F4와 T는 동작한다.

### 친구 방 코드 바로 입력

[인터넷 방](../art-concepts/play/room-simple.png)에서 입력칸을 누르지 않고 [코드 첫 글자](../art-concepts/play/room-typing.png)부터 쓴다. [12자리를 모두 입력](../art-concepts/play/room-enter.png)하거나 붙여넣은 뒤 Enter를 누른다. Ctrl+A로 전체를 바꿀 수 있다. 잘못 붙여넣어도 기존 코드는 남겨 두고 Enter가 다시 붙여넣기를 실행하게 한다. 별명, 난이도 창과 LAN 접속에는 적용하지 않는다.

### 준비 후에만 보이는 대기 안내

[대기실](../art-concepts/play/room-paired.png)에서 별명이 겹치면 마지막 한 명을 직원 카드의 번호와 이름으로 안내한다. [전투 전](../art-concepts/play/room-wait.png)에 준비를 누르면 하단에 남은 동료 수가 나온다. 한 명만 남으면 이름을 보여 주고 별명이 겹칠 때는 전투 중 쓰는 자리 번호와 캐릭터 이름을 쓴다. 확률표에서는 뒤에 있는 준비 버튼이 눌리지 않는다.

### 네트워크 상태와 첫 동작

[다시 연결됨](../art-concepts/play/room-rejoined.png)은 팀 체력 아래에 뜬다. [지난 턴을 읽는 동안의 연결 지연](../art-concepts/play/room-late.png)은 왼쪽 위 여백을 쓴다. `-Mode Simple`에서 둘 다 확인한다. `-Mode Network -Players 2 -Pace 2`는 같은 PC에서 Unity 창 두 개로 [기본 카드 네 장](../art-concepts/play/room-live.png), 확률표, [상세 순서표와 선택 대기](../art-concepts/play/room-locked.png)를 확인하고 기본 화면으로 돌아온다.

### 본인에게 돌아온 결정타

[반사 신경으로 보리가 맞은 결산](../art-concepts/play/summary-self.png)에서 이름은 한 번만 나온다. 주체와 대상이 같은 단독 타격은 어느 쪽 체력이 얼마나 남아 있었는지 쓴다. `-Mode EndCard -SavePrefixes endcard-self`로 반사 신경, 상대의 자폭, 캡슐 세 경우의 기본 결산과 전체 기록을 대조한다.

### 저장공간을 아끼는 첫 실행 검사

`-Mode Solo -SavePrefixes home,draft,coach-start,coach-finish,album`으로 첫 화면과 직원 선택을 남긴다. 예전 실시간 방의 입력 대기만 재현 가능한 시계로 검사한다. 현재 첫판의 기본 동선은 `-Mode Brief`로 확인한다. `-Mode Network -Players 2 -Width 800 -Height 450 -Pace 2 -FullMatch -GuestSizes 1024x768 -SavePrefixes simple-online,result,summary-live,lastplay-online,recovered`는 재접속부터 함께 본 결정타와 재경기까지 대조한다. 화면을 선별해도 장면을 그린 뒤의 유효성 확인과 마지막 경기 데이터 비교는 그대로 실행한다.

## 0.87의 확인 지점

- 앞선 실행판의 기준 커밋은 `0d11342`다. 이번 ZIP의 SHA256은 `A0AA4660136F85D1CF5FE6032911BC753CEBBC32DEAD1379C2475C604C65B05B`다.
- Windows 1024×768에서 Simple, Brief, EndCard, Entrance, Reveals, Actions, Crowd, Pictures, Search를 확인했다. 800×450에서는 [첫판](../art-concepts/play/home-begin.png)과 원정 24경기, 마지막 선물, 직원 선택과 방 코드 입력을 확인했다.
- Solo로 첫 실행을 검사하고 다시 켜서 키 설정과 보관한 장면 12개를 확인했다. Network에서는 Windows 검사 앱 두 개로 800×450과 1024×768을 연결했다. 세 경기 예상 승률, 결정타를 함께 본 시점, 최종 경기 데이터가 일치했고 재접속과 재경기를 확인했다.
- 패키지 중계소로 2·3·4인 방을 각각 16·12·10턴 진행했다. 별도 2인 방에서는 11턴 뒤 마지막 장면을 함께 재생했다.
- [첫판과 친구 초대](../fortune-quick.txt)는 `시작하기.txt`, [상세 안내](../fortune-start.txt)는 `상세안내.txt`에 들어 있다.

## 0.88에 포함한 작업

| 플레이 시점 | 바뀐 점 | 검사 |
| --- | --- | --- |
| 처음 시작 | [Enter 안내](../art-concepts/play/opening-staff-enter.png)와 [팀 체력](../art-concepts/play/staff-health.png)을 먼저 읽는다. | Entrance, Solo |
| 카드를 낸 뒤 | [아래 순서표](../art-concepts/play/hit-stub-fit.png)에 아직 행동하지 않은 얼굴과 지금 공개된 동작을 표시한다. 확률은 그 효과가 보일 때만 붙인다. | Simple, Actions |
| 다른 직원의 연쇄 | 원래 순번을 유지하고, 닿을 때만 기존 동작을 [반격](../art-concepts/play/turn-reply.png)이나 [추가 행동](../art-concepts/play/turn-aid.png)으로 교체한다. | Simple, PaceClip |
| 타격 | 강타의 정지가 풀리면 [양끝](../art-concepts/play/hit-stub-release.png)이 떨어진다. 기본 효과에서만, 피해량을 가리지 않을 때만 적용한다. | EndCard, PaceClip |
| 다음 선택 | [사진 보기](../art-concepts/play/turn-photo-button.png)를 누르거나 ↑로 지난 턴의 큰 사고나 회복을 본다. Home은 전체 목록이다. 자동 선택 중이거나 이전 턴의 일부를 받지 못했으면 한 줄을 표시하지 않는다. | Simple, DrawPhotoChecks |
| 원정 예고 | [시작 장비](../art-concepts/play/gear-short-use.png)와 [추가 장비](../art-concepts/play/gear-new-use.png)를 제자리에서 읽는다. 클릭이나 Enter로 직원증을 연다. | Brief |
| 원정 결산 | [내 한 방](../art-concepts/play/result-my-best.png)에서 활약과 사고를 함께 본다. 둘은 서로 다른 시점의 기록이다. 누르면 두 장의 사진을 연다. | Brief, EndCard |
| 2배속 수신 | 직전 준비 동작이 일치하면 [발사](../art-concepts/play/room-late-lead.png)를 한 프레임 먼저 보이고 [타격](../art-concepts/play/room-late-contact.png)에 체력을 바꾼다. 끊겼다 돌아오면 지난 동작을 끼워 넣지 않는다. | Simple, Network |
| 결정타 | `TurnReadout.Live`는 리플레이 상태의 첫 두 틱에도 공격자와 합동기 동료를 유지한다. 아직 이름을 공개하지 않은 대상에만 물음표를 보인다. | Simple, EndCard |
| 같은 별명의 결정타 | [발사](../art-concepts/play/crew-final-pair.png)와 [타격](../art-concepts/play/crew-final-hit.png)까지 두 사람의 이름표를 강조한다. [다시 보기](../art-concepts/play/crew-final-replay.png)에도 자리 번호가 남는다. | Simple |
| 원정 오발 | 좁은 자리에서 뜨는 직원의 숫자만 예약 높이를 78에서 64로 줄였다. [우산 쪽으로 가던 −1](../art-concepts/play/amount-side-before.png)이 [보리 발밑](../art-concepts/play/amount-side-after.png)에 남는다. | Gauges, 분실물 센터 7481틱 |
| 점프 오발 | [시후 옆에 뜨던 −6](../art-concepts/play/amount-duo-before.png)은 [보리 옆](../art-concepts/play/amount-duo-after.png)에 남긴다. 첫 배치 때만 뛰어오른 공격자의 착지 위치도 함께 고려한다. | Gauges, 심야 매점 6536틱 |
| 열쇠와 부스 | [결승타](../art-concepts/play/rope-contact-after.png)와 [퇴장](../art-concepts/play/rope-moving-after.png)에서 −8이 바구니 밑을 따른다. 일반 팀 표식에 같은 배치를 강제하면 지나가는 직원 쪽으로 밀릴 수 있다. | Gauges, `CheckTightNumbers`의 마지막 다섯 장면 |
| 보호 표시 | [완장 효과가 열쇠를 지킬 때](../art-concepts/play/guard-key-clear.png)는 숫자가 옆자리를 쓴다. 보호 표시와 피해량이 한곳에 몰리지 않게 한다. | Actions, `CheckManySigns` |
| 두 번째 무리 | 수상 경주장의 [시후 점프](../art-concepts/play/wave-parcel-hit.png) 뒤 [인계품](../art-concepts/play/wave-parcel-open.png), 야간 콘서트의 건우 공격 뒤 장비 효과, 반품 창구의 긴급 출동 안내를 확인한다. 상단이 다음 안내로 바뀌어도 맞은 자리에는 피해량이 남아야 한다. | Gauges, `FESTIVAL_WAVE_FOLLOWUP` |
| 2인 원정 | [기본 장비](../art-concepts/play/room-gear-quick.png)에서 직원증, [결산](../art-concepts/play/room-best-self.png)에서 사진을 열고 돌아온다. | Network -Expedition -FullMatch |

같은 카드와 무대가 나와도 원정 경로가 다르면 기록이 달라진다. 일반 원정 검사에는 `nightRoutes`, 보스 연습에는 `trialRoutes`를 쓴다. 결산의 숫자를 고정하지 않는다. `Trip.Highlight`의 네 열을 직접 비교해 두 장의 사진과 일치하는지 확인한다. 첫 구현 검사에서는 직전 실행의 오발 12를 고정해 다른 경로의 정상 오발 7을 실패로 처리했다.

## 0.88의 확인 지점

- [점검표](../fortune-review.md)의 다섯 항목으로 0.87은 73점, 0.88은 84점으로 평가했다. 이 수치는 개발 중의 자체평가다. 처음 하는 사람의 플레이 시간과 다른 집의 네트워크 상태는 이 검사에서 알 수 없다.
- `dist/Sillyeok-PC-0.88.0-Reaction.mp4`의 0초, 6초, 10초부터 같은 턴을 1배, 1.5배, 2배로 본다. 첫 구간 200번과 201번 프레임에서 ‘내 차례 · 돌진’이 ‘시후 반격’으로 바뀌고 체력이 변해야 한다.
- 1024×768에서 Simple, Brief, EndCard, Entrance, Reveals, Actions, Crowd, Pictures, Search, Finishes, Highlights, Gauges를 확인했다. 열쇠와 부스 배치 수정 후 같은 해상도에서 Sight 108경기를 확인했다. 숫자가 몸을 가리면 `CheckTightNumbers`의 구역, 경로, 배치와 타격 시각으로 재현한다.
- 보호 표시를 수정한 뒤 800×450에서 Gauges 여섯 묶음, Actions의 충돌 93건과 보호 표시 264개 화면, Bands 12장면을 확인했다. Simple, Brief, EndCard도 다시 통과했다. Crowd의 턴제 화면 1,331개와 Finishes의 192경기에서 검사 대상끼리 겹치지 않았다.
- Solo에서 키 배치 196회 교환과 재실행, 보관 장면 12개를 확인했다. Sound는 24kHz 스테레오 478.7초에 타격 198회, 오발 38회, 상대 회복 21회, 클리핑 0건이었다.
- 2인 빠른 한판에서 [방장](../art-concepts/play/turn-two-host.png)과 [손님](../art-concepts/play/turn-two-guest.png)의 최종 장면이 같았다. 4인 방의 재접속 직후에 밀린 동작이 이어지지 않는지 `FESTIVAL_LEAD_MISS`의 복귀 여부와 수신 간격으로 구별한다.
- 2인 원정 한 판에서 예측 24개, 자동 재접속, 마지막 선물, 결산과 재경기를 확인했다. 두 창에서 관찰한 604번의 타격은 준비 동작과 타격 정지가 남았다. 결과는 20승과 승차권 2장이었다. 모두 같은 PC에서 로컬 중계소를 사용했다.
- 마지막 배치 수정 뒤 같은 크기의 두 창에서 다른 경로로 다시 진행했다. 일반전 하나를 건너뛴 23전 22승, 승차권 5장, 양쪽 결산과 재경기가 일치했다. 타격 관찰 455건에서 정지 누락은 0건, 준비 동작 생략은 2건이다. 두 창 모두 `FESTIVAL_LEAD_MISS`에서 `resumed=False`, `step=8`, 수신 간격은 423ms와 428ms다. `FirstReportTick`은 250ms, `RoomContact.FirstFlight`는 6틱 안에서만 짧은 준비 동작을 보충한다. 결정타 46건은 준비부터 보였다.
- PC가 바쁠 때 한 번은 방 코드 생성 전 55초가 지나 추가 검사를 중단했다. 부하가 내려간 뒤 같은 기준으로 다시 실행해 방장 로그 생성부터 초대 파일 생성까지 37.8초가 걸렸다. CPU를 제한한 검사 시간이다. 일반판의 방 생성 시간과 구분한다.

## 0.93에 포함한 작업

- `c66bbb9`에서 지난 턴의 순변화와 함께 피해와 회복을 부호별로 표시했다. 재접속으로 첫 타격이 빠진 차례는 합계만 보여 준다.
- `fe1d52d`에서 일반 적의 체력과 내 이름을 키웠다. 적이 밀리거나 들어올 때는 `Gauges`와 `Sight`로 이름표가 붙는 위치를 검사한다.
- `87eb09e`에서 카드를 전부 확정한 뒤 동작을 공개하고 타격 후 허세와 대꾸를 연결했다. 단순히 리플레이 단계에 들어간 것과 체력 막대가 되감기는 시점은 다르다. `HitBeat.Recap`부터 노란 테두리를 쓴다.
- `5baf688`에서 장비를 얻을 확률과 리본 적용 결과를 구분하고 결산에 최종 타격을 적었다. `Highlights`에서 24전 23승인 두 팀의 결말을 확인할 수 있다.
- 21.85초의 실시간 전투와 느린 재생은 `ReviewClip`으로 녹화했다. [화면별 확인 지점](../fortune-review.md#093-허세와-오발)에 시간과 자료를 적었다.

## 0.92에 포함한 작업

- `bc693a0`에서 폐장조 네 명의 전진, 강타, 웅크림과 세 보스의 피격과 솜대장의 착지 그림을 연결했다. [동작 비교표](../art-concepts/play/weight-motion.png)는 실제 전투를 자른 화면이다. 원본은 [폐장조](../art-concepts/closing-crew-prompts.md)와 [상대](../art-concepts/after-hours-prompts.md)의 0.92 기록을 참고한다.
- `CrewMotion.cs`에서 `StrokeLandmarks`가 가리키는 발과 무기 표시를 그림에 맞춘다. `SparkHand`의 무기 궤적과 `SparkPressure`의 충격파는 접촉 전후의 시간을 다르게 쓴다. 몸이 멈춰 있어도 충격파는 퍼진다. `SparkFinale`의 착지 물보라는 바닥 접촉 때만 뜬다. 턴 시간, 위험도, 적중 대상과 피해 계산은 바꾸지 않는다.
- `PrimeStrike`는 첫 화면이 뜨기 전에 소리 없이 한 타격을 그려서 재사용할 그래픽을 준비한다. 실제 경기에는 연결하지 않는다. `TurnProfile`의 `FESTIVAL_POOL_READY`에서 화면과 효과음이 남지 않았는지, `FESTIVAL_FIRST_IMPACT`와 `FESTIVAL_TAIL`에서 첫 타격과 가장 느린 프레임을 따로 확인한다. 한 번 실행 안에서 2·3회차는 이미 그래픽을 쓴 상태다. 첫 실행끼리 비교하려면 검사판을 매번 새로 띄운다.
- [검사 명령](../fortune-play.md#실행-검사)의 `Duets`에서 `FESTIVAL_WEIGHT_OK`, `FESTIVAL_HOLD_FACES_OK`와 36장면을 확인한다. `Sight`로 얼굴과 숫자가 가려지는지, `Sound`로 강타·착지의 합성 피크를 확인한다. `F1 → 전투 카메라 → 고정`에서도 무기 궤적은 유지한다.

## 0.91에 포함한 작업

- [같은 피해량의 네 공격과 마지막 오발](../fortune-review.md#091-공격-모양과-합동기)을 비교한다. [합동기 여섯 조와 원정의 여덟 재질](../fortune-turns.md#누가-같이-쳤어)을 빠르게 찾으려면 로컬 `dist/실력겜-완료작업.html`에서 **플레이 영상 → 장면 바로 가기**를 연다.
- `9189643`에서 준비 자세, 휘두르는 방향, 합동기와 결승 폭죽을 연결했다. 타격 전에는 준비 동작과 날아가는 궤적을 보여 준다. `SparkImpact`가 실제 접촉 뒤에 `SparkDuet`, `SparkBoss`, `SparkRescue`를 고른다. 모양과 소리는 함께 공격한 두 직원으로 정한다. 맞은 쪽이 달라도 같은 조면 같은 연출을 유지한다.
- `77b711f`에서 원정 적이 강타할 때 `SparkCrash`가 재질별로 다른 모양을 그리게 했다. `NightRuntime`은 검사 장면을 찾으며 건너뛴 원정을 수첩에 적지 않는다. 실전 보상은 기존 규칙을 따른다.
- `1ac90d3`에 장면 비교표, 화면 25장과 영상 바로 가기를 포함했다.
- [검사 명령](../fortune-play.md#실행-검사)의 `Duets`에서 윤곽 33종, 승패, 오발, 타격 전 정보 노출, 화면 설정을 확인한다. `DuetClip`은 같은 추첨 가운데 24개를 녹화한다. 컷 길이를 바꿀 때는 [한국어 자막](../preview/Sillyeok-PC-0.91.0-Duets.guide.ko.vtt)의 제목 앞 시작 시각과 실제 자막 구간을 각각 맞춘다.

## 0.90에 포함한 작업

- [전투 화면과 검사 기록](../fortune-review.md#090-전투-연출)을 먼저 본다. [해나와 보리의 결승](../art-concepts/play/fireworks-duet.png), [합동기 오발](../art-concepts/play/fireworks-misfire.png), [카메라 고정](../art-concepts/play/fireworks-settings.png)이 기준 장면이다.
- `SparkShow`가 공격을 모으는 시점과 실제 타격을 구분한다. `SparkInk`와 `SparkImpact`가 궤적과 파편을 그리고 `StageLighting`이 바닥과 인물에 빛을 비춘다. 원정 적은 `SparkMaterial`, 회복과 방어는 `SparkRescue`에서 찾는다.
- 승패가 확정된 뒤 `SparkFinale`에서 불꽃과 합선을 나누고 `FinalCut.shader`가 표정을 그린다. 타격 직전까지 결과를 감추며 난수, 피해, 순서, 진행 저장과 통신 규칙을 유지했다.
- Windows 검사판에서 `Sparks`로 네 명의 승패와 합동기를, `Signatures`로 원정의 여덟 재질을, `Sound`로 소리 중복과 최대 음량을 확인한다. [검사 명령](../fortune-play.md#실행-검사)에 `SparkClip` 녹화 방법도 있다.

## 0.89에 포함한 작업

| 플레이 시점 | 바뀐 점 | 검사 |
| --- | --- | --- |
| 초대받은 친구 | 코드를 복사하고 [첫 화면](../art-concepts/play/title-invite-hint.png)에서 Ctrl+V를 누른다. [참가 확인](../art-concepts/play/title-invite-ready.png)에서 멈춘다. | Entrance |
| 경기 전 | 그만둔 방과 지나간 구간의 계산을 취소한다. 같은 대회의 이미 공개된 추첨은 이어 쓴다. | CheckOpeningOdds, Simple, Brief |
| 첫 카드 | 두 번째 동작을 고를 때 [내가 낸 카드의 결과](../art-concepts/play/first-own-result.png)를 읽는다. 이미 큰 사건이 있으면 그 한 줄만 남긴다. | Brief |
| 반격 | [방금 맞은 친구와 반격하는 친구](../art-concepts/play/counter-answer.png)를 아래에서 이어 본다. 다음 피해는 닿을 때만 공개한다. | LinkTiming, Simple, PaceClip |
| 지난 턴 | [사진 한 장](../art-concepts/play/one-hit-view.png)에는 그 한 방의 체력 변화만 남겼다. R로 [오발](../art-concepts/play/slow-first-slip.png)부터 [나눔](../art-concepts/play/slow-third-heal.png)까지 천천히 본다. | Simple, Pictures, ReviewClip |
| 친구 방 | 선택 시간이 끝나도 재생이 대신 도장을 찍지 않는다. 방에서 확인한 최근 타격만 보여 준다. | Simple, Network |
| 2배속 | 같은 공격을 준비하던 도중 8틱과 450ms 안에 늦게 받은 한 타격은 [준비](../art-concepts/play/room-recovered-flight.png)와 [명중](../art-concepts/play/room-recovered-impact.png)을 나눠 보여 준다. | Simple, Network |
| 막차 원정 | [구역 보스](../art-concepts/play/bus-district-goal.png)에게서는 표를 얻고 [마지막 경기](../art-concepts/play/bus-final-goal.png)에서 탑승이 결정된다. [결정타](../art-concepts/play/bus-replay-odds.png)와 간단한 결산에서 예고 때 승률을 다시 본다. | Brief, Highlights, Network |
| 결산 | [내 장비](../art-concepts/play/night-gear-used.png)에서 실제 발동한 칸 수를 읽고 Tab으로 [해당 칸](../art-concepts/play/night-gear-item.png)을 연다. | EndCard |

## 0.89의 확인 지점

- 직전 결과를 잇는 조건은 `TurnReadout.Preceding`이 맡는다. 같은 묶음과 연속된 순서를 모두 확인한다. 마지막 자리의 공격이 출발할 때부터 다음 선택까지는 시작 시각이 이미 갱신된 상태다. 직전 묶음의 결과가 끼지 않도록 마지막 타격 예외를 유지한다.
- 사진에서 재생하는 동안 현재 경기와 재생용 체력을 구분한다. 뒤늦게 합류해 받은 기록이 짧다면 없는 공격을 복원하지 않는다. 자동 선택과 직접 제출을 둘 다 확인한다.
- `scripts/Test-Festival.ps1`의 `-Mode ReviewClip`은 같은 경기에서 직접 고른 카드, 실제 오발과 연쇄, 지난 턴, 재생, 다음 카드를 한 번에 검증한다. `-Mode PaceClip`은 한 턴을 세 속도로 비교한다. 영상은 로컬 `dist`에 있다.
- `-Mode Network`의 빠른 한판에서 캐릭터 교환, 전투 전 도장, 재접속은 검사 시한을 각자 둔다. `FESTIVAL_ROOM_TIMES`의 joined, lobby, briefing은 초 단위다. 게임의 행동 제한 시간에는 손대지 않는다.
- `FESTIVAL_ROOM_OPEN_OK`에서 전원 입력과 일반 공격 두 번을 확인한 뒤 손님을 끊는다. `phase=Replay`면 첫 두 타 안에 결판난 경우인지 확인한다. `FESTIVAL_ROOM_OPENINGS_OK`에서 첫 타 승패와 시간 초과를 구분한다.
- 한 PC에서 여러 창을 띄울 때 `-ProbeTimeoutMultiplier`가 2 이상이고 현재 버전끼리 연결하면 먼저 `FESTIVAL_WINDOWS_READY`가 남는다. 두 창 이상을 켜는 시간을 같은 방에서 답변을 기다리는 시간과 구분한다. 다른 버전과 검사할 때는 이 절차를 건너뛴다.
- `RoomContact.Delay`가 5틱을 지나서 짧게 타격을 멈추는 조건은 2배속, 직전 렌더 프레임에서 확인한 같은 공격, 이번 화면에서 타격 후 6틱 이내다. `stale`에 5틱을 넘은 건이 모두 잡힌다. 그중 `lateHolds`는 자세가 살아난 건수다. `noLead`와 `noStop`은 5틱 이내의 표본이다. 250ms가 넘는 렌더 공백이나 복귀 직후에 지난 타격을 재생하지 않는다.
- 녹화판의 검사 사진과 연속 프레임을 분리했다. `-Mode PaceClip`에서 연속 프레임은 780장이다. 이름이 있는 일반 검사 사진은 `-Mode Simple`에서 남긴다.
- `stopEstimates`에는 경기 예고 때 계산을 마친 확률만 남긴다. `FESTIVAL_BOSS_REPLAY_OK`에서 선물 교환을 뺀 보스전 다섯 번과 기록이 없는 복귀 화면을 확인한다. [다섯 장 패배](../art-concepts/play/bus-lost-odds.png)와 [네 장 승리](../art-concepts/play/bus-won-odds.png)는 모두 24전 23승이다. `FESTIVAL_BUS_LIMITS_OK`는 1% 미만과 약 100%를 긴 명찰과 나란히 보인 뒤 원래 값으로 돌려놓는다.

## 다음 작업

1. 처음 온 사람이 한 장을 내고 다음 차례에서 자신의 결과를 찾는지 관찰한다. 반격을 보자마자 누가 누구를 왜 쳤다고 생각하는지도 물어본다.
2. 서로 다른 집에서 같은 버전을 쓰고 초대 코드와 재접속을 확인한다. 인원수와 배속, 각자 본 마지막 타격을 비교한다.
3. 공개 배포 여부는 별도로 정한다.
