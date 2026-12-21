'use strict';

// Mirrors the in-game boot colours, heel tags and identifying accessories.
function bootSeal(id) {
  const {shoe,dept}=kickAt(id);
  const ink='#17162f',sun='#ffda35',paper='#fff6dc';
  const fill=['#ff2547','#3b87ea','#96c2c8',paper,'#2ddbbb','#465181',sun,'#ff8941',
    '#f45f9a','#4d407c','#bc67ff','#4d81f4','#c2f4ff','#7add1a','#ff80bf','#334858'][shoe];
  const path=(d,c='none',w=2.5,s=ink)=>`<path d="${d}" fill="${c}" stroke="${s}" stroke-width="${w}"/>`;
  const disk=(x,y,r,c=paper,w=2)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" stroke="${ink}" stroke-width="${w}"/>`;
  const patch=[
    path('M22 10 5 3 9 12 4 11 8 18 22 17Z',sun),
    disk(12,10,9,'#60ffdf')+path('M7 10h10M12 5v10'),
    path('M12 0 15 7 23 8 17 14 19 22 12 18 4 22 7 14 1 8 9 7Z','#ff9feb',2),
    path('M3 3h19v15H3ZM4 5l8 6 8-6','#ff9348')
  ][dept];
  const dark='#3b315e', blue='#2171db', rose='#ff4059', aqua='#49ecd6';
  const marks=[
    path('M57 30 62 13')+path('M63 3 66 9 74 10 68 16 69 22 63 19 56 23 57 16 52 12 59 10Z',sun),
    path('M34 23 42 9')+disk(41,9,5,sun)+disk(49,6,5,sun)+disk(23,34,7,sun)+path('M23 29v6l4 3'),
    path('M10 52h12v5H10ZM43 52h15v5H43Z',sun)+disk(21,34,7,rose),
    path('M18 33h11m-6-6v12','none',4,rose),
    path('M14 52v5m10-5v5m10-5v5m10-5v5m10-5v5','none',4)+disk(22,35,7,aqua),
    path('M15 29l17 7M13 35l17 6','none',3,aqua),
    path('M29 20 14 33h9l-4 9 13-13h-9Z',ink,1),
    path('M35 35V24h15v11Zm0-6h15',aqua)+disk(37,36,2,sun)+disk(49,36,2,sun),
    path('M26 29 14 34 24 40m-9-6h18','none',3,sun),
    disk(35,24,6,rose)+disk(47,24,6,rose)+disk(41,27,4,sun)+path('M13 52h14v4H13ZM51 52h12v4H51Z',sun),
    [aqua,sun,aqua,sun].map((c,i)=>disk(18+7*i,34+i%2*3,4,c)).join(''),
    path('M16 32 52 16','none',5,blue)+disk(52,16,7,'#7cc4fb')+path('M49 19l6-6','none',2,paper),
    path('M17 52v6m38-6v6M8 59h48l11-4','none',4)+path('M8 59h48l11-4','none',1.5,paper),
    path('M16 52v5m11-4v7m16-7v6m12-7v4','none',4,'#59c116'),
    path('M51 34 57 14')+disk(58,11,9,rose)+disk(56,8,2,paper,0)+disk(28,33,8,'#ffaaef'),
    path('M12 52h46M21 31h10m-5-5v10','none',3,sun)
  ][shoe];
  const high=[1,2,6,12,13,15].includes(shoe);
  const low=shoe===7 || shoe===14;
  const side=high?'M11 17 35 18 41 30':low?'M10 39 26 38 36 28':'M11 23 22 28 34 21 41 30';
  return `<svg class="boot-seal" viewBox="0 -1 78 65" aria-hidden="true" stroke-linejoin="round" stroke-linecap="round">
    ${path(side+' 58 34 Q72 35 70 47 H8Z',fill)}
    ${path('M8 43H70V50L61 53H9Z',shoe===9?dark:paper)}
    ${low?'':path('M32 30l7-6m-1 9 7-6m-1 10 7-6','none',2.5,paper)}
    ${marks}${patch}</svg>`;
}

function bootIndex(matches,family) {
  const {kicks:k,work}=turnTickets;
  let count=0;
  const traits=work.dept.map((_,d)=>catalog.filter(p=>p.type==='특성' && work.group[familyNames.indexOf(p.family)]===d)
    .map(p=>p.name).join(' '));
  const groups=familyNames.map((name,i)=>{
    if(family && name!==family) return '';
    const shoe=kickAt(i*4);
    const buttons=work.dept.map((department,d)=>{
      const b=kickAt(4*i+d);
      const rate=b.weights[0]/1000000+'%';
      if(!matches(name,shoe.name,shoe.power,b.path,b.office,k.service[d],department,traits[d],rate,
          k.names.join(' '),k.distance.join(' '),'퇴근 슛')) return '';
      count++;
      return `<button class="outfit court-tile" data-boot="${b.index}">
        <strong>${bootSeal(b.index)}<span>${department}<b>${b.path}</b></span></strong>
        <small>1 km · ${b.office}</small><span>적 한복판　${rate}</span></button>`;
    }).join('');
    return buttons?`<section class="family"><h2>${shoe.name} <small>${name}　 /　${shoe.power}</small></h2>
      <div class="outfits">${buttons}</div></section>`:'';
  }).join('');
  $('found').textContent=count+'개';
  $('index-hint').textContent='신발은 위력을, 특성 3은 비행 경로를 정해. 신발이나 특성 이름으로 찾은 뒤 한 칸을 눌러 봐.';
  $('results').innerHTML=groups||'<p class="empty">맞는 신발이 없어. 검색어를 줄이거나 계열을 바꿔 봐.</p>';
}

function myBoot() {
  const p=describe(current).parts;
  return kickAt(4*familyNames.indexOf(p[9].family)+turnTickets.work.group[familyNames.indexOf(p[6].family)]);
}

function showBoot(item) {
  const {kicks:k,work}=turnTickets;
  const entries=(list,value,base=0)=>list.map((name,i)=>
    `<option value="${i+base}"${value===i+base?' selected':''}>${name}</option>`).join('');
  const names=familyNames.map((f,i)=>kickAt(4*i).name+' · '+f);
  const jobs=work.dept.map((d,i)=>d+' · '+k.paths[i]);
  const range=n=>Array.from({length:n},(_,i)=>i+1);
  openInfo('퇴근 슛',`
    <div class="gear-line" id="boot-pair"></div>
    <div class="boot-controls drink-controls key-controls">
      <label>신발<select id="boot-model">${entries(names,item.shoe)}</select></label>
      <label>특성 3의 부서<select id="boot-dept">${entries(jobs,item.dept)}</select></label>
      <label>팀 인원<select id="boot-team">${entries(['2인','3인','4인'],4,2)}</select></label>
      <label>신발 주인<select id="boot-who"></select></label>
      <label>현재 턴<select id="boot-turn">${entries(range(20).map(n=>n+'턴'),1,1)}</select></label>
      <label>쓰러진 적<select id="boot-foe">${entries(range(6).map(n=>n+'번 적'),1,1)}</select></label>
    </div>
    <div class="key-limit">
      <label for="boot-power">쓰러진 적이 받은 피해　<output id="boot-value" for="boot-power">4</output></label>
      <input id="boot-power" type="range" min="1" max="40" value="4" step="1">
      <button id="boot-mine" class="outline">내 장비로 보기</button>
    </div>
    <p class="boot-rule" id="boot-rule"></p>
    <div class="film-slip" id="film-slip"></div>
    <div id="boot-odds" aria-live="polite"></div>
    <p class="hint">신발이 벗겨진 뒤의 확률이야. 지구 한 바퀴와 주인 발사는 각각 1억 번 중 한 번꼴이야. 표적 변경, 방어, 회복 한도와 주변 피해를 적용하기 전의 효과를 보여 줘.</p>
    <p class="hint">5·6구간 일반전에서 구간당 한 번. 금박 없는 보통 턴에 혼자 쓴 기본기로 적을 직접 쓰러뜨리고 적이 남아야 해. 탑승 중이거나 추가타가 있으면 다음 기회를 기다려.</p>
    <p class="hint">게임 첫 화면에서 F2 → E로 80편을 볼 수 있어. 번호를 복사하면 같은 신발과 부서의 실제 한 턴을 찾아. 인원이나 피해는 여기서 바꾼 값과 다를 수 있어. 검색창에 #1068을 입력하면 지구 한 바퀴, #1069를 입력하면 주인 발사가 나와.</p>`,
    'large drink-sheet key-sheet court-sheet boot-sheet');
  const model=$('boot-model'), dept=$('boot-dept'), team=$('boot-team'), who=$('boot-who');
  const turn=$('boot-turn'), foe=$('boot-foe'), power=$('boot-power');
  function paint() {
    const {item:b,x,rows}=kickPreview(4*Number(model.value)+Number(dept.value),Number(team.value),
      Number(who.value),Number(turn.value),Number(foe.value),Number(power.value));
    const start=b.shoe-b.shoe%2+1;
    showFilmSlip(k.firstFilm+b.index,'사고첩　E 슛 → 신발 '+start+'·'+(start+1)+' → '+b.department);
    $('boot-value').value=power.value;
    $('boot-pair').innerHTML=bootSeal(b.index)+
      `<span>${b.name} × ${b.path}<small>${work.dept[work.group[b.shoe]]} 신발 · ${b.department} 특성</small></span>
      <strong>위력 ${x}</strong>`;
    $('boot-rule').innerHTML=`<b>${b.power}</b>　·　위력은 1~8`;
    $('boot-odds').innerHTML=rows.map(r=>{
      const good=(r.target<0)===(r.amount<0);
      const target=r.target<0?'적':(r.target+1)+'P';
      const meter=r.meter?(r.meter<0?' · 합동기 0':' · 합동기 가득'):'';
      const rate=r.faces/1000000;
      return `<div class="bill-row drink-row key-row ${good?'boon':'blunder'}">
        <span>${r.name}</span><b>${target} ${r.amount>0?'회복':'피해'} ${Math.abs(r.amount)}</b>
        <small class="cup-meter">${r.distance}${meter}</small><span>${rate}%</span></div>`;
    }).join('');
  }
  function resize() {
    const n=Number(team.value);
    who.innerHTML=entries(workers.slice(0,n).map(([name],i)=>(i+1)+'P · '+name),Math.min(n-1,Number(who.value)));
    power.max=20*n;
    paint();
  }
  team.onchange=resize;
  model.onchange=dept.onchange=who.onchange=turn.onchange=foe.onchange=power.oninput=paint;
  $('boot-mine').onclick=()=>{const b=myBoot();model.value=b.shoe;dept.value=b.dept;paint();};
  resize();
}
