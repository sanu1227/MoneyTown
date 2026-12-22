# 실력겜 개발 이어서 하기

2026-12-22 KST. [14시 26분의 인수인계](2026-12-22/README.md)는 재개 전 기록이다. 그 문서의 세 항목을 이미 마쳤다. `crew-spring.patch`를 다시 적용하거나 `gear-preview.tsv`를 게임 파일 위에 덮지 않는다.

## 이번에 마친 작업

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

- `v0.70.0-preview` · `d6a9245` · `dist/Festival/Sillyeok.exe` 및 `dist/Sillyeok-PC-0.70.0-preview.zip`. ZIP의 490개 파일을 대조하고 실행했다. 원격에는 커밋과 태그가 있다. GitHub Releases에 파일을 올리지 않았다.
- 같은 PC에서 중계소를 통한 4인 실전, 동시 3개 방의 9개 접속을 확인했다. 별도 PC와 가정용 공유기를 거치는 접속은 미확인이다.
- 타격 영상은 `dist/Sillyeok-PC-0.69.0-Pace-KO.mp4`에 있다. 0초에 1배, 6초에 1.5배, 10초에 2배로 같은 턴을 재생한다. 자막이 안 보이면 플레이어에서 한국어 트랙을 켠다. [자막 원본](../preview/Sillyeok-PC-0.69.0-Pace.ko.srt)도 있다.
- 검사용 빌드는 `dist/FestivalQA`이며 이후 작업을 담고 있을 수 있다.

## 0.70에서 추가한 작업

[다음 장비의 조합 미리보기](../fortune-expedition.md#다음-장비가-내-조합을-어떻게-바꿀까)를 반영했다. 직원증의 **조합 확률**이나 다음 빈칸의 **뽑힐 후보 보기**로 진입한다. 16계열 후보 1,008건과 실제 지급 32건, 4인 방의 개별 고정을 검증했다. 0.70부터 실행판에 포함되어 있다.

[동작별 타격](../art-concepts/play/turn-gesture-press.png)도 반영했다. 0.70.0 비교 영상 `dist/Sillyeok-PC-0.70.0-Gesture-KO.mp4`에서 6초마다 직원이 바뀐다. 같은 직원을 네 번 재생하며 피해와 발표 시점을 고정해 모양과 소리를 비교했다.

## 0.70 이후 작업

[선택 안내](../fortune-turns.md#내-표가-찍혔을까)를 고쳤다. 마우스와 방향키의 확정 방법, 자동 선택과 일시 정지, 방에서 표를 받기 전후를 구별한다. 800×450 전투와 크기가 다른 네 창의 방장·손님 검사를 마쳤다.

[추첨 표](../art-concepts/play/ticket-press.png)의 아랫단이 소리에 맞춰 여섯 번 잘린다. 손이나 번호로 결과를 바꿀 수 없다. 0.71.0 작업본의 첫 경기는 `dist/Sillyeok-PC-0.71.0-Opening.mp4`다. 같은 폴더에 자막 파일도 있다. 버전이 바뀌기 전이라 현재 실행판과 QA판 모두 게임 시작 로그는 0.70.0으로 뜬다.

[지난 턴의 행동 확률](../fortune-turns.md#지난-턴을-한-타씩)을 반영했다. 빠른 한판의 일반 표에서 첫 타만 다룬다. 4인 오발 20% 중 건우에게 맞을 확률은 5%다. 인기 폭발이면 지정된 한 명에게 모두 간다. 2~4인 60경기와 재접속 시점의 기록을 검사했다.

[한 타씩](../art-concepts/play/turn-photo-arc.png)에서 전투와 같은 동작을 보여 준다. 보통 한쪽의 체력만 남기고 [완장 폭탄](../art-concepts/play/turn-photo-bomb.png)처럼 두 쪽이 바뀌면 양쪽을 표시한다. [2.5%처럼 정확히 나누어지는 값](../art-concepts/play/turn-odds-capped.png)에 붙던 약도 제거했다.

[자동 합동기](../art-concepts/play/team-auto-ready.png)와 [실제로 둘이 뛸 때](../art-concepts/play/team-duet-link.png)를 구분했다. 다음 차례의 표적이나 피해가 미리 보이면 안 된다. 게이지와 두 초상화는 현재 보이는 순서를 기준으로 그린다.

## 다음 작업

0.71 작업본의 첫 조작과 지난 턴 읽기를 새 실행판에서 확인한다. 출시용 폴더와 ZIP의 내용, 최소 화면과 네 명의 인터넷 방을 대조한다.
