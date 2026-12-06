# MoneyTown PC 유통 경로 조사

2026-12-07 KST · 첫 공개는 스토브 PC 데모로 확정 · 정식판 판매처와 가격 미정

## 1차 목표 — 스토브 데모 공개

아래는 프로젝트의 준비 목록이다. 스토브 스튜디오에서 실제 상품에 적용되는 요건은 제출 전에 다시 확인한다.

- [ ] 목표 이용자와 한 문장 소개를 정하고 [핵심 재미](reboot-concept.md)를 체험할 데모의 시작과 끝을 정한다.
- [ ] PC에서 첫 투자, 결과 확인, 재투자까지 이어지는 빌드를 만들고 처음 접하는 사람의 플레이를 관찰한다.
- [ ] 스토브 스튜디오에서 Demo 상품을 준비한다. [공식 가격 안내](https://developers.onstove.com/docs/stove-studio/release/product/pricing)에 따라 Demo 가격은 자동으로 무료가 된다. 지원 환경, 소개문, 실제 화면과 피드백 경로를 준비한다.
- [ ] 공개 국가와 Demo 유형에 적용되는 이용등급 및 검수 절차를 확인하고 필요한 절차를 마친다.
- [ ] 공개 후 일반 이용자 환경에서 상점 접근, 다운로드, 설치, 실행과 재투자까지 확인하고 상점 주소와 검증한 버전을 기록한다.

Windows 우선 검증은 기존 빌드 경험을 활용하는 제안이다. 다른 스토어 가입이나 사전 공개는 이번 목표의 선행 조건이 아니다.

## 유통처별 비교

| 유통처 | 공식 자료로 확인한 조건 | 이 프로젝트에서의 쓰임 |
| --- | --- | --- |
| itch.io | [페이지 생성과 업로드 무료](https://itch.io/docs/creators/faq). [다운로드 키 또는 비밀번호로 접근 제한](https://itch.io/docs/creators/access-control). 유료 판매 시 [배분율 설정과 결제 비용](https://itch.io/docs/creators/payments)을 구분한다. | 소수 테스트와 직접 판매 모두 가능하다. 제한 공개 시 참여자는 직접 모집해야 한다. |
| STOVE | [한국 출시용 이용등급 등록 및 심사 경로](https://developers.onstove.com/docs/stove-studio/release/age-rating)가 있다. [데모 등록 사례](https://store.onstove.com/ko/games/103642)도 있다. | [스토브인디 안내](https://stibee.com/api/v1.0/emails/share/7obpBKDXUMxtqfCTGixUTd1PyUjDuPM)에 따르면 데모와 정식 게임 모두 등록비가 없다. 유료 판매 수수료는 별도 확인한다. |
| Steam | [제품당 100달러](https://partner.steamgames.com/doc/gettingstarted/appfee). 조정 총매출 1,000달러 이상이면 정산 시 회수한다. [데모](https://partner.steamgames.com/doc/store/application/demos)와 [Playtest](https://partner.steamgames.com/doc/features/playtest)를 지원한다. | 공개 상점 페이지와 플레이테스트를 한곳에서 운영할 때 유리하다. |
| Epic Games Store | [게임당 회수 가능한 제출 비용 100달러](https://store.epicgames.com/distribution/). [제품별 연간 순매출 첫 100만 달러까지 개발사 몫 100%, 초과분 88%](https://store.epicgames.com/distribution/revenue-programs/revenue-share). | 배분 조건이 매력적이다. 실제로 구매자를 확보할 경로를 함께 검토한다. |
| GOG | [DRM 없는 게임 제출 안내](https://lp.gog.com/submit-your-game/en). | 오프라인 독립 실행을 보장할 수 있을 때 입점을 제안한다. 선정은 미정이다. |
| Microsoft Store | [Windows PC 전용 게임은 GDK를 이용해 ID@Xbox 가입 없이 직접 등록 가능](https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-game-publishing). | Windows 지원 확정 후 별도 패키지 제작 부담을 평가한다. |

## 유사 게임에서 확인한 점

STOVE의 [Apes Ticker](https://store.onstove.com/ko/games/102190)는 과거 시장에서 영감을 받은 가상 데이터와 여러 자산군을 내세운다. Steam의 [STONKS-9800](https://store.steampowered.com/app/1539140/)은 1980년대 일본 투자자의 생활과 레트로 분위기를 전면에 둔다. 두 사례는 소재가 같아도 구매자에게 약속하는 경험이 다르다. 상점 등록이나 표시 가격만으로 판매량과 수익성을 판단할 수 없다.

MoneyTown은 “처음 가진 전 재산을 나중에는 한 번의 투자로 번다”는 성장 경험을 첫 소개 문구 후보로 둔다. 주식을 잘 모르는 시뮬레이션 팬과 투자 전략을 좋아하는 이용자에게 각각 보여주고, 어느 쪽이 무엇을 기대하는지 비교한다. 결과에 따라 목표 이용자와 가격대를 좁힌다.
