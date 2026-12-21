'use strict';

// The manual works offline. All roll data is public and local to this page.
function forecastCard({ mixed, pair, triple, total }) {
  return '<div class="assembly" aria-label="신발까지 받을 때 조합 확률">' +
    [mixed, pair, triple].map((v,i) => `<div><span>${['짝짝이','딱 2세트','3세트'][i]}</span>
      <b>${Number((100 * v / total).toFixed(2))}%</b></div>`).join('') + '</div>';
}

function mixCard(mix) {
  return `<h3>${icon('신발')} ${mix.name} × ${mix.sole}</h3>
    <p>${mix.target} · ${mix.bias} · ${mix.power}</p>
    <button class="outline" data-recipe="${mix.index}">32가지 추첨 결과 보기</button>`;
}

function bonusLink(item) {
  return `<h3>2+1 사은품 · ${item.name}</h3>
    <p>${item.target} · ${item.effect}　/　${item.exchange} 24%</p>
    <button class="outline" data-bill="${item.index}" data-worn>이 장비의 다섯 추첨 결과</button>`;
}

function billIndex(matches, family) {
  const {work, bonus} = turnTickets;
  const group = family ? work.group[familyNames.indexOf(family)] : -1;
  let count = 0;
  const cases = bonus.places.map((name, slot) => {
    const tiles = [];
    for (let i = 0; i < 16; i++) {
      const item = bonusAt(slot*16+i);
      const pair = work.dept[item.set], special = work.dept[item.extra];
      if (group >= 0 && group !== item.set && group !== item.extra) continue;
      const tags = familyNames.filter((_,j) => [item.set,item.extra].includes(work.group[j]));
      if (!matches(item.name, item.target, item.effect, item.exchange, item.rule, name,
          pair, special, tags.join(' '), twoDigits(item.index+1), '2+1')) continue;
      count++;
      tiles.push(`<button class="outfit" data-bill="${item.index}">
        <span><i>${twoDigits(item.index+1)}</i>${item.target}</span><b>${item.name}</b>
        <small>${item.effect}</small><span>${pair} 두 벌 + ${special}</span></button>`);
    }
    return !tiles.length ? '' : `<section class="family">
      <h2>${name}만 다른 계열 <small>${bonus.extras[slot]} 24% · ${bonus.changes[slot]}</small></h2>
      <div class="outfits">${tiles.join('')}</div></section>`;
  });
  $('results').innerHTML = cases.join('') || '<p class="empty">맞는 사은품이 없어. 계열이나 검색어를 바꿔 봐.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '두 벌은 같은 계열, 나머지 하나만 다른 계열. 사은품을 눌러 다섯 결과와 확률을 확인해.';
}

function showBill(item, kit) {
  const { work, bonus } = turnTickets;
  const base = work.group.indexOf(item.set);
  const odd = work.group.findIndex((group,f) => group === item.extra && f !== base);
  const clothes = kit ? kit.slice(7,10) : bonus.places.map((_,i) =>
    findPart.get(families[i === item.slot ? odd : base].parts[9+i][0]));
  const targets = ['보스','본인','옆 동료','맞은편 동료','앞 동료'];
  const input = [-9,-5,-3,-1,1,2,4,5,8];
  openInfo(`2+1 사은품 · ${item.name}`, `
    <p class="gear-line">${item.target} · ${item.effect}　/　${item.exchange} 24%</p>
    <div class="outfit-slots">${clothes.map((p,i)=>`<div>${tag(p.type,p.type+' · '+p.family)}
      <b>${p.name}</b><span>${i === item.slot ? item.rule : '세트 구성품'}</span></div>`).join('')}</div>
    <p>4~6구역 보스마다 팀에서 한 번. 일반 표로 무기를 써서 실제 체력이 바뀌고 전투가 이어지면 열어.
    금박 유지·합작·개조·탑승·환승용 마지막 무기는 제외해.${item.extra>=2?' 복사할 때는 최대 5까지만 반영해.':''}</p>
    <div class="boot-controls bill-controls" ${item.set !== 2 && item.extra < 2 ? "hidden" : ""}>
      <label ${item.set !== 2 ? "hidden" : ""}>무기를 맞은 쪽<select id="bill-to">${targets.map((t,i)=>`<option value="${i-1}">${t}</option>`).join('')}</select></label>
      <label ${item.extra < 2 ? "hidden" : ""}>무기로 바뀐 체력<select id="bill-change">${input.map(n=>`<option value="${n}" ${n === -3 ? 'selected' : ''}>${n>0?'+':''}${n}</option>`).join('')}</select></label>
    </div>
    <div id="bill-rolls" aria-live="polite"></div>
    <p class="hint">4인 예시 · 개봉 한 번의 확률이야. 방어, 대신 맞기, 남은 체력 때문에 적용값은 달라질 수 있어.</p>
    <p class="hint">시작 화면에서 F2 → D로 ${bonus.places[item.slot]}만 다른 2+1 시연을 볼 수 있어. 마지막 탭에는 0.001% 두 장면도 있어.</p>`, 'large');
  function update() {
    const rows = bonusPreview(item.index,+$('bill-to').value,+$('bill-change').value);
    $('bill-rolls').innerHTML = rows.map(row => `<div class="bill-row ${(row.target === -1) === (row.amount < 0) ? 'boon' : 'blunder'}">
      <span>${row.name}</span><b>${targets[row.target+1]}　${row.amount>0?'+':''}${row.amount}</b>
      <span>${row.faces/1000}%</span></div>`).join('');
  }
  $('bill-to').onchange = $('bill-change').onchange = update;
  update();
}

function routeKeyring() {
  return mapZones.indexOf(nights[night][Math.max(0,stop-1)]);
}

function charmIndex(matches, family) {
  const d=turnTickets.charms;
  let found=0;
  const own=describe(current).clasp;
  const traitsByRing=familyNames.map(f=>catalog.filter(p=>p.type==='특성' && p.family===f).map(p=>p.name).join(' '));
  const groups=sections.slice(0,5).map((section,leg)=>{
    const tiles=section.zones.map(({name,fights},offset)=>{
      const zone=leg*5+offset, boss=fights[3][0];
      const rings=familyNames.map((_,i)=>i).filter(i=>{
        const f=familyNames[i];
        return (!family || family===f) && matches(boss,name,d.names[zone],d.effects[zone],f,d.rings[i],
          traitsByRing[i],d.faces.join(' '),twoDigits(zone+1));
      });
      if (!rings.length) return '';
      found+=rings.length;
      const ring=rings.includes(own)?own:rings[0];
      return `<button class="outfit charm-tile" data-keyring="${zone*16+ring}">
        <span><i>${twoDigits(zone+1)}</i> ${name}</span>
        <strong>${rivalSigns.svg(zone*4+3,44)}<span>${boss}<b>${d.names[zone]}</b></span></strong>
        <small>${d.effects[zone]}</small><span>${rings.length===1?familyNames[ring]+' · '+d.rings[ring]:'각인 '+rings.length+'종'}</span></button>`;
    }).join('');
    return tiles?`<section class="family"><h2>${leg+1}구간 기념품 <small>${leg+2}구간 보스전에서 사용</small></h2>
      <div class="outfits charm-rack">${tiles}</div></section>`:'';
  }).join('');
  $('results').innerHTML=groups || '<p class="empty">맞는 키링이 없어. 구역, 보스, 기념품, 첫 특성 이름으로 찾아봐.</p>';
  $('found').textContent=found+'개';
  $('index-hint').textContent='지난 보스 25명 × 첫 특성 16계열. 기념품을 누르면 여섯 결과를 한 번에 볼 수 있어.';
}

function showKeyring(item) {
  const d=turnTickets.charms;
  const options=(values,choice,base=0)=>values.map((v,i)=>
    `<option value="${i+base}"${i+base===choice?' selected':''}>${v}</option>`).join('');
  const worn=describe(current);
  const selections=mapZones.slice(0,25).map((s,i)=>s.fights[3][0]+' · '+d.names[i]);
  openInfo('보스 키링',`
    <div id="key-ticket" class="gear-line"></div>
    <div class="boot-controls drink-controls key-controls">
      <label>지난 보스<select id="key-boss">${options(selections,item.zone)}</select></label>
      <label>지난 보스전<select id="key-win">${options(['승리','패배'],0)}</select></label>
      <label>첫 특성 계열<select id="key-ring">${options(familyNames,item.ring)}</select></label>
      <label>팀 인원<select id="key-size">${options(['2인','3인','4인'],4,2)}</select></label>
      <label>할증을 낸 사람<select id="key-seat"></select></label>
      <label>현재 턴<select id="key-turn">${options(Array.from({length:20},(_,i)=>(i+1)+'턴'),1,1)}</select></label>
    </div>
    <div class="key-limit">
      <label for="key-paid">할증 피해 예시　<output id="key-fee" for="key-paid">4</output></label>
      <input id="key-paid" type="range" min="1" step="1" value="4" max="80">
      <button class="outline" id="key-worn">내 첫 특성 · ${worn.parts[4].name}</button>
    </div>
    <p class="boot-rule" id="key-rule"></p>
    <div id="key-odds" aria-live="polite"></div>
    <p class="hint">보통 난이도 할증은 인원수만큼, 최종 보스는 그보다 1 많아. 예시는 생존 가능한 범위 안에서 바꿔 볼 수 있어.</p>
    <p class="hint">키링이 한 번 울렸을 때의 확률과 기본 수치야. 표적 변경, 방어막, 남은 체력에 따라 실제 값은 달라져.
      정방향과 뒤집힘에만 각인이 붙어. 추가 상태는 전투가 계속돼야 남아.</p>
    <p class="hint">2~6구간 보스전마다 한 번. 금박 없는 보통 턴에 두 번째나 세 번째 타격으로 할증을 내고 살아남아야 해.
      대기 중인 반격이 있으면 양보해. 게임에서 F2 → Q로 실제 32편을 볼 수 있어.</p>`,'large drink-sheet key-sheet');
  const zone=$('key-boss'), won=$('key-win'), ring=$('key-ring'), size=$('key-size');
  const owner=$('key-seat'), turn=$('key-turn'), fee=$('key-paid');
  function paint() {
    const order=charmAt(16*Number(zone.value)+Number(ring.value));
    const n=Number(size.value), paid=Number(fee.value);
    const rows=charmPreview(order.index,won.value==='0',n,Number(owner.value),Number(turn.value),paid);
    $('key-ticket').innerHTML=rivalSigns.svg(order.zone*4+3,48)+
      `<span>${order.name} × ${order.family}<small>${mapZones[order.zone].name}에서 획득 · ${2+Math.floor(order.zone/5)}구간 보스전</small></span>`;
    $('key-fee').value=paid;
    $('key-rule').innerHTML=`<b>X = ${Math.min(d.limit,paid)} (최대 8)</b>
      <span>${order.effect}</span><span>각인 · ${order.engraving}</span>`;
    $('key-odds').innerHTML=rows.map(row=>{
      const good=(row.target<0)===(row.amount<0), who=row.target<0?'적':(row.target+1)+'P';
      return `<div class="bill-row drink-row key-row ${good?'boon':'blunder'}">
        <span>${row.name}</span><b>${who} ${row.amount>0?'회복':'피해'} ${Math.abs(row.amount)}</b>
        <small class="cup-meter">${row.info}</small><span>${row.faces/100000}%</span></div>`;
    }).join('');
  }
  function resize() {
    const n=Number(size.value), previous=Number(owner.value);
    owner.innerHTML=options(['1P','2P','3P','4P'].slice(0,n),Math.min(previous,n-1));
    fee.max=20*n-1;
    paint();
  }
  $('key-worn').onclick=()=>{ ring.value=worn.clasp; paint(); };
  size.onchange=resize;
  zone.onchange=won.onchange=ring.onchange=owner.onchange=turn.onchange=fee.oninput=paint;
  resize();
}

function drinkIndex(matches, family) {
  const {work, drinks} = turnTickets;
  let count = 0;
  const shelf = familyNames.map((tag, flavor) => {
    if (family && family !== tag) return '';
    const tiles = work.dept.map((department, cup) => {
      const item = drinkAt(4*flavor+cup);
      const skills = familyNames.filter((_,i) => work.group[i] === cup);
      if (!matches(tag, item.name, item.effect, item.container, item.lid, item.rule, department,
          twoDigits(item.index+1), skills.join(' '), drinks.names.join(' '))) return '';
      count++;
      return `<button class="outfit" data-drink="${item.index}">
        <span><i>${twoDigits(item.index+1)}</i>${department} 스킬</span>
        <b>${item.container}</b><small>${item.lid} · ${item.rule}</small>
        <span>${skills.join(' · ')}</span></button>`;
    }).join('');
    const item = drinkAt(flavor*4);
    const charge = item.meter ? ' · 합동기 ' + (item.meter>0?'+':'') + item.meter : '';
    return tiles ? `<section class="family">
      <h2>${tag} · ${item.name} <small>${item.effect}${charge}</small></h2>
      <div class="outfits">${tiles}</div></section>` : '';
  });
  $('results').innerHTML = shelf.join('') || '<p class="empty">조건에 맞는 컵이 없어. 계열이나 검색어를 바꿔 봐.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '기질로 맛이 정해져. 컵을 눌러 넘친 회복과 첫 스킬에 따른 다섯 결과를 비교해 봐.';
}

function showDrink(item) {
  const {drinks:d,work} = turnTickets;
  const options = (values,selected,offset=0) => values.map((v,i)=>
    `<option value="${i+offset}"${i+offset===selected?' selected':''}>${v}</option>`).join('');
  openInfo('리필 한 잔', `
    <p class="gear-line" id="drink-recipe"></p>
    <div class="boot-controls drink-controls">
      <label>기질<select id="drink-main">${options(familyNames,item.flavor)}</select></label>
      <label>스킬 1 부서<select id="drink-cup">${options(work.dept,item.cup)}</select></label>
      <label>팀 인원<select id="drink-size">${options(['2인','3인','4인'],4,2)}</select></label>
      <label>체력이 꽉 찬 쪽<select id="drink-anchor"></select></label>
      <label>합동기<select id="drink-energy"></select></label>
      <label>넘친 회복 <output id="drink-value" for="drink-waste">4</output>
        <input id="drink-waste" type="range" min="1" max="80" step="1" value="4"></label>
    </div>
    <p class="boot-rule" id="drink-rule"></p>
    <div id="drink-odds" aria-live="polite"></div>
    <p class="hint">1P가 회복을 줬는데 한 점도 안 찼어. 추가타도 없어서 이걸 한 잔 받았대.</p>
    <p class="hint">잔을 받은 뒤의 확률이야. 원래 대상과 위력을 먼저 보여 줘. 가로채기, 방어, 남은 체력에 따라 실제로 들어가는 양은 달라져.</p>
    <p class="hint">원정 1·2구간 일반전에서 한 번씩, 보통 표의 첫 기본 행동만 해당해. 게임에서는 F2 → I로 24편을 볼 수 있어.</p>`, 'large drink-sheet');
  const main = $('drink-main'), cup = $('drink-cup'), size = $('drink-size');
  const anchor = $('drink-anchor'), energy = $('drink-energy'), waste = $('drink-waste');
  function refresh() {
    const order = drinkAt(4*Number(main.value)+Number(cup.value)), seats = Number(size.value);
    const n = Number(waste.value), before = Number(energy.value);
    const rows = drinkPreview(order.index,seats,Number(anchor.value),n,before);
    $('drink-recipe').textContent = order.name+' × '+order.container;
    $('drink-value').value = n;
    $('drink-rule').innerHTML = `<b>X = ${Math.min(n,d.limit)} (최대 8)</b><span>${order.effect}</span>
      <span>${order.lid} · ${order.rule}</span>`;
    $('drink-odds').innerHTML = rows.map(row => {
      const who = row.target<0?'적':(row.target+1)+'P';
      const good = (row.target<0)===(row.amount<0);
      const meter = Array.from({length:seats+1},(_,p)=>
        `<i class="${p<row.meter?(p<before?'on':'add'):p<before?'loss':''}"></i>`).join('');
      return `<div class="bill-row drink-row ${good?'boon':'blunder'}">
        <span>${row.name}</span><b>${who} ${row.amount>0?'회복':'피해'} ${Math.abs(row.amount)}</b>
        <span class="cup-meter"><span aria-hidden="true">${meter}</span>합동기 ${before} → ${row.meter}</span>
        <span>${row.faces/10000}%</span></div>`;
    }).join('');
  }
  function resize() {
    const n = Number(size.value), was = anchor.value===''?-1:Number(anchor.value);
    const filled = energy.value===''?2:Number(energy.value);
    anchor.innerHTML = options(['적','1P (나)','2P','3P','4P'].slice(0,n+1),was<n?was:-1,-1);
    energy.innerHTML = options(Array.from({length:n+2},(_,i)=>i+' / '+(n+1)+'칸'),Math.min(n+1,filled));
    refresh();
  }
  size.onchange = resize;
  main.onchange = cup.onchange = anchor.onchange = energy.onchange = waste.oninput = refresh;
  resize();
}

function rescueLink(item) {
  return `<h3>수습반 · ${item.name}</h3><p>${item.rule}　/　${item.special} 14.998%</p>
    <button class="outline" data-rescue="${item.index}" data-worn>동료가 사고를 치면?</button>`;
}

function rescueIndex(matches, family) {
  const {work, rescue} = turnTickets;
  let count = 0;
  const cases = familyNames.map((tag, suit) => {
    if (family && family !== tag) return '';
    const tiles = work.dept.map((department, dept) => {
      const item = rescueAt(suit*4+dept);
      const weapons = familyNames.filter((_,f) => work.group[f] === dept);
      if (!matches(item.family, item.name, item.rule, item.special, item.alternate, department, families[suit].suit,
          weapons.join(' '), twoDigits(item.index+1), rescue.results.join(' '))) return '';
      count++;
      return `<button class="outfit" data-rescue="${item.index}">
        <span><i>${twoDigits(item.index+1)}</i>${department} 무기</span>
        <b>${item.special}</b><small>${item.alternate}</small>
        <span>${weapons.join(' · ')}</span></button>`;
    }).join('');
    return !tiles ? '' : `<section class="family">
      <h2>${tag} 3세트 · ${rescue.names[suit]} <small>${rescue.remedies[suit]}</small></h2>
      <div class="outfits">${tiles}</div></section>`;
  });
  $('results').innerHTML = cases.join('') || '<p class="empty">조건에 맞는 수습반이 없어. 계열이나 검색어를 바꿔 봐.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '옷 세 벌은 같은 계열. 무기를 눌러 사고 크기와 동료 수에 따라 누가 얼마나 맞는지 비교해 봐.';
}

function showRescue(item, kit) {
  const {work} = turnTickets;
  const labels = ['적 회복', '1P 피격', '2P 자폭', '3P 피격', '4P 피격'];
  const worn = kit ? kit.slice(7,10).map(p=>p.name) : families[item.suit].parts.slice(9,12).map(p=>p[0]);
  openInfo(`${item.family} 수습반 · ${item.name}`, `
    <p class="gear-line">${worn.join(' + ')}</p>
    <p><strong>2P</strong>가 사고를 쳤어. <strong>1P</strong>가 수습하러 가면 어떻게 될까?</p>
    <div class="boot-controls rescue-controls">
      <label>1P 무기 부서<select id="rescue-weapon">${work.dept.map((name,i)=>`<option value="${i}" ${i===item.dept?'selected':''}>${name}</option>`).join('')}</select></label>
      <label>팀 인원<select id="rescue-size"><option value="2">2인</option><option value="3">3인</option><option value="4" selected>4인</option></select></label>
      <label>2P의 사고<select id="rescue-accident"></select></label>
      <label>실제 체력 변화 <output id="rescue-value" for="rescue-magnitude"></output><input id="rescue-magnitude" type="range" min="1" max="80" value="3"></label>
    </div>
    <p class="boot-rule" id="rescue-rule"></p>
    <div id="rescue-rolls" aria-live="polite"></div>
    <p class="hint">수습반이 출동한 뒤의 확률이야. 수치는 방어·대신 맞기·체력 한도를 적용하기 전이야. 직원끼리는 체력을 공유해.</p>
    <p class="hint">5·6구역 일반전에서 구역마다 한 번 출동해. 보통 표의 첫 기본 행동 때문에 팀이 다치거나 적이 회복한 뒤 전투가 이어져야 해. 이미 이어질 공격이 있으면 다음 기회를 기다려. 후보가 여럿이면 한 명을 균등하게 뽑아.</p>
    <p class="hint">게임에서 F2 → X를 누르면 실제로 출동한 장면 24편을 볼 수 있어.</p>`, 'large rescue-sheet');
  const accident = $('rescue-accident'), size = $('rescue-size'), magnitude = $('rescue-magnitude');
  function update() {
    const index = 4*item.suit + Number($('rescue-weapon').value);
    const config = rescueAt(index);
    const anchor = Number(accident.value), n = Number(magnitude.value);
    const change = anchor < 0 ? n : -n;
    const rows = rescuePreview(index,Number(size.value),anchor,change);
    $('rescue-value').textContent = (change>0?'+':'') + change;
    $('rescue-rule').innerHTML = `<b>X = ${Math.min(n,6)} (최대 6)</b><span>${config.rule}</span><span>${config.special} · ${config.alternate}</span>`;
    $('rescue-rolls').innerHTML = rows.map(row => {
      const who = row.target < 0 ? '적' : (row.target+1)+'P';
      const good = (row.target < 0) === (row.amount < 0);
      return `<div class="bill-row ${good?'boon':'blunder'}">
        <span>${row.name}</span><b>${who} ${row.amount>0?'회복':'피해'} ${Math.abs(row.amount)}</b>
        <span>${row.faces/1000}%</span></div>`;
    }).join('');
  }
  function chooseSize() {
    const current = accident.value;
    accident.innerHTML = labels.slice(0,Number(size.value)+1).map((label,i)=>`<option value="${i-1}">${label}</option>`).join('');
    accident.value = current && Number(current)<Number(size.value) ? current : '0';
    update();
  }
  $('rescue-weapon').onchange = accident.onchange = magnitude.oninput = update;
  size.onchange = chooseSize;
  chooseSize();
}

function gearIndex(matches, family) {
  const { work, mix } = turnTickets;
  const group = family ? work.group[familyNames.indexOf(family)] : -1;
  let count = 0;
  const pages = mix.targets.map((name,head) => {
    const cells = [];
    for (let i = 0; i < 16; i++) {
      const entry = mixAt(16 * head + i);
      const ids = [head,entry.coat,entry.shoe];
      if (group >= 0 && !ids.includes(group)) continue;
      const who = ids.map(i => work.dept[i]).join(' · ');
      const tags = familyNames.filter((_,i) => ids.includes(work.group[i]));
      const id = twoDigits(entry.index + 1);
      if (!matches(id, who, tags.join(' '), entry.line, ...Object.values(entry))) continue;
      count++;
      cells.push(`<button class="outfit" data-recipe="${entry.index}">
        <span><i>${id}</i>${entry.sole}</span><b>${entry.name}</b>
        <small>${entry.bias}</small><span>${entry.power}</span></button>`);
    }
    return !cells.length ? '' : `<section class="family">
      <h2>머리 · ${work.dept[head]} <small>첫 표적은 ${name}</small></h2>
      <div class="outfits">${cells.join('')}</div></section>`;
  });
  $('results').innerHTML = pages.join('') || '<p class="empty">해당하는 짝짝이가 없어. 이름이나 계열을 바꿔 봐.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '세 부위의 계열이 다르면 완성. 눌러서 추가타의 표적과 확률을 확인해.';
}

// Make a matching set of distinct example families. Three jobs in
// the same department are also possible, since each has four families.
function clothesFor(mix) {
  const taken = new Set();
  return [mix.head,mix.coat,mix.shoe].map((group,slot) => {
    const i = turnTickets.work.group.findIndex((n,k) => n === group && !taken.has(k));
    taken.add(i);
    return findPart.get(families[i].parts[9 + slot][0]);
  });
}

function showGear(mix, kit) {
  const { work } = turnTickets;
  const clothes = kit ? kit.slice(7,10) : clothesFor(mix);
  const headings = [mix.target,mix.bias,mix.sole];
  const destinations = ['적','나','옆 동료','다른 동료'];
  const values = [-8,-5,-4,-3,-2,-1,1,2,3,4,5,8];
  openInfo(`${twoDigits(mix.index + 1)}   ${mix.name} × ${mix.sole}`, `
    <p class="gear-line">“${mix.line}”</p>
    <div class="outfit-slots">${clothes.map((p,i) => `<div>${tag(p.type,p.type + ' · ' + work.dept[work.group[familyNames.indexOf(p.family)]])}
      <b>${p.name}</b><span>${headings[i]}</span></div>`).join('')}</div>
    <p class="hint">${kit ? '지금 빌드에서 뽑은 장비야.' : '가능한 장비 예시야.'}
      다른 계열 세 개를 입으면 체력을 바꾼 첫 무기 타격 뒤에 한 번 더 쏴. 그 타격으로 전투가 끝나면 추가타는 없어.</p>
    <p class="boot-rule"><b>${mix.sole}</b>　${mix.power}</p>
    <div class="boot-controls">
      <label>무기로 맞힌 대상<select id="gear-last">${destinations.map((s,i) => `<option value="${i}">${s}</option>`).join('')}</select></label>
      <label>실제 체력 변화<select id="gear-change">${values.map(n => `<option value="${n}"${n === -2 ? ' selected' : ''}>${n < 0 ? '피해 ' : '회복 '}${Math.abs(n)}</option>`).join('')}</select></label>
      <label>추가타 직전 팀 체력<select id="gear-low"><option value="0">절반 초과</option><option value="1">절반 이하</option></select></label>
    </div>
    <h3>추가타가 향할 곳</h3>
    <div id="boot-result" aria-live="polite"></div>
    <p class="hint">4인 예시로 32가지 경우를 모두 셌어. 실제로는 방어막, 대신 맞기, 남은 체력에 따라 적용값이 달라져.</p>
    <p class="hint">게임 첫 화면에서 F2 → F8 → ${mix.target} → ${twoDigits(mix.index + 1)}번을 누르면 이 조합을 한 턴 시연해.</p>`, 'large');
  function update() {
    const outcomes = gearRoll(mix.index,+$('gear-last').value,+$('gear-change').value,$('gear-low').value === '1');
    $('boot-result').innerHTML = outcomes.map(h => {
      const pct = h.faces * 100 / 32;
      const good = (h.delta < 0) === (h.to === 0);
      return `<div class="boot-roll ${good ? 'boon' : 'blunder'}">
        <strong>${destinations[h.to]}　${h.delta > 0 ? '+' : ''}${h.delta}</strong>
        <span class="boot-meter" aria-hidden="true"><i style="width:${pct}%"></i></span>
        <small>${h.faces} / 32</small><b>${pct}%</b></div>`;
    }).join('');
  }
  for (const id of ['gear-last','gear-change','gear-low']) $(id).onchange = update;
  update();
}
