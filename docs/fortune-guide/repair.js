'use strict';

// Same machine silhouettes and panel colours as TuneInk in the game.
function machineStamp(device) {
  const ink='#191630', white='#fff8e2', yellow='#ffdb32', aqua='#61f9e4', rose='#ff3354';
  const path=(d,c='none',w=3,s=ink)=>'<path d="'+d+'" fill="'+c+'" stroke="'+s+'" stroke-width="'+w+'"/>';
  const dot=(x,y,r,c,w=2)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'" stroke="'+ink+'" stroke-width="'+w+'"/>';
  let art='';
  switch(device) {
    case 0:
      art=path('M14 3h48v55H14Z','#ed1740')+path('M17 6h33v33H17Z',aqua,2)+
        Array.from({length:6},(_,i)=>'<g transform="translate('+(20+i%3*10)+' '+(9+16*Math.floor(i/3))+')">'+
          path('M0 0h7v12H0Z',white,2)+path('M0 5h7','none',4,i%2?rose:'#00aebd')+'</g>').join('')+
        path('M20 46h34v6H20Z',ink)+dot(56,22,4,yellow)+path('M55 30v7');
      break;
    case 1:
      art=path('M11 8h37l6 18H17Z',white)+path('M10 16h38',ink,2)+
        path('M6 22h62v34H6Z','#1975db')+path('M6 22h62v8H6Z',white)+
        path('M15 43V35H48V43Z',ink)+path('M20 38h22l6 23H26Z',white,2)+
        path('M32 42l2 4 5 1-4 3 2 6-5-3-5 3 2-6-4-3 5-1Z',rose,1,rose)+dot(59,37,4,yellow)+dot(59,48,4,aqua);
      break;
    case 2:
      art=path('M10 20h55v38H10Z','#ea8320')+path('M6 10h64v13H6Z','#ffb900')+
        path('M17 3h36v13H17Z',white)+path('M35 5v9','none',5,'#e3ab61')+path('M15 17H59')+
        path('M36 24 24 35 36 46v-7h8v8h-8v6h16V31H36Z',white,2);
      break;
    case 3:
      art=path('M33 43h10v13H33Z',aqua)+path('M17 52h41v8H17Z','#12acc1')+
        dot(38,26,24,'#147989',3)+dot(38,26,20,'#164764')+
        [0,120,240].map(a=>'<g transform="rotate('+a+' 38 26)">'+
          path('M37 26C43 19 53 11 41 9 27 7 31 20 37 26Z',aqua,0)+dot(39,14,3,white,0)+'</g>').join('')+dot(38,26,6,yellow);
      break;
    case 4:
      art=path('M12 54v5h10v-5m29 0v5h10v-5',white)+path('M4 14h68v40H4Z','#9966fe')+
        path('M9 19h44v29H9Z','#241d46')+path('M13 29l9-8m-9 16 17-15m-13 22h29','none',2,white)+
        dot(32,35,7,'#ffbe1c',0)+dot(30,33,3,white,0)+path('M56 20h13v9H56Z',rose,2)+
        dot(62,35,4,aqua)+dot(62,46,4,yellow)+path('M25 10l3-4-2-4m9 8 3-4-2-4m9 8 3-4-2-4');
      break;
  }
  return '<svg aria-hidden="true" class="fix-seal" viewBox="0 0 78 64" stroke-linejoin="round" stroke-linecap="round">'+
    '<ellipse cx="37" cy="57" rx="36" ry="5" fill="'+ink+'"/><g transform="rotate(4 37 29)">'+art+'</g></svg>';
}

let repairDevice=0;
function repairIndex(matches,family) {
  const {repairs,work}=turnTickets;
  const techs=work.dept.map((_,i)=>catalog.filter(p=>p.type==='특성' &&
    work.group[familyNames.indexOf(p.family)]===i).map(p=>p.name).join(' '));
  const hits=repairs.devices.map((_,d)=>{
    const list=[];
    for(let j=0;j<64;j++) {
      const b=repairAt(d*64+j);
      if(family && b.family!==family) continue;
      if(matches('야매 수리',b.machine,b.family,b.hat,b.department,techs[b.dept],b.same?'같은 부서':'다른 부서',
          ...b.recipes.map(p=>[p.job,p.name,p.rule,repairRate(p.faces)].join(' ')))) list.push(b);
    }
    return list;
  });
  const count=hits.reduce((n,v)=>n+v.length,0);
  if(count && !hits[repairDevice].length) repairDevice=hits.findIndex(v=>v.length);
  const tabs=repairs.devices.map((name,i)=>'<button data-device="'+i+'" aria-pressed="'+(i===repairDevice)+'"'+
    (hits[i].length?'':' disabled')+'>'+machineStamp(i)+'<span>'+name+'<small>'+hits[i].length+'조합</small></span></button>');
  const list=hits[repairDevice];
  const groups=familyNames.map((f,i)=>{
    const choices=list.filter(p=>p.cap===i);
    if(!choices.length) return '';
    const b=choices[0], skill=b.recipes[1];
    const buttons=choices.map(c=>{
      const crew=c.recipes[2];
      return '<button class="outfit fix-tile" data-repair="'+c.index+'">'+
        '<strong>'+c.department+'<b>'+crew.name+'</b></strong><small>모자 '+repairRate(c.weights[1])+
        ' · 출장 '+repairRate(crew.faces)+'</small><span>위력 '+c.x+(c.same?'　같은 부서 +2':'')+'</span></button>';
    });
    return '<section class="family"><h2>'+b.hat+' <small>'+work.dept[work.group[i]]+' · '+skill.name+
      '　/　'+skill.rule+'</small></h2><div class="outfits">'+buttons.join('')+'</div></section>';
  }).join('');
  $('found').textContent=count+' / 320';
  $('index-hint').textContent='먼저 기계를 골라. 모자마다 개조법이 달라져. 동료의 특성 2 부서를 누르면 결과 여덟 가지가 나와.';
  $('results').innerHTML='<div class="device-tabs" role="group" aria-label="합동기 기계">'+tabs.join('')+'</div>'+
    (groups||'<p class="empty">조건에 맞는 조합이 없어. 기계, 모자, 특성이나 결과 이름으로 찾아 봐.</p>');
}

// The guide only owns a single kit. Always label the other employee as a sample.
function repairExample(slot) {
  const p=describe(current).parts;
  const cap=slot===7?familyNames.indexOf(p[7].family):0;
  const dept=slot===5?turnTickets.work.group[familyNames.indexOf(p[5].family)]:0;
  return repairAt(repairDevice*64+cap*4+dept);
}

function showRepair(item,slot) {
  const {repairs,work}=turnTickets;
  const options=(names,selected,base=0)=>names.map((s,i)=>'<option value="'+(base+i)+'"'+
    (selected===base+i?' selected':'')+'>'+s+'</option>').join('');
  const named=(n,tag)=>Array.from({length:n},(_,i)=>(i+1)+tag);
  const names=familyNames.map((f,i)=>repairAt(i*4).hat+' · '+work.dept[work.group[i]]);
  const jobs=work.dept.map((d,i)=>d+' · '+repairs.names[16+i]);
  openInfo('야매 수리',
    '<div class="gear-line" id="fix-pair"></div>'+
    '<div class="boot-controls drink-controls key-controls" id="fix-controls">'+
    '<label>합동기 기계<select id="fix-device">'+options(repairs.devices,item.device)+'</select></label>'+
    '<label>시동 건 사람의 모자<select id="fix-cap">'+options(names,item.cap)+'</select></label>'+
    '<label>수리 담당의 특성 2<select id="fix-tech">'+options(jobs,item.dept)+'</select></label>'+
    '<label>인원<select id="fix-team">'+options(["2인","3인","4인"],4,2)+'</select></label>'+
    '<label>시동<select id="fix-owner"></select></label>'+
    '<label>수리<select id="fix-mate"></select></label>'+
    '<label>현재 턴<select id="fix-turn">'+options(named(20,"턴"),1,1)+'</select></label>'+
    '<label>원래 표적<select id="fix-input"></select></label>'+
    '<label>원래 효과<select id="fix-raw"></select></label></div>'+
    '<div class="fix-links"><button class="outline" id="fix-lead">내 모자 쓰기</button>'+
    '<button class="outline" id="fix-help">내 특성 2 쓰기</button><span id="fix-example"></span></div>'+
    '<div class="film-slip" id="film-slip"></div><div id="fix-split" aria-live="polite"></div><div id="fix-odds"></div>'+
    '<p class="hint" id="fix-rules"></p>'+
    '<p class="hint">4~6구간 보스전마다 한 번. 보통 턴에 금박 없이 합동기를 쓰고 첫 타 뒤에 기계가 작동해야 수리해. 실제 기계와 표적은 추첨이야. 표에는 수리 한 번당 확률과 방어·체력 상한을 적용하기 전의 수치가 나와.</p>'+
    '<p class="hint">보스 반품과 전원 반품은 각각 10억 분의 1이야. 첫 화면에서 F2 → F를 눌러 시연 344편을 봐. 번호를 복사하면 같은 기계와 모자, 부서의 실제 한 턴을 찾아. 인원이나 시동 효과는 여기서 바꾼 값과 다를 수 있어. #1155 무상 교체 · #1156 보스 반품 · #1157 전원 반품.</p>',
    'large drink-sheet key-sheet fix-sheet');
  const device=$('fix-device'), cap=$('fix-cap'), dept=$('fix-tech'), team=$('fix-team');
  const owner=$('fix-owner'), mate=$('fix-mate'), turn=$('fix-turn'), input=$('fix-input'), raw=$('fix-raw');
  function resize() {
    const n=+team.value, lead=Math.min(n-1,+owner.value), second=mate.value===''?1:+mate.value;
    const tech=second>=n || second===lead?(lead+1)%n:second;
    const aim=input.value==='' || +input.value>=n?-1:+input.value;
    const seats=named(n,'P');
    owner.innerHTML=options(seats,lead);
    mate.innerHTML=seats.map((s,i)=>i===lead?'':options([s],tech,i)).join('');
    input.innerHTML=options(['보스',...seats],aim,-1);
  }
  function stock() {
    const unit=+device.value===4?4:2;
    const heal=raw.value==='' || +raw.value>0 || +device.value===0;
    raw.innerHTML='<option value="'+unit+'">회복 '+unit+'</option>'+
      (+device.value?'<option value="'+(-unit)+'"'+(heal?'':' selected')+'>피해 '+unit+'</option>':'');
  }
  function paint() {
    const {item:b,rows}=repairPreview(+device.value*64+4*(+cap.value)+Number(dept.value),+team.value,
      +owner.value,+mate.value,+turn.value,+input.value,+raw.value);
    showFilmSlip(repairs.films[b.index],'사고첩　F 수리 → '+b.machine+(b.cap<8?' A':' B')+' → '+b.department);
    $('fix-pair').innerHTML=machineStamp(b.device)+'<span>'+b.machine+
      '<small>'+b.hat+' × '+b.department+'</small></span><strong>위력 '+b.x+
      '<small>'+(b.same?'같은 부서 +2':'기본 위력')+'</small></strong>';
    $('fix-example').textContent=slot===7?'내 모자 · 예시 동료':slot===5?'예시 동료 · 내 특성 2':'두 사람의 조합 예시';
    const split=[0,0,0,0];
    for(const r of rows) split[r.target<0?r.amount<0?0:3:r.amount<0?2:1]+=r.faces;
    $('fix-split').innerHTML=['보스 피해','팀 회복','팀 피해','보스 회복'].map((t,i)=>
      '<span'+(i>=2?' class="risk"':'')+'>'+t+' <b>'+repairRate(split[i])+'</b></span>').join('');
    $('fix-odds').innerHTML=rows.map((s,i)=>{
      const good=(s.target<0)===(s.amount<0);
      const target=s.target<0?'보스':(s.target+1)+'P';
      const name=s.job===s.name?'':s.job;
      const meter=s.meter===0?'':s.meter===99?'합동기 가득':s.meter===-99?'합동기 0':'합동기 +'+s.meter;
      return '<div class="bill-row fix-row '+(good?'boon':'blunder')+(i>=5?' jackpot':'')+'">'+
        '<span>'+s.name+'</span><b>'+target+' '+(s.amount>0?'회복 ':'피해 ')+Math.abs(s.amount)+'</b>'+
        '<small>'+[name,meter].filter(Boolean).join(' · ')+'</small><span>'+repairRate(s.faces)+'</span></div>';
    }).join('');
    const [a,b1,c,d]=b.recipes;
    $('fix-rules').innerHTML='<b>순정</b> '+a.rule+'<br><b>'+b1.name+'</b> '+b1.rule+
      '　·　<b>'+c.name+'</b> '+c.rule+'　·　<b>'+d.name+'</b> '+d.rule+
      '<br>X는 개조 위력, 나는 '+(+owner.value+1)+'P, 동료는 '+(+mate.value+1)+'P야. 순정은 부서 보너스를 받지 않아.';
  }
  $('fix-controls').onchange=e=>{
    if(e.target===team || e.target===owner) resize();
    if(e.target===device) stock();
    if((e.target===cap && slot===7) || (e.target===dept && slot===5)) slot=0;
    paint();
  };
  $('fix-lead').onclick=()=>{ slot=7; cap.value=repairExample(7).cap; paint(); };
  $('fix-help').onclick=()=>{ slot=5; dept.value=repairExample(5).dept; paint(); };
  resize();
  stock();
  paint();
}
