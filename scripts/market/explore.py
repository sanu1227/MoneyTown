"""Create a local offline searchable copy without review texts or account data."""

import json
import sqlite3

from collect import BASE, DB

with sqlite3.connect(DB.as_uri() + "?mode=ro", uri=True) as db:
    rows = db.execute("""select p.id,name,month,cents,n,case when n>0 then pct end,top_tag,
        demo,korean,claimed_size,trio,(select group_concat(tag,'|') from labels l where l.id=p.id)
        from profiles p left join cases using(id) order by month desc,p.id""").fetchall()
    assert (
        len(rows) == len({r[0] for r in rows}) and sum(bool(r[10]) for r in rows) == 300
    )
payload = json.dumps(rows, ensure_ascii=False, separators=(",", ":")).replace(
    "<", r"\u003c"
)
page = """<!doctype html><html lang="ko"><meta charset="utf-8"><title>Steam 인디게임 표본 검색</title>
<style>
body{margin:4vh auto;padding:0 24px;max-width:1280px;background:#f6f8fb;color:#192943;font:15px/1.6 system-ui}
h1{margin-bottom:4px}small{color:#50617a}input,select,button{border:1px solid #b9c7d8;padding:9px;border-radius:5px;background:white;margin:4px 2px}
button{cursor:pointer}table{border-collapse:collapse;background:white;width:100%;font-size:14px}
th,td{text-align:left;padding:8px;border-bottom:1px solid #e6eaf1}th{background:#233750;color:white}
a{color:#105c9b;text-decoration:none}td:first-child{max-width:360px;overflow-wrap:anywhere}#stats{font-size:18px;font-weight:bold;color:#006754}
</style><h1>Steam 유료 인디게임 검색</h1>
<small>Windows · 2023.12–2026.11 출시 · 2026.12.07 조사 · 성인용 게임 포함 · 제목 클릭 시 Steam 이동</small>
<p><input id="q" placeholder="게임명, 영문 태그, 앱 ID"><input type="month" id="m" aria-label="출시 월">
<select id="y"><option value="">모든 연도</option><option>2023</option><option>2024</option><option>2025</option><option>2026</option></select>
<select id="d"><option value="">데모 전체</option><option value="1">데모 연결</option><option value="0">미연결</option></select>
<select id="t"><option value="">팀 전체</option><option value="1">1인 단서</option><option value="2">2~8인 단서</option></select>
<select id="c"><option value="">전체 작품</option><option value="1">비교 100조</option></select>
<select id="s"><option value="date">최근 출시순</option><option value="max">리뷰 많은 순</option><option value="min">리뷰 적은 순</option></select>
<button id="reset">초기화</button></p>
<div id="stats"></div><small>리뷰는 누적 건수이며 판매량과 다릅니다. 팀 인원은 작품 설명에서 자동 추출했습니다. 가격은 미국 기준입니다. 비교 모드에서는 조별로 정렬합니다.</small>
<p><button id="prev">이전</button> <span id="num"></span> <button id="next">다음</button></p>
<table><thead><tr><th>작품</th><th>출시</th><th>가격</th><th>리뷰</th><th>긍정</th><th>첫 태그</th><th>데모</th><th>한국어</th><th>인원 단서</th><th>조</th></tr></thead><tbody id="out"></tbody></table>
<script>
const data=DATASET, el=id=>document.getElementById(id), v=id=>el(id).value;
let subset=[],page=0;
function render(){
 el('out').replaceChildren();
 for(const r of subset.slice(page*60,page*60+60)){
 let tr=el('out').insertRow(),a=document.createElement('a');
 a.textContent=r[1];a.href='https://store.steampowered.com/app/'+r[0]+'/';a.target='_blank';a.rel='noopener';
 tr.insertCell().append(a);
 for(let x of [r[2],'$'+(r[3]/100).toFixed(2),r[4],r[5]==null?'—':r[5]+'%',r[6],r[7]?'연결':'—',r[8]?'지원':'—',r[9],r[10]])tr.insertCell().textContent=x??'—';
 }
 el('prev').disabled=!page;el('next').disabled=(page+1)*60>=subset.length;
 el('num').textContent=(subset.length?page+1:0)+' / '+Math.ceil(subset.length/60)
}
function filter(){
 let q=v('q').toLowerCase().trim(),m=v('m')||v('y'),c=v('c'),d=v('d'),t=v('t');
 subset=data.filter(r=>r[2].startsWith(m)&&(!c||r[10])&&(!d||String(r[7])===d)&&
 (!t||(t==='1'?r[9]===1:r[9]>=2))&&(!q||String(r[0])===q||(r[1]+'|'+r[11]).toLowerCase().includes(q)));
 let ns=subset.map(r=>r[4]).sort((a,b)=>a-b),n=ns.length;
 el('stats').textContent=n?n.toLocaleString()+'개  ·  리뷰 중앙값 '+(ns[(n-1)>>1]+ns[n>>1])/2+'건  ·  100건 이상 '+(100*ns.filter(x=>x>=100).length/n).toFixed(1)+'%':'검색 결과 없음';
 if(c)subset.sort((a,b)=>a[10]-b[10]||a[4]-b[4]);
 else if(v('s')!=='date')subset.sort((a,b)=>(a[4]-b[4])*(v('s')==='min'?1:-1));
 page=0;render()
}
document.querySelectorAll('input,select').forEach(x=>x.oninput=()=>{if(x.id==='m')el('y').value='';if(x.id==='y')el('m').value='';filter()});
el('reset').onclick=()=>location.reload();el('prev').onclick=()=>{page--;render()};el('next').onclick=()=>{page++;render()};filter()
</script></html>"""
(BASE / "explore.html").write_text(page.replace("DATASET", payload), encoding="utf8")
print(len(rows), "games")
