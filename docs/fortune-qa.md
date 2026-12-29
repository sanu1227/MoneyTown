# 실력겜 플레이 점검

## 어디서 막혔나

0.92의 Windows 화면과 입력 코드를 처음 플레이, 친구와 합류, 전투와 결과 세 관점에서 따로 살폈다. 첫 회차는 글을 다 읽지 않고 무엇을 누를지, 두 번째는 키보드로 잘못 누르거나 도중에 끊겼을 때 돌아갈 수 있는지 확인했다. 실제 신규 이용자 대상 조사는 아직 하지 않았다.

| 우선순위 | 장면 | 발견한 문제 | 통과 기준 |
| --- | --- | --- | --- |
| 1 | 첫 화면 | ‘막차 원정’은 진행 방식이고 ‘혼자 빠른 한판’은 인원과 길이를 함께 뜻한다. 친구와 원정을 할 때 어디로 들어갈지 애매하다. | 처음과 두 번째 실행 모두 솔로 플레이와 멀티 플레이가 같은 자리에 있다. 두 경로에서 모두 일반전과 모험에 접근할 수 있다. |
| 1 | 난이도 | 여섯 장의 표에 예상 승률과 소요 시간이 먼저 보인다. 다시 할 때도 같은 난이도를 쓰게 된다. | 한 경기당 한 번 뽑는다. 한 방의 모든 참가자와 재접속한 사람에게 같은 결과가 보인다. 다시 플레이하면 새로 뽑는다. |
| 1 | 참가 실패 | 실패 뒤 다시 Enter를 누르면 방을 만들 수 있다. 잘못 붙여 넣은 주소 대신 기존 주소가 제출되기도 한다. | 참가로 돌아오며 실패한 입력은 제출되지 않는다. 마지막 한글이 확정되기 전에는 전송하지 않는다. |
| 1 | 준비 | 다른 사람이 방 설정을 바꾼 프레임에 준비하면 아직 화면에서 못 본 규칙에 동의할 수 있다. | 새 조건이 표시된 뒤 다시 준비한다. 기록이나 보상이 남지 않는 모드는 참가자에게도 알린다. |
| 2 | 캐릭터 선택 | 이름과 직업, 직원증 장식과 안내가 한꺼번에 강조된다. | 인물과 이름, 선택 상태, 시작 버튼 순으로 읽힌다. |
| 2 | 시작과 전투 | 첫 상대를 만나기 전부터 예상 확률이 나오고, 같은 안내가 카드와 하단에 반복된다. | 지금 할 행동과 실제 체력이 먼저 보인다. 입력 마감은 필요한 순간에 남긴다. |
| 2 | 결과 | 23승을 해도 마지막 보스에게 지면 실패한다. 추정치가 이번 판의 결과와 섞인다. | 승패의 이유와 실제 기록이 보인다. 재시작, 대기실 복귀, 방 나가기가 구별된다. |
| 2 | 두 번째 실행 | 오프닝만 본 뒤 종료하면 첫 전투 안내도 사라질 수 있다. | 오프닝 시청과 도움말 설정은 서로 독립이다. |
| 3 | 글과 장식 | 버튼마다 표어, 농담, 숫자, 화살표가 붙어 어떤 것이 중요한지 구별하기 어렵다. | 기능은 익숙한 이름 하나로 쓴다. 캐릭터 대사와 놀이공원 그림은 살린다. |

## 참고한 게임과 적용 기준

- [마인크래프트](https://www.minecraft.net/ko-kr/article/how-play-minecraft-server)의 멀티플레이어 진입과 [Among Us](https://www.innersloth.com/a-match-made-in-update-16-0-0-emergency-meeting-40/)의 방 생성·코드 참가를 비교했다. 첫 선택은 누구와 할지로 좁힌다. 방을 만드는 사람만 규칙을 정한다.
- [마리오 카트 8 디럭스](https://en-americas-support.nintendo.com/app/answers/detail/a_id/29175/p/988/c/950)와 [Overcooked! All You Can Eat](https://support.team17.com/en/articles/319375-overcooked-all-you-can-eat-inviting-your-friends-on-nintendo-switch)의 친구 초대 절차를 살폈다. [포트나이트](https://www.fortnite.com/news/load-into-the-lobby-in-fortnite-game-mode-select-screen-removed?lang=ko)처럼 중간에 선택 화면을 하나 더 띄우지 않고 다음 화면에서 모드를 바꿀 수 있게 한다.
- [하스스톤 태그 전장](https://hearthstone.blizzard.com/ko-kr/news/24077473)의 공유 생명력과 동료 전장 확인, [발라트로](https://www.playbalatro.com/faq)의 진행 중 정보와 컬렉션 구분을 참고했다. 팀 체력은 항상, 동료 장비와 지난 턴은 요청할 때 보여 준다.
- [리그 오브 레전드의 가독성 원칙](https://www.leagueoflegends.com/ko-kr/news/dev/clarity-in-league/)을 참고해 버튼 장식과 설명을 줄인다. 타격 순간은 기존 연출을 유지한다.
- [The Sims 4](https://www.ea.com/ko/games/the-sims/the-sims-4/news/update-10-11-2022)의 안내 설정과 [Xbox의 UI 이동 지침](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/112)을 참고했다. 안내를 끈 사람의 선택을 유지하고, 창을 닫으면 원래 선택한 곳으로 돌아간다.
- [로켓 리그](https://www.rocketleague.com/news/patch-notes-v2-07/)와 [에이펙스 레전드](https://www.ea.com/games/apex-legends/apex-legends/news/breakout-patch-notes)의 재참가 흐름을 비교했다. 같은 구성으로 다시 하는 행동과 캐릭터를 바꾸러 돌아가는 행동을 분리한다.

각 게임의 공식 안내와 개발 글에서 동작을 비교했다. 이 게임에 적용할 문구와 화면 구성은 별도로 정했다.
