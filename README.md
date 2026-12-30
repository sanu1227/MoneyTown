# 실력겜

**Windows 64비트 개발판 0.96.0** · [시작하기](docs/fortune-quick.txt) · [조작과 친구 초대](docs/fortune-start.txt) · [모험 도감](docs/fortune-guide.html) · [QA 기록](docs/fortune-qa.md)

한 팀이 체력 하나를 나눠 쓴다. 매 턴 각자 동작을 하나씩 고른다. 내 망치에 친구가 맞을 수도 있고, 거의 다 잡은 보스가 회복할 수도 있다.

![솔로 플레이, 멀티 플레이, 튜토리얼이 있는 첫 화면](docs/art-concepts/play/qa95-home.png)

## 시작하기

`Sillyeok-PC-0.96.0-preview.zip`을 새 폴더에 모두 풀고 **Sillyeok.exe**를 실행한다. `Relay` 폴더도 함께 둔다.

- **1 솔로 플레이**를 처음 누르면 건우로 한 턴을 연습한다. 동작을 하나 고르고, 화면이 멈추면 체력 변화를 본 뒤 Enter를 누른다. **Esc**로 건너뛰거나 첫 화면에서 **T**로 다시 할 수 있다.
- 만화를 Enter로 넘기고 **← →**로 캐릭터를 고른다. **↑**를 누르면 **← →**로 모드를 바꾸고 **Enter**로 확정할 수 있다. 게임을 시작하면 동료 세 명은 자동으로 움직인다.
- **2 멀티 플레이**에서 방을 만들면 2~4명이 함께할 수 있다. 방장은 Ctrl+C로 코드를 복사해 친구에게 보낸다. 친구는 첫 화면에서 Ctrl+V를 누르고 코드를 확인한 뒤 Enter를 누른다. 대기실에서 모두 준비하면 시작한다.

두 모드 모두 **일반전**과 **모험** 중 고를 수 있다. 일반전은 남은 팀 체력으로 다음 라운드에 도전한다. 세 번 연속 이기면 우승이다. 모험에서는 여섯 구역을 지나 마지막 보스를 쓰러뜨려야 한다. 게임을 시작할 때마다 난이도를 하나 뽑아 팀 전체에 적용한다.

[동작 고르기](docs/art-concepts/play/qa96-pick.png) · [동료의 공격이 나에게 맞았을 때](docs/art-concepts/play/qa96-team.png) · [도장으로 체력 회복하기](docs/art-concepts/play/qa96-aid.png) · [한 턴 결과 읽기](docs/art-concepts/play/qa96-results.png)

| 캐릭터 선택 | 전투 |
|---|---|
| ![일반전과 모험 전환, 캐릭터 선택](docs/art-concepts/play/qa96-draft.png) | ![팀 체력, 적, 동작 카드 네 장](docs/art-concepts/play/qa96-fight.png) |

## 한 턴 해 보기

카드를 클릭하거나 **J** 휘두르기, **Space** 점프, **Q** 돌진, **E** 내려찍기로 바로 선택한다. **← →**로 미리 본 뒤 Enter로 확정해도 된다. **Home**을 누르면 지난 턴 결과가 열린다. **F2**로 전투 정보를 보고 **V**로 화면 효과 강도를 바꾼다.

모험에서 [노선표](docs/art-concepts/play/qa96-route.png)를 열면 남은 길을 볼 수 있다. [다음 전투를 준비할 때](docs/art-concepts/play/qa96-next.png) **직전 전투**를 누르면 방금 끝난 경기의 결과가 나온다.

[결과 화면](docs/art-concepts/play/qa96-result.png)에서 혼자라면 다시 플레이를 누른다. 친구와 바로 한 판 더 하려면 모두 재경기를, 다른 친구를 초대하거나 캐릭터를 바꾸려면 모두 대기실을 고른다.

[등장인물](docs/fortune-world.md) · [전투 규칙](docs/fortune-turns.md) · [모험과 장비](docs/fortune-expedition.md) · [개발 기록](docs/development-log.md)

인터넷 방은 [iroh 공개 중계망](https://www.iroh.computer/pricing)을 사용한다. 방장이 게임을 종료하면 방이 닫힌다. 같은 사설망이면 **LAN · 직접 연결**을 쓸 수 있다.

빌드에는 Unity 6.3 LTS, .NET 10 SDK와 Rust MSVC x64가 필요하다. Windows에서 `./Build-Unity.ps1 -Target Festival`을 실행하면 `dist/Festival/Sillyeok.exe`가 나온다. 도감을 넣어 압축할 때는 Node.js도 쓴다. [빌드와 검사 방법](docs/fortune-play.md#로컬-빌드) · [이전 버전 기록](https://github.com/sanu1227/MoneyTown/blob/02129e8/README.md)

개발 기록은 `node scripts/Build-FestivalHistory.cjs`로 묶는다. `origin/main`에 저장한 첫 기획부터 각 커밋의 변경·검증과 게임 화면을 `dist/실력겜-완료작업.html`에서 검색할 수 있다. 기존 플레이 영상이 있으면 버전별로 골라 본다. 게임 화면과 영상은 로컬 원본을 열기 때문에 HTML을 그 자리에 두고 본다.

<details>
<summary>0.93까지의 화면과 당시 플레이 방법</summary>

**0.93 허세와 오발** · 시후가 “적만 칠게!”를 외쳤다. 보리가 맞았다. [“적만 친다며?!”](docs/art-concepts/play/turn-retort.png) 카드로 동작을 고르면 효과와 대상은 추첨한다. [네 명이 고른 동작](docs/art-concepts/play/turn-all-picks.png)과 [오발 리플레이](docs/art-concepts/play/turn-rewind.png)를 게임에서 확인해 보자.

[지난 턴](docs/art-concepts/play/turn-mixed-hp.png)에서 피해와 회복을 따로 볼 수 있다. [최종 장비](docs/art-concepts/play/gear-final-receipt.png)를 누르면 리본이 누구에게 얼마나 들어갔는지 나온다. [24전 23승 두 팀의 다른 결말](docs/fortune-review.md#093-허세와-오발)에는 승부를 가른 한 방이 남는다.

![건우가 망치로 꿀꺽통을 치는 순간, 붉은 충격파와 피해 4가 보인다](docs/art-concepts/play/weight-hammer.png)

**0.92 강타와 착지** · 건우가 망치를 내리꽂는다. 꿀꺽통이 찌그러진 사이 충격파가 경기장을 가로지른다. [해나의 음표](docs/art-concepts/play/weight-drum.png), [보리의 돌진](docs/art-concepts/play/weight-dash.png), [시후의 뒤꿈치](docs/art-concepts/play/weight-kick.png)도 이 장면에선 똑같이 4를 깎는다. 한 방에 몇 점이 나올지는 여전히 운이다.

**결정타 뒤에도 한 번 더 쿵!** [솜대장이 바닥에 떨어질 때](docs/art-concepts/play/weight-surf.png) 두 사람의 색이 섞인 물보라가 솟는다. 체력은 처음 맞을 때만 줄어든다. [동작 비교와 성능 확인](docs/fortune-review.md#092-강타와-착지)

**같이 치면 뭐가 터질까?** 건우와 시후가 치면 [시계가 멈추고](docs/art-concepts/play/duets-watch.png), 해나와 보리가 치면 대관람차에 팝콘이 탄다. [여섯 조의 합동기](docs/fortune-turns.md#누가-같이-쳤어)는 같은 팀이 맞아도 그대로 터진다. [원정 일반전](docs/fortune-turns.md#원정에서-큰-공격을-맞았다면)에서는 톱니바퀴가 갈라지고 발밑에서 얼음기둥이 솟는다. [네 동작](docs/fortune-review.md#091-공격-모양과-합동기)은 궤적이 달라도 추첨 확률이 같다.

**0.91 전투 보기** · [팝콘 대관람차](docs/art-concepts/play/duets-wheel.png) · [네 명이 플레이한 방에서 다시 본 결정타](docs/art-concepts/play/duets-room.png) · [53.5초 영상의 24장면](docs/fortune-review.md#535초로-보는-전투) · [실행판과 성능 확인](docs/fortune-review.md#091-실행판과-성능-확인)

**0.90의 마지막 한 방** · [건우의 번개](docs/art-concepts/play/fireworks-hammer.png), [해나의 음표](docs/art-concepts/play/fireworks-music.png), [보리의 팝콘](docs/art-concepts/play/fireworks-pop.png), [시후의 발차기](docs/art-concepts/play/fireworks-kick.png)가 경기장을 밝힌다. 합동기로 결승을 끝내면 두 사람의 표정이 나란히 뜬다. [자기 팀을 쓰러뜨리면](docs/art-concepts/play/fireworks-misfire.png) 누가 잘못 맞았는지도 보인다.

**바로 보기** · 첫 화면에서 **F2 → J → 교환 · 대형 사고**를 연다. ‘수상한 문병’ 두 편에서 [해나가 건우를 29 회복하는 장면](docs/art-concepts/play/fireworks-lucky.png)과 [보리가 자기 팀 체력 61을 날리는 장면](docs/art-concepts/play/fireworks-unlucky.png)을 비교해 보자.

전투 중 **V**로 화면 효과를 줄인다. 조명과 불꽃은 두고 흔들림과 굴절을 끄려면 [F1 → 전투 카메라 → 고정](docs/art-concepts/play/fireworks-settings.png)을 누른다. [0.90 전투 영상과 점검 기록](docs/fortune-review.md#090-전투-연출) · [이전판의 시후 발차기](docs/art-concepts/play/last-quick.png)

**0.89에서 바뀐 점** · 건우가 시후를 잘못 때려 팀 체력이 2 줄었다. 건우의 사과로 2가 돌아오더니 시후의 나눔으로 2가 더 찼다. 순식간에 지나갔다면 **지난 턴 → 건우 → R**을 누른다. [첫 타격](docs/art-concepts/play/slow-first-slip.png)부터 [3타째 시후의 나눔](docs/art-concepts/play/slow-third-heal.png)까지 천천히 본다. [플레이 점검표](docs/fortune-review.md)

막차 원정에서 두 팀이 똑같이 24전 23승을 했다. [예상 승률 92%였던 팀](docs/art-concepts/play/bus-lost-odds.png)은 막차를 놓쳤고, [30%였던 팀](docs/art-concepts/play/bus-won-odds.png)은 탔다. 마지막 보스전에서 이겼느냐가 결말을 가른다.

<details>
<summary>0.69부터 0.88까지 바뀐 점</summary>

**0.88에서 바뀐 점** · 아래 [순서표](docs/art-concepts/play/hit-stub-fit.png)에서 내 얼굴과 고른 동작을 따라간다. 큰 사고를 놓쳤다면 [사진 보기](docs/art-concepts/play/turn-photo-button.png)를 누른다. 원정에선 [장비의 효과](docs/art-concepts/play/gear-short-use.png)와 [내가 낸 기록](docs/art-concepts/play/result-my-best.png)을 바로 볼 수 있다. [플레이 점검표](docs/fortune-review.md)

**0.87에서 바뀐 점** · [전투 전](docs/art-concepts/play/brief-quick.png)에 목표와 확률을 확인하고 [아래 네 장 중 하나](docs/art-concepts/play/simple-default.png)를 고른다. [지난 턴](docs/art-concepts/play/simple-past.png)을 열어도 다음 카드가 제자리에 있다. [결산](docs/art-concepts/play/summary-quick.png)은 승패와 결정타부터 보여 준다.

**0.86에서 바뀐 점** · [내 별명 여섯 글자](docs/art-concepts/play/order-nick-full.png)를 ‘나’ 표시 옆에서 읽을 수 있다. 친구와 별명이 겹치면 [누가 몇 번째 자리인지](docs/art-concepts/play/duet-name-field.png) 캐릭터 이름과 함께 표시한다. [둘이 합동기를 쓰다가 한 명이 맞은 사진](docs/art-concepts/play/duet-name-four.png)에서도 누가 맞았는지 확인할 수 있다.

**0.85에서 바뀐 점** · 인형뽑기 [집게가 옆으로 움직일 때](docs/art-concepts/play/booth-crane-slide.png)와 [두 장난감이 함께 터질 때](docs/art-concepts/play/break-release.png) 동작이 타격 박자에 맞는다. 다트가 [7점과 0점에서 두 번 튕겨도](docs/art-concepts/play/dart-twice.png) 어디서 멈췄는지 보인다. 놓쳤다면 **지난 턴**을 열고 [금색 번호의 사진](docs/art-concepts/play/dart-photo-twice.png)을 누른다.

**0.84에서 바뀐 점** · [해나가 적에게 체력 4를 줬다.](docs/art-concepts/play/charge-gift.png) 덕분에 합동기도 두 칸 찼다. 왼쪽 아래 노란 표는 이번에 실제로 찬 칸 수다. **지난 턴 → 한 타씩**에서 [충전한 순간](docs/art-concepts/play/meter-photo-earned.png)과 [둘이 합동기를 쓴 순간](docs/art-concepts/play/meter-photo-duet.png)을 다시 볼 수 있다. 전투를 빠르게 돌려도 무대와 카메라가 타격에 맞춰 움직인다.

**0.83에서 바뀐 점** · 시후가 “미안!”이라고 하자 보리가 앞으로 지나갔다. [누가 말했는지](docs/art-concepts/play/apology-end.png) 놓치지 않도록 이름과 말풍선을 같은 쪽에 붙인다. [네 명이 동시에 외치며 달릴 때](docs/art-concepts/play/shout-run.png)도 이름이 위아래로 덜 움직인다. 지난 턴은 **한 타씩**을 누르고 사진 위에서 휠을 굴린다. 아래로 굴리면 [다음 장](docs/art-concepts/play/wheel-next.png), 위로 굴리면 이전 장이다.

**0.82에서 바뀐 점** · 시후가 한 번에 셋을 맞히고 한 마리가 새로 들어왔다. 이때 위쪽에 [총 피해 −7과 1마리 난입](docs/art-concepts/play/swap-belt.png)이 함께 뜬다. 새 적이 [벨트에 내려앉으면](docs/art-concepts/play/belt-stop.png) 양쪽 멈춤쇠가 안으로 모인다. 꼬리잡기에선 마지막 적이 등장할 때 [꼬리표](docs/art-concepts/play/swap-tag.png)를 확인한다.

[건우와 해나의 합동기](docs/art-concepts/play/shoe-attack.png)로 여러 적이 튕겨 나갈 때 체력 막대도 각 적을 따라 움직인다. 기습전에서 새 적과 자리가 겹치면 [해나가 옆으로 비켜 준다](docs/art-concepts/play/wave-space.png).

열쇠를 얻었는데 적 체력이 19나 남았다면 [지난 턴의 금색 번호](docs/art-concepts/play/unit-key.png)를 연다. 건우가 구명 부표의 마지막 체력 1을 깎았고, 살아남은 적들의 체력이 19라는 걸 한눈에 볼 수 있다. [옆에 있던 적이 떨어뜨린 열쇠](docs/art-concepts/play/photo-turn-scope.png)엔 그 적의 이름이 표시된다. 위의 **2턴 합계**는 턴 전체의 체력 변화이고 **4마리 총 −7**은 사진 속 한 방의 피해다.

**0.81에서 바뀐 점** · 막차 원정에서 카드를 고른 뒤에도 [왼쪽 위에 이번 길의 목표](docs/art-concepts/play/goal-tunnel-draw.png)가 남는다. 기습전에서는 화살표로 [둘째 무리가 오는 쪽](docs/art-concepts/play/waves-arrive-right.png)을 알려 준다. 첫 무리를 누가 쓰러뜨렸고 피해가 얼마였는지도 함께 보인다.

열쇠 사냥에서 열쇠를 가진 적을 쓰러뜨리면 [자물쇠가 열쇠로 바뀐다](docs/art-concepts/play/keys-contact.png). 합동기가 잘 터지면 [한 방으로 두 칸](docs/art-concepts/play/keys-together.png)을 채울 수도 있다. 누가 열쇠를 얻었는지 놓쳤다면 지난 턴에서 [금색 번호](docs/art-concepts/play/street-book-key.png)를 누르면 된다. 동료가 달려올 때에도 [회복 수치](docs/art-concepts/play/steady-bori.png)가 같은 쪽에 남는다.

**0.80에서 바뀐 점** · 내 공격에 내가 맞을 확률은 얼마일까? 빠른 한판에서 **F2**를 누르면 [팀 전체 20%와 한 명당 5%](docs/art-concepts/play/chance-person-four.png)를 구분해 볼 수 있다. 합동기가 돌아오면 [어느 쪽이 맞았는지](docs/art-concepts/play/duet-return-rise.png) 휘어지는 선과 숫자로 따라갈 수 있다.

[네 사람이 카드를 공개하는 순간](docs/art-concepts/play/street-names-ready.png) 각자 고른 동작을 한다. [내 발밑에만 뜨는 표시](docs/art-concepts/play/step-jump.png)로 내 자리를 찾자. 무슨 카드를 골라도 확률은 똑같다. 처음이라면 압축을 풀고 **시작하기.txt**를 열면 된다.

**0.79에서 바뀐 점** · [둘이 합동기를 쏘고](docs/art-concepts/play/duet-cord-break.png) 그중 한 명이 맞았다면 **지난 턴 → 한 타씩**을 열어 보자. [누가 맞았는지](docs/art-concepts/play/turn-pair-lead.png) 보인다. 마지막 타격에 날아가면 바닥에 떨어지는 소품과 소리로도 누군지 알 수 있다.

원정에서 [방금 뽑은 카드의 확률](docs/art-concepts/play/draw-live-third.png)이 직원 이름 밑에 뜬다. [무기와 스킬이 만난 장면](docs/art-concepts/play/turn-mix-cross.png)이나 [비밀 메뉴가 발동한 장면](docs/art-concepts/play/turn-mix-menu.png)을 누르면 조합 재료까지 보인다. [기본 공격](docs/art-concepts/play/gear-basic.png)과 [실제로 무기가 나간 순간](docs/art-concepts/play/gear-weapon.png)도 구별하기 쉬워졌다.

**0.78에서 바뀐 점** · 둘이서 [친구를 때리면](docs/art-concepts/play/duet-miss-friend.png) 한 사람씩 놀란다. 먼저 휘두른 쪽에서 높은 소리가 나고 짝이 낮은 소리로 답한다. [F5 만화](docs/art-concepts/play/comic-pick-time.png)에도 두 명이 함께 나오고 내 카드를 고를 시간이 보인다.

혼자 원정 중이라면 [왼쪽 Shift로 손패를 읽을 때](docs/art-concepts/play/hand-auto-paused.png) F3도 잠깐 쉰다. 온라인에서는 [확률표나 설정을 보더라도](docs/art-concepts/play/settings-auto-sent.png) 자동 선택이 작동한다. 첫 장비에 마우스를 올리면 [변형 스킬이 만들어진 이유](docs/art-concepts/play/opening-skill-source.png)를 볼 수 있다.

**0.77에서 바뀐 점** · [지난 턴 ›](docs/art-concepts/play/past-shortcut.png)를 누르면 [누가 얼마나 때렸는지](docs/art-concepts/play/past-open-full.png) 한눈에 보인다. 적이 자기 공격에 맞으면 타격음 뒤에 고무줄 소리가 따라온다. [적의 자폭](docs/art-concepts/play/rival-return-health.png)과 [우리 팀의 자폭](docs/art-concepts/play/crew-return-health.png)에는 체력이 얼마에서 얼마로 바뀌었는지도 뜬다. 빠른 한판 결산에는 경기마다 바뀐 우승 확률이 남는다.

**0.76에서 바뀐 점** · [친구 얼굴 옆 숫자](docs/art-concepts/play/friend-turn-total.png)를 누르면 [그 친구가 때린 순서](docs/art-concepts/play/friend-turn-chain.png)가 펼쳐진다. 지난 결과를 숨겼다면 [기록을 여는 키](docs/art-concepts/play/lesson-log-key.png)를 안내한다. [자기 공격에 맞은 적](docs/art-concepts/play/rival-self-hit.png)은 제자리에서 휘청인다. [결산](docs/art-concepts/play/finish-self.png)에는 자폭 직전 체력이 남고, [이번 경기 승률](docs/art-concepts/play/finish-odds.png)과 우승 확률을 구분했다.

**0.75에서 바뀐 점** · [반격 손패](docs/art-concepts/play/hand-record-friend.png)를 펴면 누구에게 얼마나 맞았는지 보인다. [전부 막은 직원](docs/art-concepts/play/guard-press.png)은 발을 디뎌 버티고, [회복을 받은 인형](docs/art-concepts/play/medicine-tiger.png)은 기뻐서 뛴다. [설정에서 남은 초](docs/art-concepts/play/settings-live.png)를 보거나 [나가기](docs/art-concepts/play/settings-guest-leave.png)를 취소해도 온라인 경기는 계속된다. 사건 시연에서는 [10억 분의 1](docs/art-concepts/play/cinema-find-repair-rate.png) 같은 확률도 검색할 수 있다.

**0.74에서 바뀐 점** · [한 명이 네 번 때렸다면](docs/art-concepts/play/turn-four-punches.png) 순서표에 4타가 남는다. [내가 나를 때리면](docs/art-concepts/play/turn-bori-self-three.png) 피해 숫자가 내 쪽에 뜬다. [주 표적이 7, 옆의 셋이 1씩](docs/art-concepts/play/street-fan-guard.png) 잃으면 순서표에는 적 피해 10이 찍힌다. [방 코드의 오타](docs/art-concepts/play/letter-typo.png)는 표시된 버튼으로 바로 고칠 수 있다.

**0.73에서 바뀐 점** · [동작을 골라 보자](docs/art-concepts/play/turn-first-choice.png). 마우스를 올리면 내 캐릭터가 [한 번 시범을 보인다](docs/art-concepts/play/ticket-try-jump.png). 싸움이 시작되면 [행동하는 친구와 체력 변화](docs/art-concepts/play/turn-friend-focus.png)에 집중할 수 있다. 칼퇴 승인, 단체 해고, 시간 초과마다 다른 소리가 난다.

**0.69에서 바뀐 점** · [용수철이 감기면](docs/art-concepts/play/turn-spring-duet.png) 직원이 몸을 낮춘다. [별 공이 닿을 때](docs/art-concepts/play/turn-pinball-land.png) 누가 맞았는지 드러난다. [2배속 강타](docs/art-concepts/play/turn-fast-pop.png)도 맞은 자세를 잠깐 보여 준다. [첫 원정 장비](docs/art-concepts/play/opening-hand-tips.png)는 두 줄만 먼저 읽고 궁금한 카드에 마우스를 올려 보자.

**0.70에서 바뀐 점** · [점프](docs/art-concepts/play/turn-gesture-jump.png)로 때리면 위로 솟고, [내려찍기](docs/art-concepts/play/turn-gesture-press.png)는 바닥을 울린다. 동작마다 모양은 달라도 확률은 같다. 원정에선 직원증의 [다음 빈칸](docs/art-concepts/play/next-gear-link.png)을 누르면 뽑힐 장비와 [내 조합에 생길 변화](docs/art-concepts/play/next-gear-skill.png)를 볼 수 있다.

**0.71에서 바뀐 점** · [표 아래에 홈이 찍히면](docs/art-concepts/play/ticket-press.png) 추첨 중이다. [두 사람의 얼굴에 노란 테두리](docs/art-concepts/play/team-duet-link.png)가 생기면 합동기다. 누가 누구를 때렸는지 놓쳤다면 다음 턴에 **한 타씩**을 눌러 보자. [내가 맞은 확률](docs/art-concepts/play/turn-odds-four.png)과 [양쪽 체력이 함께 줄어든 이유](docs/art-concepts/play/turn-photo-bomb.png)가 남는다.

**0.72에서 바뀐 점** · [나에게 돌아오는 공격](docs/art-concepts/play/turn-rebound.png)은 궤적이 한 바퀴 휘고 고무줄 소리가 난다. 빠른 한판 결산에서 **0**을 누르면 [승패를 가른 순간](docs/art-concepts/play/quick-finish-play.png)을 다시 본다. **G**로 [친구를 초대](docs/art-concepts/play/quick-finish-together.png)한다.

</details>

## 바로 해 보기

Windows 64비트용 **Sillyeok-PC-0.93.0-preview.zip**을 한 폴더에 모두 풀고 **Sillyeok.exe**를 실행한다. `Relay` 폴더도 같이 둔다.

| 첫 화면 | 어떤 판을 할까 | 보통 4인 평균 |
|---|---|---:|
| **1** 혼자 · **2** 친구랑 | 예선부터 결승까지 빠른 한판 | 2분 7초 |
| **N** 막차 원정 | 여섯 구역에서 무기, 특성, 장비가 하나씩 쌓인다 | 17분 11초 |

시간은 [1만 판 모의전](docs/fortune-expedition.md#난이도) 기준이다. 카드를 고르는 시간은 포함하지 않았다.

**친구랑 할 때**는 방장이 첫 화면에서 **2**를 눌러 방을 만든다. [위쪽 방 코드](docs/art-concepts/play/lobby-code.png)를 클릭하거나 **Ctrl+C**로 복사해 보낸다. 친구는 받은 코드만 복사한 뒤 첫 화면에서 **Ctrl+V**를 누른다. [코드를 확인한 뒤 Enter](docs/art-concepts/play/title-invite-ready.png)를 누르면 참가한다. 직접 쓰려면 첫 화면에서 **2**를 누른다. 전원이 준비하면 출발한다. [초대와 복귀 방법](docs/fortune-start.txt)

## 첫 한판

1. [첫 화면](docs/art-concepts/play/home-begin.png)에서 **1**을 누르고 [Enter로 만화를 넘긴다](docs/art-concepts/play/opening-staff-enter.png). [직원 한 명](docs/art-concepts/play/staff-health.png)을 고르고 **Enter**를 누르면 나머지 셋도 자동 합류한다.
2. [이번 경기 예상 승률과 행동 확률](docs/art-concepts/play/brief-first-choice.png)을 보고 **Space**로 시작한다. 혼자 첫 안내를 보는 예선에서는 **R**로 팀 도장을 펼친다. 친구 방에서는 **R**로 읽는 시간을 한 번 더 늘린다.
3. [아래 카드 한 장](docs/art-concepts/play/turn-boast.png)을 클릭한다. 어느 동작을 골라도 확률은 같다. 혼자면 선택할 때까지 기다려 준다. 온라인에서는 모두 고르거나 8초가 지나면 선택한 동작을 공개한다.
4. [왼쪽부터](docs/art-concepts/play/turn-order-start.png) 움직인다. **나**는 내 순번, 체크는 끝난 순번이다. [강타](docs/art-concepts/play/hit-stub-release.png)가 닿으면 숫자 양끝이 떨어진다.
5. **↑**로 [첫 동작의 결과](docs/art-concepts/play/first-own-result.png)나 큰 사건을 확인한다. **지난 턴**과 **Home**은 전체 목록을 연다. 얼굴을 누르거나 **↑ ↓**와 **Enter**로 차례를 고른다. 사진에서 **R**은 느린 재생, **Esc**는 뒤로 가기다. [자세히](docs/art-concepts/play/simple-expanded.png) 또는 **/**로 손패와 직전 결과를 펼친다.

기본 키는 **J 휘두르기 · Space 점프 · Q 돌진 · E 내려찍기**다. **메뉴**에서 자동 선택과 혼자 할 때의 재생 속도를 바꿀 수 있다. 친구 방의 속도는 대기실에서 방장이 고른다. **F1**은 조작과 설정, **F3**은 자동 선택, **1~4**는 응원, **Tab**은 전투 기록이다. [인원과 배속별 예상 시간](docs/fortune-turns.md#방-배속)

원정 첫길에서 [무기나 스킬](docs/art-concepts/play/gear-short-use.png)을 가리키면 효과가 보인다. 클릭하면 직원증에서 그 장비가 열린다. 혼자 할 땐 전투 시작 버튼에서 **←**를 눌러 스킬, 다시 누르면 무기를 읽을 수 있다. **자세히**를 누르면 [발동 순서](docs/art-concepts/play/opening-hand-tips.png)도 알 수 있다. 무기와 스킬은 각각 50%로 먼저 발동한다. 그다음에는 남은 쪽이 나온다. 오른쪽 이름을 가리키면 친구 장비, **V**를 누르면 팀 전체가 보인다.

다음 장비를 받은 뒤 [조합이 완성된 화면](docs/art-concepts/play/drop-menu-pair.png)에서 어떤 두 장이 만났는지 확인할 수 있다. 카드의 **25%**는 그 장비가 나올 확률이다.

## 누가 누구를 때렸지?

[별 공이 물음표 쪽으로 날아갈 때](docs/art-concepts/play/turn-pinball.png)는 왼쪽에 있는 친구가 행동하는 중이다. [공이 닿는 순간](docs/art-concepts/play/turn-pinball-land.png) 그 자리에 대상과 숫자가 뜬다. 타이밍에 맞춰 누를 키는 없다.

용수철이 감기면 공격할 직원이 몸을 낮춘다. 합동기는 [보리가 웅크리고 건우가 뒤따르는 장면](docs/art-concepts/play/turn-spring-duet.png)처럼 둘이 한 박자 차이로 준비한다. 합동기 전용음이 날 때는 장전음이 쉬고, 연출을 줄이거나 끄면 이 준비 동작을 건너뛴다.

건우가 시후를 때리면 시후는 밀려나고 [건우는 식은땀을 흘린다](docs/art-concepts/play/turn-misfire.png). 보리의 팝콘과 해나의 음표를 따라가면 누가 맞았는지 보인다. [보스의 마지막 한 방](docs/art-concepts/play/turn-finisher-dj.png)과 [해나의 결정타](docs/art-concepts/play/turn-finisher-haena.png)는 소리와 반동이 다르다. [감전](docs/art-concepts/play/turn-kit-zap.png)과 [서리](docs/art-concepts/play/turn-kit-frost.png)처럼 장비가 발동하면 16계열마다 다른 흔적과 타격음이 난다.

**전투 중 F2**로 [우리 팀 행동과 사건이 뽑힐 확률](docs/art-concepts/play/chance-quick.png)을 확인한다. 원정에서는 [직원증의 다음 패와 원래 스킬](docs/art-concepts/play/gear-transform.png)와 [추가타를 일으킨 부품](docs/art-concepts/play/turn-part-skill.png)을 구분해 볼 수 있다. [첫 보스의 반쪽 복권](docs/fortune-expedition.md#반쪽-복권)은 동료의 첫 특성과 내 무기를 함께 쓴다.

흔들림만 끄고 싶으면 **F1 → 전투 카메라 → 고정**을 누른다. [타격 이펙트가 켜진 상태](docs/art-concepts/play/setting-turns.png)에서도 [카메라는 움직이지 않는다](docs/art-concepts/play/turn-camera-hit.png). **T**를 누르면 첫 세 번의 선택 안내가 다시 나온다.

**친구가 구버전이라면 함께 업데이트하자.** 0.31.0 이하에서는 열쇠와 완장, 주변 피해 표시가 한꺼번에 뜰 때 해당 플레이어의 전투 화면이 멈출 수 있다. 방장과 참가자 모두 0.32.0 이상으로 맞추면 이 문제가 해결된다.

<details>
<summary>먼저 보고 싶은 장면과 연습할 구역 찾기</summary>

| 하고 싶은 일 | 첫 화면에서 시작 |
|---|---|
| 적이 남았는데 왜 이겼어? | **원정 → 노선표**에서 [끝난 길이나 보스](docs/fortune-expedition.md#경기별-마지막-한-방)를 누른다. `[`와 `]`로 경기마다 누가 무엇을 했는지 넘겨 본다. |
| 누가 막차를 치료했어? | **N → 원정 결산 → 1~4**로 [직원별 활약과 사고](docs/fortune-expedition.md#직원별-명장면)를 비교한다. **Q / E**로 항목을 바꾸고 **P**로 [두 컷 사진](docs/art-concepts/play/night-peak-print.png)을 저장한다. |
| 팔찌 하나로 주말 출근 | **F2 → P → 같은 팔찌**에서 [선물 리본](docs/fortune-ribbons.md)을 풀어 보자. 같은 친구가 보낸 팔찌로 유급 휴가와 주말 출근이 각각 0.01%로 갈린다. |
| 동전이 서면 누가 맞을까 | **F2 → L → 특별 주문**에서 [동전 세우기](docs/fortune-expedition.md#비밀-메뉴)를 양쪽으로 돌려 보자. 적 피해 16과 우리 팀 피해 16은 각각 발동당 1/128이다. |
| 분명 맞았는데 왜 체력이 늘었지? | 다음 카드를 고를 때 **[한 타씩](docs/fortune-turns.md#지난-턴을-한-타씩)**을 누른다. [먼저 받은 회복 3과 피해 2](docs/art-concepts/play/turn-photo-net.png)를 확인하고 `[` 또는 `]`로 옆 장면을 본다. |
| 다음에 누가 뭘 쓸까 | 원정에서 카드를 고를 때 화면 아래 **친구 초상화**에 마우스를 올리면 [손패와 확률](docs/fortune-turns.md#다음-손패)이 보인다. 내 패는 **왼쪽 Shift**를 누르고 있어도 보인다. |
| 보스까지 단골이라니 | **F2 → D → 교환과 대박**. [2+1 사은품](docs/fortune-expedition.md#21-사은품)을 연 보리가 [보스를 쓰러뜨리거나](docs/art-concepts/play/night-bonus-sellout.png) [전액 환불해 준다](docs/art-concepts/play/night-bonus-refund.png). 각각 개봉당 0.001%다. |
| 친구가 도와주러 왔다가 팀을 전멸시켰다 | **F2 → X → 무기 난입과 대형 사고 → 자비 부담**을 연다. [수습반 64조합](docs/fortune-expedition.md#수습반)의 다섯 결과는 [부품 도감](docs/fortune-guide.html)에서도 비교할 수 있다. |
| 왜 아까 만난 보스가 또 나와? | **F2 → Q**의 [보스 키링 32편](docs/fortune-expedition.md#보스-키링)에서 확인한다. 원정에서는 할증을 낸 직원의 첫 특성과 지난 보스전 결과가 영향을 준다. |
| 회복해 줬더니 운석을 던졌다 | **F2 → /**에서 **#925**를 검색한다. **#924**에서 달을 잡는 장면과 비교한다. [야간 피구](docs/fortune-expedition.md#야간-피구)에서 두 결말은 각각 천만 분의 1이다. |
| 보스가 반품된다고? | **F2 → F**에서 [수리 시연 344편](docs/art-concepts/play/repair-films.png)을 연다. #1155는 무상 교체, #1156은 보스 반품, #1157은 전원 반품이다. |
| 퇴근 슛이 궁금해 | **F2 → E**로 80편을 연다. #1068은 신발, #1069는 주인이 날아간다. |
| 오늘은 뭐가 터질까 | **F2 → R**로 1,413편 중 한 편을 뽑는다. 끝나면 **N**으로 한 편 더, **Space**로 같은 장면을 다시 본다. |
| 누가 사고를 쳤더라 | **N → 근무 수첩 → 8 사고첩**에서 내 기록과 동료 기록을 펼친다. [사고첩 607칸과 사원증 칭호 84종](docs/fortune-expedition.md#사고첩)을 모은다. **N**으로 이번 원정의 새 발견을 넘긴다. 탈·리본·콤비·사은품·수습반·리필·키링·피구·슛·수리에서 **C → S**로 [한 컷](docs/art-concepts/play/night-keepsake-ribbon.png)을 저장한다. |
| 내 치료비가 적한테 갔다 | **F2 → K → 셀프 펀치 → 옆집 위로금**. [직업병](docs/fortune-habits.md)이 256분의 1로 폭주한다. |
| 다 같이 한쪽을 찍었는데 | **F2 → U → 사진사 고양이 → 단체 사진**. 누가 카메라를 돌렸는지 결산과 F5에서 확인한다. |
| 문병을 왔는데 대포를 들고 왔다 | **F2 → J → 교환 · 대형 사고**. [즉석 콤비](docs/fortune-expedition.md#즉석-콤비) 16종에서 같은 〈수상한 문병〉이 짝꿍 회복과 본인 자폭으로 갈리는 두 판을 본다. |
| 남의 차례에 끼어들어 나를 때리기 | **F2 → V → 친구 새치기**. [환승 6종](docs/fortune-expedition.md#막차-환승)에서 두 장 동승과 10만 분의 1짜리 하차도 본다. |
| 약값이랑 배송비가 같아서 취소 | **F2 → T → 구호반 무기 → 약국 배달 → 거꾸로**. 개조 16종이 만드는 40가지 장면 중 하나다. |
| 폭탄인 줄 알았는데 | **F2 → F4 → 진짜 생일**을 고른다. [둘째 길](docs/fortune-bands.md)에서 체력 61인 팀이 케이크 하나로 살아난다. |
| 전 직원 유급 병가 | **F2 → Y → 유급 병가**에서 ‘진료 완료’와 ‘오진’을 번갈아 본다. 정규 원정에서는 한 턴에 10억 분의 1로 뽑힌다. |
| 보스 여섯 명과 근로계약서 쓰기 | **N → Y**로 [약관 체험](docs/fortune-clauses.md)을 켠다. 보스마다 첫 턴에 남은 약관 중 하나를 뽑는다. 체험은 수첩과 보상에서 제외된다. |
| “기사님 멈춰요!” “무인인데?” | **F2 → H → 6 퇴근길 → 무인 셔틀 1길**에서 셔틀을 부른다. [긴급 출동](docs/fortune-traffic.md) 30대가 구역별로 다른 사고를 낸다. |
| 인계품 오배송 | **F2 → F10 → 5 마지막 공연 → 터질 풍선**에서 시후의 짐을 건우가 대신 맞는다. [25개 인계품](docs/fortune-carry.md)은 다음 구역에서 다른 직원이 연다. |
| 경품 대포의 두 결말 | **F2 → F9 → 경품 대포**에서 보리와 시후를 번갈아 고른다. 정규 원정에서는 한 턴에 1억 분의 1이다. |
| 열두 번 방송 사고 내기 | **N → F9**로 [특집 방송](docs/fortune-broadcast.md)을 켠다. 첫 길과 보스전 첫 턴에 하나씩 나온다. 온라인에선 방장이 바꾼다. 특집은 수첩과 보상에서 제외된다. |
| 신발을 던졌다가 돌려받기 | **F2 → F8 → 발사반 → 04 반품화**. 시후가 건우를 때린 뒤 [자기 신발에 맞는다](docs/art-concepts/play/gear-return.png). |
| 친구를 막차 문에 끼우기 | **F2 → F7 → 막차 돌진 → 문에 끼임**. 시연이 끝나면 **F5**에서 [시후의 반응](docs/fortune-guide/strips/21.jpg)을 본다. |
| 친구를 보스로 만들기 | **F2 → G → 199-D 보스 대역**. 천만 분의 일로 이런 일이 생긴다. [금박 표 네 장의 규칙](docs/fortune-turns.md#199번의-금박-표)을 확인할 수 있다. |
| 내 사원증 만들기 | **막차 원정 → 근무 수첩 → 7 도장판 → 사원증**에서 칭호와 인물을 골라 **P**로 저장한다. |
| 아주 드문 사건 체험 | **F2 → B**에서 200-K 칼퇴 승인, 200-L 단체 해고를 고른다. 한 턴에 각각 10만 분의 1이다. |
| 큰소리쳤다가 사고 친 장면 보기 | 카드에 적힌 한마디를 고른다. 사고가 나면 다음 선택 때나 결산에서 **F5**를 누른다. R로 결말을 바꾸고 P로 세 컷을 저장한다. |
| 친구가 5분 뒤에 나가야 한다 | **첫 화면 → F4**에서 [인원별 승률과 시간](docs/fortune-play.md#오늘-몇-분-할까)을 비교한다. 4인 보통은 입력 대기를 빼면 빠른 한 판 평균 2분 7초, 정규 원정 평균 17분 11초다. 온라인은 방장이 난이도를 고른다. |
| 어떻게 이걸 졌지? | **결산 → 노선표 → 마침표**로 [예상 승률이 가장 높았던 패배](docs/art-concepts/play/night-forecast-upset.png)를 펼친다. 쉼표로 이기기 가장 어려웠던 승리도 본다. |
| 체력 1에서 살아나는 순간 보기 | **F2 → 005 체력 압류**. 한 장을 골라 끝까지 본다. Space로 같은 턴을 다시 보거나 Esc로 12가지 사건과 30곳의 장치를 골라 본다. |
| 친구가 0.48%짜리 스킬을 뽑았다 | **N → 원정 → 두 번째 보스전**. [건우의 구명튜브](docs/art-concepts/play/night-rare-pull.png)에 왜 별이 붙었는지는 [직원증의 당첨 확률](docs/fortune-expedition.md#이걸-뽑을-확률은)에서 확인한다. |
| 잘못 때려서 이기기 | **N → 일반전 연습 → A → 오발 대행진**. 해나가 [적 체력을 4 채워서 길을 열었다](docs/art-concepts/play/night-parade-mistake.png). [첫길 퍼레이드 여섯 종](docs/fortune-expedition.md#첫길-퍼레이드) |
| 다트 7에서 6 + 4가 4가 되는 이유 | **N → 일반전 연습 → B → 다트 7**. 7점을 넘기면 남은 만큼 되돌아온다. [둘째 길 놀이 부스 다섯 곳](docs/fortune-expedition.md#둘째-길의-놀이-부스) |
| 황금 종을 기다리지 않고 만나기 | **N → 일반전 연습 → D → 황금 종**. 실전에서는 셋째 길에 도착할 때 1% 확률로 뜬다. [샛길 다섯 곳](docs/fortune-expedition.md#셋째-길의-샛길) |
| 좋아하는 구역부터 둘러보기 | **N → 일반전 연습 → 구역 고르기 → 이 구역 일반전 연습**. 모든 구역이 처음부터 열린다. 첫길에서 R로 다시 뽑고 Space로 출발한다. |
| 완성 빌드로 보스 한 명 상대하기 | **막차 원정 → 보스 연습**. 직원 선택 뒤 Enter로 뽑고 R로 다시 뽑는다. Space로 시작한다. |
| 동료 셋과 퇴근하기 | **막차 원정 → 혼자 원정**. 30구역 중 여섯 곳을 지나 막차에 오른다. |
| 각자 집에서 같이 하기 | **막차 원정 → 친구랑 출발하기**. 한 명이 원정 방을 만들고 12자리 코드를 보낸다. 친구들은 같은 버전에서 Ctrl+V → Enter로 접속한다. 전원 준비가 끝나면 출발한다. |
| 짧게 경품 한 장 따기 | **1**로 혼자, **2**로 친구와 빠른 한판을 시작한다. 기존 세 경기와 [영수증, 빙고, 명장면 보관함](docs/fortune-play.md)을 이용한다. |

</details>

## 005번은 제발

정규 원정 매 턴 **대박 2% · 쪽박 2% · 기묘 2% · 장치 20% · 검은 표 0.5% · 금박 표 0.00004% · 방송 사고 0.000006% · 약관 0.0000006% · 손님 3% · 탈 대타 3% · 보통 67.4999534%**. 빠른 한판에는 손님, 탈, 방송과 약관이 없고 보통은 73.49996%다. 005번이 뜨면 남은 팀 체력은 1, 합동기는 0이다. 그래도 첫 동작이 회복이면 살 수 있다. 009번이면 우리 팀과 적의 남은 체력 비율이 바뀐다. [사건 12종은 하나당 0.5%](docs/fortune-turns.md)다. 경기 전 **P**로 승률을, 경기 중 **F2**로 추첨표와 실제로 뽑힌 사건을 본다.

[실제 판정으로 만든 세 컷 블랙박스](docs/art-concepts/play/turns-medic.png) · [핀볼 지하실에서 친구를 기다리는 화면](docs/art-concepts/play/turns-pick.png)

## 셋을 잡았는데 왜 또 나와?

![폐쇄 실험실의 빈자리로 뛰어드는 새 적](docs/art-concepts/play/streets-rush.png)

세 자리에 여섯 마리가 줄을 섰다면 **연속 난입**이다. **열쇠 사냥**에서는 네 마리 중 열쇠를 든 둘이 쓰러지자마자 길이 열린다. [일반전 다섯 종류](docs/fortune-expedition.md#세-길을-지나서)마다 승리 조건과 배치가 다르다. 몬스터는 각자 체력과 고유기가 있다. 두 배나 합동기가 적에게 피해를 주면 다른 적도 함께 맞는다.

장치가 움직이면 전투 규칙도 달라진다. 수상 경주장에선 보트가 한쪽의 남은 체력을 깎고 유령의 집에선 등불이 회복 방향을 정한다. 한 판에 30구역 중 여섯 곳을 지나간다. 세 길 끝에는 [구역 보스 전용 경기장](docs/art-concepts/play/expedition-arena.png)이 있다. 보통 난이도에서 인원별 10만 판씩 입력 대기 없이 진행한 모의 원정은 [평균 12분 8초(2인), 14분 42초(3인), 17분 11초(4인·혼자)](docs/fortune-expedition.md#한-판은-얼마나-걸릴까)다.

## 오늘 뽑은 12칸

![순환열차를 앞두고 네 명의 장비와 승률을 보여 주는 보스 연습](docs/art-concepts/play/expedition-trial.png)

[**탈 대타**](docs/fortune-masks.md)에서는 보스 탈 30개 중 하나를 쓴 첫 직원이 탈 기술을 빌린다. 앞뒤를 바꿔 쓰면 다음 직원이 맞거나 적이 회복한다. **원정 O**로 확률을 확인하고 **홈 F2 → O**에서 150가지 결말을 한 턴씩 재생한다.

[**원정 중 U를 누르면**](docs/fortune-visitors.md) 감튀 갈매기부터 막차 아귀까지 여섯 손님의 결말 24개를 볼 수 있다. 각 손님은 턴마다 0.5% 확률로 온다. 막차 아귀가 ‘종점입니다’를 외치면 직원마다 동전을 던져 적이나 자신에게 피해 80을 준다. 이 결말은 매 턴 2만 분의 1이다.

**무기와 스킬이 안 맞으면** [테이프 개조](docs/fortune-expedition.md#테이프-개조)가 붙는다. 예를 들어 ‘약국 배달’은 6.25%로 한 롤을 다 쓴다. 친구를 때리는 −4에 회복 +12가 붙어 오히려 8을 살릴 수도 있다.

첫 경기에는 각자 기질, 무기와 스킬을 하나씩 뽑는다. 기질이나 무기 계열이 친구와 겹치면 [딱 한 번 더 추첨한다](docs/fortune-expedition.md#첫-무기에서-마지막-선물까지). 첫 스킬까지 똑같으면 같은 계열 안에서 한 번 더 뽑는다. 퇴근할 때쯤이면 스킬 둘, 특성 셋, 장비 세 부위, 궁극기와 [친구가 대신 뽑은 유물](docs/art-concepts/play/expedition-parcels.png)까지 채워진다. 무기에 따라 같은 스킬이 다른 기술로 변하고, 옷을 두세 부위 맞춰 입으면 세트 효과가 열린다.

- **H**를 누르면 이번 구역의 세 길에 어떤 탈것이 왔고 예고와 실제 타격이 어떻게 달랐는지 본다.
- **F10**으로 이전 구역에서 넘어온 짐의 주소, 네 가지 확률과 실제 결과를 본다. 결산에서도 열 수 있다.
- **F9**에서 이번 구간의 [남은 방송](docs/art-concepts/play/signal-last.png)을 본다. 수첩에서는 정규 원정에서 목격한 방송을 본다.
- **F8**에서 [2+1 사은품 영수증](docs/art-concepts/play/night-bonus-history.png)과 [짝짝이 장비](docs/fortune-expedition.md#짝짝이-장비)를 본다. 장비 세 부위가 모두 다른 계열이면 표적 × 효과 × 신발로 64가지 추가타가 생긴다. 도장판에는 직접 쓴 조합과 동료가 쓴 조합이 각각 남는다.
- **F7**에서 [돌발 탑승](docs/fortune-expedition.md#돌발-탑승)을 본다. 첫 적이 퇴장한 뒤 보통 표로 움직이는 직원 한 명이 실제로 기구에 탄다. 부서와 장비 단계에 따라 위력이 바뀐다.
- **F6**에서 [부업과 합작기](docs/fortune-expedition.md#부업-도장과-합작기)를 본다. 일반전에서 동료를 때려 부업 도장을 받았다면 보스전의 합작기가 한 번 늘어난다. 주력과 보조가 16가지 조합을 만들고 무기 변형과 세트가 합작기를 키운다.
- **[직원증](docs/art-concepts/play/expedition-chances.png)**에서 다음 부품, 스킬 변형과 세트 확률을 본다. 경기 전에는 우리 팀의 행동 확률과 이번 경기 예상 승률이 함께 나온다.
- **[근무 수첩](docs/fortune-expedition.md#내일도-남는-것)**에는 부품 224종, 전투 120곳의 기록, 명찰 16개, 엽서 12장과 선물 사진이 남는다. 보스에게 져도 근무 한 칸을 받는다.
- **막차원정-도감.html**을 열면 인터넷 없이 빌드를 비교하고 부품을 검색할 수 있다. 원정 지도에서 구역을 고르면 전투 화면과 고유기, 직접 뽑아 볼 수 있는 턴 추첨표가 나온다. 소스에서는 [직원증 도감](docs/fortune-guide.html)을 브라우저로 연다.

[구간별 보상과 16계열의 조합표](docs/fortune-expedition.md) · [빠른 한판의 합동기 5초 보기](docs/preview/Sillyeok-PC-0.15.0-Duet.gif) · [폐장조 원화](docs/art-concepts/closing-crew-prompts.md)

</details>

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
