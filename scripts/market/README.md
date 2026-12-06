# Steam 시장조사 DB

저장소 루트에서 Python 3.11 이상 표준 라이브러리로 실행한다. 인터넷 연결과 원본 JSON 약 1GB, DB 및 임시 캐시 공간이 필요하다.

```powershell
py -3.13 -X utf8 scripts/market/collect.py --catalog --per-month 40
py -3.13 -X utf8 scripts/market/store.py
py -3.13 -X utf8 scripts/market/teams.py
py -3.13 -X utf8 scripts/market/analyze.py
py -3.13 -X utf8 scripts/market/report.py
py -3.13 -X utf8 scripts/market/explore.py
```

- [결과와 해석](../../docs/steam-market-analysis.md). build/market/explore.html을 브라우저로 열면 로컬에서 검색한다. Steam 링크에는 인터넷 연결이 필요하다. 성인용 작품도 포함된다.
- build/market/steam.sqlite와 리뷰 본문, 인용 문맥, API 캐시는 로컬에만 둔다. build 폴더 정리 전에 데이터를 보존하려면 폴더를 백업한다.
- catalog는 고정 SHA-256을 확인한다. 앱 ID의 해시로 월별 순위를 정하며 분석기는 매월 40위까지 쓴다. API는 캐시를 재사용한다. 누락 시 같은 명령으로 재시도한다. 실패한 앱은 리뷰 0건으로 바꾸지 않는다. 새 시점으로 조사하려면 기존 폴더를 보관한 뒤 빈 build/market에서 시작한다. 실시간 가격, 태그, 데모, 리뷰 수는 달라질 수 있다.
- 두 수집기는 순서대로 실행한다. 수집 시각은 storefront와 samples의 utc에 기록된다. 갱신 중에는 다른 DB 조회를 종료한다.

## SQLite 조회

games는 원본 목록, cohort는 월별 순위, storefront는 상점 응답, profiles는 최종 대상이다. cents는 미국 달러 센트, n은 누적 리뷰 수, pct는 긍정률이다. n이 0이면 긍정률을 해석하지 않는다. reviews의 minutes는 리뷰 시점까지 플레이한 분이다. first90의 lo와 hi는 첫 90일에 작성된 리뷰 수의 관측 하한과 상한이다.

```sql
-- 같은 조건의 작품 3개씩 열람
select trio,name,month,top_tag,cents,n,demo,korean,claimed_size
from profiles join cases using(id) order by trio,n;

-- 태그, 가격, 연도를 지정해 비교
select name,n,cents,demo,claimed_size
from profiles join labels using(id)
where tag='Puzzle' and cents between 500 and 999 and month like '2025-%'
order by n desc;

-- 개발 인원 단서 원문 확인
select name,p.claimed_size,context from profiles p join team_evidence using(id)
where p.claimed_size is not null order by draw limit 30;
```
