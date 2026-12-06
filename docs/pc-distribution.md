# MoneyTown PC 유통 경로 조사

2026-12-07 KST · PC 제작 확정 · 지원 운영체제, 판매처, 가격, 출시 언어 미정

## 어떤 순서로 결정할까

첫 시제품은 Windows를 기준으로 검토한다. 기존 프로젝트에 Windows 빌드 경험이 있어 초기 제작 부담을 줄일 수 있다. 유통처를 정하기 전에 특정 런처 없이 실행되는 빌드 하나로 테스트하는 방안을 권한다.

1. **초기 반응 확인** — 직접 모집한 테스터에게 itch.io 제한 공개 페이지로 배포한다. 검색에 노출되지 않으므로 이 단계에서는 게임의 이해도와 재플레이 의향을 확인한다. 시장 수요를 추정하기는 어렵다.
2. **구매 의향 확인** — 한국어 우선이면 STOVE, 영어권까지 함께 시험하면 Steam을 첫 공개 후보로 둔다. 같은 소개 문구와 플레이 영상으로 어느 지점에서 구매 의사가 생기는지 확인한다. 가격을 공개한 뒤에도 관심이 유지되는지 묻는다.
3. **판매처 확장** — 첫 판매처에서 업데이트와 저장 호환을 안정적으로 관리할 수 있을 때 추가 스토어를 검토한다. 별도 패키징, 업적 연동, 고객 지원 비용을 고려한다.

## 유통처별 비교

| 유통처 | 공식 자료로 확인한 조건 | 이 프로젝트에서의 쓰임 |
| --- | --- | --- |
| itch.io | [페이지 생성과 업로드 무료](https://itch.io/docs/creators/faq). [다운로드 키 또는 비밀번호로 접근 제한](https://itch.io/docs/creators/access-control). 유료 판매 시 [배분율 설정과 결제 비용](https://itch.io/docs/creators/payments)을 구분한다. | 소수 테스트와 직접 판매 모두 가능하다. 제한 공개 시 참여자는 직접 모집해야 한다. |
| STOVE | [한국 출시용 이용등급 등록 및 심사 경로](https://developers.onstove.com/docs/stove-studio/release/age-rating)가 있다. [데모 등록 사례](https://store.onstove.com/ko/games/103642)도 있다. | 한국어판 우선 공개 후보. 입점비와 판매 수수료는 확인하지 못했으므로 계약 전 문의한다. |
| Steam | [제품당 100달러](https://partner.steamgames.com/doc/gettingstarted/appfee). 조정 총매출 1,000달러 이상이면 정산 시 회수한다. [데모](https://partner.steamgames.com/doc/store/application/demos)와 [Playtest](https://partner.steamgames.com/doc/features/playtest)를 지원한다. | 공개 상점 페이지와 플레이테스트를 한곳에서 운영할 때 유리하다. |
| Epic Games Store | [게임당 회수 가능한 제출 비용 100달러](https://store.epicgames.com/distribution/). [제품별 연간 순매출 첫 100만 달러까지 개발사 몫 100%, 초과분 88%](https://store.epicgames.com/distribution/revenue-programs/revenue-share). | 배분 조건이 매력적이다. 실제로 구매자를 확보할 경로를 함께 검토한다. |
| GOG | [DRM 없는 게임 제출 안내](https://lp.gog.com/submit-your-game/en). | 오프라인 독립 실행을 보장할 수 있을 때 입점을 제안한다. 선정은 미정이다. |
| Microsoft Store | [Windows PC 전용 게임은 GDK를 이용해 ID@Xbox 가입 없이 직접 등록 가능](https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-game-publishing). | Windows 지원 확정 후 별도 패키지 제작 부담을 평가한다. |

## 유사 게임에서 확인한 점

STOVE의 [Apes Ticker](https://store.onstove.com/ko/games/102190)는 과거 시장에서 영감을 받은 가상 데이터와 여러 자산군을 내세운다. Steam의 [STONKS-9800](https://store.steampowered.com/app/1539140/)은 1980년대 일본 투자자의 생활과 레트로 분위기를 전면에 둔다. 두 사례는 소재가 같아도 구매자에게 약속하는 경험이 다르다. 상점 등록이나 표시 가격만으로 판매량과 수익성을 판단할 수 없다.

MoneyTown은 “처음 가진 전 재산을 나중에는 한 번의 투자로 번다”는 성장 경험을 첫 소개 문구 후보로 둔다. 주식을 잘 모르는 시뮬레이션 팬과 투자 전략을 좋아하는 이용자에게 각각 보여주고, 어느 쪽이 무엇을 기대하는지 비교한다. 결과에 따라 목표 이용자와 가격대를 좁힌다.
