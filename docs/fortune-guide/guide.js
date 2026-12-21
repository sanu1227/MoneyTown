'use strict';

const $ = id => document.getElementById(id);
const glyphs = {
  prev: 'M15 5 8 12l7 7',
  next: 'M9 5l7 7-7 7',
  arrow: 'm5 9 7 7 7-7',
  close: 'M5 5l14 14M19 5 5 19',
  compare: 'M2 5h8v14H2zM14 5h8v14h-8zM5 9h2m10 6h2',
  die: 'M9 2 2 9q-2 2 0 4l9 9q2 2 4 0l7-7q2-2 0-4l-9-9q-2-2-4 0ZM11 6h.1M7 10h.1M17 14h.1M13 18h.1M12 12h.1',
  star: 'M12 2l3 6 7 1-5 5 1 7-6-3-6 3 1-7-5-5 7-1z',
  기질: 'm12 2 2.6 6L21 7l-3 5 4 5-7-.5-3 5.5-3-5.5-7 .5 4-5-3-5 6 1z',
  무기: 'm13 3 8 8-4 4-8-8zM12 11 3 20l2 2 9-9M5 5l4-3m9 15 4-3',
  스킬: 'M13 2 3 14h8L9 22 21 9h-8l3-7z',
  특성: 'M8 4 2 12l6 8h8l6-8-6-8zM12 8l3 4-3 4-3-4z',
  머리: 'M3 14v-2a9 9 0 0 1 18 0v2ZM7 14l-5 5q7 2 14-5M12 4q-4 4-3 10m7-5h1',
  작업복: 'M8 3 2 6v6l4-1v10h12V11l4 1V6l-6-3q-4 6-8 0Z',
  신발: 'M4 6q3 2 7-2l3 6 7 4v5H3v-8zM3 16h18M10 10l2-1m1 4 2-1',
  궁극기: 'M12 2c2 5 8 8 8 13a8 7 0 0 1-16 0q0-4 3-7l1 4c1-2 5-4 4-10Zm0 11q-6 7 0 9 6-2 0-9z',
  유물: 'M3 10h18v11H3zM2 7h20v4H2zM12 7Q5 6 7 3q3-2 5 4 2-6 5-4 2 3-5 4v14',
  변형기: 'm14 2-4 7-8 2 7 3 1 8 4-7 8-2-7-3zM3 3l2 2m14 14 2 2',
  세트: 'm2 8 10-5 10 5-10 5zM2 12l10 5 10-5M2 16l10 5 10-5'
};

function icon(id) {
  return `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.3" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${glyphs[id]}"/></svg>`;
}

const workers = [
  ['건우', '힘자랑 기계 담당', 'gunwoo'],
  ['해나', '퍼레이드 연주자', 'haena'],
  ['보리', '팝콘 매점 담당', 'bori'],
  ['시후', '범퍼카 안전요원', 'sihu']
];
let worker = 2;
let current = examples[0];
let previous = examples[1];
let recentBuilds = [];
let serial = 0;
const twoDigits = n => String(n).padStart(2, '0');
const tag = (type, name) => `<span class="tag">${icon(type)}${name}</span>`;
const label = build => build.serial ? `추첨 ${twoDigits(build.serial)}` : `예시 ${twoDigits(examples.indexOf(build) + 1)}`;
const choices = () => [...examples, ...recentBuilds];
const options = build => choices().map((b, i) =>
  `<option value="${i}"${build === b ? ' selected' : ''}>${label(b)} · ${b.title}</option>`).join('');

function openInfo(title, content, kind = '') {
  $('dialog-title').textContent = title;
  $('dialog-content').innerHTML = content;
  $('detail').className = kind;
  $('detail').showModal();
  $('dialog-content').scrollTop = 0;
}

// This references a real seeded film with the same equipment. Changes to
// turn, team size and damage in the calculator cannot change that film.
function showFilmSlip(number, path) {
  const box=$('film-slip');
  const code='#'+number;
  if(box.dataset.code===code) return;
  box.dataset.code=code;
  box.innerHTML=`<span class="film-location">${path}<small role="status">게임에서 F2 → Ctrl+F → Ctrl+V</small></span>
    <span class="film-stub"><input aria-label="시연 번호" readonly value="${code}">
    <button type="button" aria-label="시연 ${code} 번호 복사">번호 복사</button></span>`;
  const field=box.querySelector('input'), status=box.querySelector('small');
  field.onclick=()=>field.select();
  box.querySelector('button').onclick=async()=>{
    try {
      await navigator.clipboard.writeText(code);
      status.textContent=code+' 복사했어. 게임에서 F2 → Ctrl+F → Ctrl+V';
    } catch {
      if(!field.isConnected || !$('detail').open) return;
      status.textContent='번호를 선택했어. Ctrl+C로 복사해 줘.';
      field.focus({preventScroll:true});
      field.select();
    }
  };
}

function renderPlayer() {
  const [name, role, className] = workers[worker];
  $('portrait').className = className;
  $('portrait').innerHTML = `<div class="star-one" aria-hidden="true">★</div><div class="star-two" aria-hidden="true">✦</div>
    <span class="portrait-no" aria-hidden="true">0${worker + 1}</span><div class="picture" role="img" aria-label="${name}"></div>`;
  $('player').innerHTML = `<b>${name}</b><span>${role}</span><i class="barcode" aria-hidden="true"></i>`;
  $('crew').innerHTML = workers.map(([n,, c], i) =>
    `<button class="${c}" data-player="${i}" aria-label="${n} 직원증" aria-pressed="${i === worker}" title="${n}">
      <i></i><span>${n}</span></button>`).join('');
  renderStory();
}

function renderStory() {
  const mate = workers[(worker + 1) % workers.length][0];
  const isDraw = !!current.serial;
  const { innate, weapon, parts } = describe(current);
  const bottom = isDraw ? [
    `<b>출근</b> ${innate.name} 기질과 ${weapon.name} 무기를 받았어. 다음 9칸은 ${innate.family} 50%, ${current.support} 30%, 다른 계열은 각 약 1.43%야.`,
    `<b>${mate}의 추첨</b> ${current.gift.bag.join(' · ')} 중 하나. 셋 다 확률은 1/3이야.`,
    `<b>${parts[11].name}</b> ${parts[11].effect}`
  ] : current.scene.map(line => line.replaceAll('{짝}', mate));
  $('story').innerHTML = `<div class="caster"><i aria-hidden="true"></i><strong>${isDraw ? '추첨 내역' : '사고 예시'}</strong></div>
    <ol>${bottom.map((line, i) => `<li><span>${i+1}</span><p>${line}</p></li>`).join('')}</ol>`;
}

function renderBuild() {
  const model = describe(current);
  const { parts, form, formIndex, set, count } = model;
  $('pick-build').innerHTML = options(current);
  $('counter').textContent = label(current) + (current.serial ? '' : ` / ${examples.length}`);
  $('build-title').innerHTML = current.title + icon('arrow');
  $('subtitle').textContent = current.story;
  $('gear').innerHTML = [0, 1, 10, 2, 3, 11, 4, 5, 6, 7, 8, 9].map(i => {
    const { type, name, family } = parts[i];
    const hi = form && (i === 1 || i === formIndex + 2);
    const suit = set && i >= 7 && i <= 9 && family === set.name;
    return `<button data-slot="${i}" class="part ${hi ? 'linked' : suit ? 'paired' : ''}" aria-label="${type} ${name} 효과 보기">
      ${icon(type)}<span><small>${type}${i === 11 ? ' · 친구 선물' : ''}</small><b>${name}</b></span>
    </button>`;
  }).join('');
  $('outcome').innerHTML = `<button id="fusion" class="${form ? 'activated' : ''}">
    ${tag('변형기', form ? '변형기' : '개조')}<b>${form ? form[2] : turnTickets.tape.names[model.tape[0]]}</b>${icon('next')}</button>
    <button id="suit" class="activated">
    ${tag('세트', count ? count + '세트' : '짝짝이')}<b>${set ? set.suit : model.mix.name}</b>${icon('next')}</button>
    <button id="habits"><span class="tag">${icon('특성')}직업병</span>
    <b>${turnTickets.habit.replies[habitParts(model)[0]]}</b>
    ${icon('next')}</button>
    ${dishButton(model)}
    <button id="contract"><span class="tag">${icon('die')}합작기</span>
    <b>${model.contract.name}   ·   ${model.contract.level}단계</b>
    <span class="contract-effect">${model.contract.info}</span>${icon('next')}</button>`;
  renderStory();
}

function switchBuild(next) {
  if (next && next !== current) {
    previous = current;
    current = next;
    renderBuild();
    $('announce').textContent = `${label(current)} ${current.title}. ${current.story}`;
  }
}

function slide(step) {
  const idx = examples.indexOf(current);
  const next = idx < 0 ? (step === 1 ? 0 : examples.length - 1) : (idx + step + examples.length) % examples.length;
  switchBuild(examples[next]);
}

function generate() {
  const rolled = { ...drawBuild(), serial: ++serial };
  recentBuilds.unshift(rolled);
  if (recentBuilds.length > 12) {
    const removable = recentBuilds.findLastIndex(b => b !== current);
    recentBuilds.splice(removable, 1);
  }
  switchBuild(rolled);
}

function badgeText(family) {
  const [name, event] = family.badge;
  return `<div class="badge-note"><b>기념 명찰 · ${name}</b> ${event}</div>`;
}

function showPart(i) {
  const { parts, form, formIndex, set, mix } = describe(current);
  const p = parts[i];
  let note = i === 0 ? badgeText(families.find(row => row.name === p.family)) : '';
  if (form && (i === formIndex + 2 || i === 1))
    note = `<h3>${icon('변형기')} ${form[2]}</h3><p>${form[3]}</p>
      <p class="hint">매 전투 ${parts[formIndex + 2].name}의 첫 발동을 대체해.</p>`;
  if (set && i >= 7 && i <= 9) note = setNote(describe(current));
  if (i >= 4 && i <= 6) note = habitTraits(describe(current), i - 4);
  if (mix && i >= 7 && i <= 9) note = mixCard(mix);
  if (!form && i >= 1 && i <= 3) note = tapeChoices(describe(current), i === 1 ? -1 : i - 2);
  if (i === 2 || i === 3) note = skillNote(describe(current)) + note;
  if (i === 1 || i === 2 || i === 3) note = transferButton(describe(current)) + note;
  if (i === 0 || i === 2) {
    const cup = describe(current).cup;
    note += `<h3>리필 사고 · ${cup.name}</h3>
      <button class="outline" data-drink="${cup.index}">${cup.container} · 리필 미리 보기</button>`;
  }
  if (i===5 || i===7) {
    const r=repairExample(i);
    note+='<h3>야매 수리 · '+(i===7?'내 모자':'내 특성 2')+'</h3>'+
      '<button class="outline" data-repair="'+r.index+'" data-role="'+i+'">'+
      r.hat+' × '+r.department+' · 동료와 수리하기</button>';
  }
  if (i===6 || i===9) {
    const b=myBoot();
    note+=`<h3>퇴근 슛 · ${i===9?'신발':'특성 3'}</h3>
      <button class="outline" data-boot="${b.index}">${b.name} × ${b.path} · 착지 확률 보기</button>`;
  }
  if (i===3 || i===8) {
    const k=myCourt();
    note+=`<h3>야간 피구 · ${i===3?'던질 때':'받을 때'}</h3>
      <button class="outline" data-court="${k.index}">${k.name} × ${k.shot} · 두 사람의 조합 보기</button>`;
  }
  if (i === 4) {
    const k=charmAt(16*routeKeyring()+describe(current).clasp);
    note+=`<h3>보스 키링 · 첫 특성</h3>
      <button class="outline" data-keyring="${k.index}">${k.name} × ${k.family} · 각인 보기</button>`;
  }
  if (i === 11) note = `<p class="hint">마지막 구역에 들어갈 때 동료가 세 후보 중 하나를 대신 뽑아 줘. 각 1/3이야.</p>`;
  if (i === 10 || i === 11) note += ribbonLauncher(parts);
  openInfo(p.name, `${tag(p.type, p.family + ' · ' + p.type)}<p class="main-effect">${p.effect}</p>${note}`);
}

function setNote({ parts, set, count, mix, bonus, rescue }) {
  const list = parts.slice(7, 10).map(p => `${p.name} (${p.family})`).join(' · ');
  return set ? `<h3>${icon('세트')} ${set.suit}</h3><p><b>2세트</b>　${set.two}</p>
    <p class="${count === 3 ? '' : 'hint'}"><b>3세트${count === 3 ? '' : ' · 미완성'}</b>　${set.three}</p>
    <p class="hint">${list}</p>${bonus ? bonusLink(bonus) : rescue ? rescueLink(rescue) : ""}` : `<p>${list}</p>${mixCard(mix)}`;
}

function showForm() {
  const { weapon, skills, form, formIndex } = describe(current);
  const body = form
    ? `${tag('변형기', weapon.name + ' × ' + skills[formIndex].name)}
      <p class="main-effect">${form[3]}</p>
      <p>매 전투 <b>${skills[formIndex].name}</b>의 첫 발동만 이 기술로 바뀌어. 그 뒤에는 원래 스킬이 나가.</p>`
    : tapeChoices(describe(current));
  const recipes = combinations.filter(row => row[0] === weapon.family);
  openInfo(form ? form[2] : '테이프 개조', `${body}<h3>${weapon.family} 무기의 변형기</h3>
    ${recipes.map(([, skill, name]) => `<p>${skill} 스킬과 만나면 <b>${name}</b></p>`).join('')}
    <p class="hint">둘 다 맞으면 먼저 받은 스킬 하나만 바뀌어. 못 쓴 패는 다음 전투에 이어서 써.</p>`);
}

function showGrowth() {
  const { parts, innate, form, set, count, mix } = describe(current);
  const assistant = workers[(worker + 1) % workers.length][0];
  const relics = giftOptions(current);
  let step = 0;
  let wish = '';
  function preview() {
    if (step === 0) {
      const { obtained, probability, matches } = expectedForm(current);
      if (obtained) return `<b>변형기 완성 · ${obtained[2]}</b><p>${obtained[3]}</p>
        두 번째 스킬도 궁합이 맞으면 먼저 들어온 스킬을 유지해.`;
      return `<b>두 번째 스킬로 변형기를 얻을 확률 ${Number(probability.toFixed(2))}%</b>
        <p>${matches.map(([, s, title]) => `${s} 스킬 ${Number(tagWeight(current, s).toFixed(2))}%면 ${title}`).join(' · ')}</p>`;
    }
    if (step === 1) {
      const head = parts[7].family;
      return `<b>다음에 같은 계열 작업복이 나올 확률 ${Number(tagWeight(current, head).toFixed(2))}%</b>
        <p>머리는 ${head} 계열. 작업복도 같은 계열이면 신발이 오기 전에 2세트가 열려.</p>
        ${form ? '변형기 · ' + form[2] : '이번 구간에서 먼저 쓰는 스킬에 테이프를 감아.'}`;
    }
    if (step === 2) {
      const { targets, probability, count } = expectedGear(current);
      const result = targets.map(f => `${f} 신발 ${Number(tagWeight(current, f).toFixed(2))}%`).join(' + ');
      return `<b>다음 신발로 ${count}세트가 될 확률 ${Number(probability.toFixed(2))}%</b><p>${result}</p>
        ${targets.map(f => {
          const suit = families.find(row => row.name === f);
          return `<p>${suit.suit} · ${count === 3 ? suit.three : suit.two}</p>`;
        }).join('')}`;
    }
    if (step === 3) {
      const left = catalog.filter(p => p.type === '특성' && p.family === innate.family && ![parts[4], parts[5]].includes(p));
      return `<b>${set ? set.suit + ' ' + count + '세트 완성' : '짝짝이 · ' + mix.name + ' × ' + mix.sole}</b>
        ${set ? `<p>${set.two} ${count === 3 ? set.three : ''}</p>` : `<p>${mix.target} · ${mix.bias} · ${mix.power}</p>`}
        <p>다음 특성이 ${innate.family} 계열일 확률은 50%. 그중 ${left.map(p => p.name).join(' · ')}에서 똑같은 확률로 하나가 나와.</p>`;
    }
    if (step === 4) {
      return `<b>${assistant}에게 받고 싶은 유물을 골라 봐.</b>
        <p>세 후보 모두 1/3이야. 응원으로 결과가 달라지진 않아.</p>
        <div class="wishes">${relics.map((name, i) => `<button data-wish="${i}" aria-pressed="${name === wish}">
          <b>${name}</b>${findPart.get(name).effect}${ribbonLabel(parts[10], findPart.get(name))}</button>`).join('')}</div>`;
    }
    return `<b>${assistant}의 선물 · ${parts[11].name}</b>
      <p>${wish ? (wish === parts[11].name ? '바라던 바로 그 유물이야!' : '기대한 유물은 ' + wish + '. 이번엔 다른 유물이 왔어.') :
        '세 유물 중 하나를 동료가 대신 뽑아 줬어.'}</p>
      <p>${form ? '변형기 ' + form[2] : '테이프 개조'} · ${set ? set.suit + ' ' + count + '세트' : mix.name + ' · ' + mix.sole}</p>${ribbonLauncher(parts)}`;
  }

  function update() {
    const filled = rewards.slice(0, step + 1).flat(2).length;
    const rows = rewards[step].map((ids, phase) => !ids.length ? '' :
      `<h3>${phase ? '보스전 직전' : '구역 입장'}</h3>${ids.map(i => {
        const p = parts[i];
        return `<div class="drop"><span>${tag(p.type, p.type)}<b>${p.name}</b></span><p>${p.effect}</p></div>`;
      }).join('')}`).join('');
    $('track-steps').querySelectorAll('button').forEach((btn, i) => btn.setAttribute('aria-pressed', step === i));
    $('track-body').innerHTML = `<div class="meter" aria-hidden="true">${slots.map((_, i) => `<i class="${i < filled ? 'on' : ''}"></i>`).join('')}</div>
      <strong class="tally">${sections[step].section} · ${filled} / 12칸</strong>${rows}
      <div class="preview">${preview()}${step < 4 ? forecastCard(clothesOutlook(current, step)) : ''}</div>`;
    $('advance').innerHTML = step === 5 ? '직원증으로' : (step === 4 ? assistant + '의 선물 확인' : '다음 구역') + icon('next');
    $('dialog-content').scrollTop = 0;
  }
  openInfo(current.title + ' · 성장 과정',
    `<div class="switch" id="track-steps" role="group" aria-label="구역별 획득 단계">
       ${sections.map((_, i) => `<button data-step="${i}">${i+1}구역</button>`).join('')}
     </div><div id="track-body" aria-live="polite"></div><button class="outline" id="advance"></button>`, 'large');
  $('track-steps').onclick = e => {
    const button = e.target.closest('[data-step]');
    if (button) { step = +button.dataset.step; update(); }
  };
  $('track-body').onclick = e => {
    const button = e.target.closest('[data-wish]');
    if (button) {
      wish = relics[+button.dataset.wish];
      $('track-body').querySelectorAll('button').forEach(b => b.setAttribute('aria-pressed', b === button));
    }
  };
  $('advance').onclick = () => {
    if (step === 5) { $('detail').close(); return; }
    step++;
    update();
    $('track-steps').children[step].focus({ preventScroll: true });
  };
  update();
}

function compare() {
  openInfo('두 빌드 비교', `<div class="pair">
      <select id="compare-a" aria-label="첫 번째 빌드">${options(current)}</select>
      <select id="compare-b" aria-label="두 번째 빌드">${options(previous)}</select>
    </div>${duetLink()}<div id="diff"></div>`, 'large');
  function update() {
    const builds = [$('compare-a'), $('compare-b')].map(select => choices()[+select.value]);
    const both = builds.map(describe);
    const rows = [
      ['무기 조합', m => m.form ? `${m.form[2]} · ${m.form[3]}` : '테이프 개조 · ' + m.tape.map(code => turnTickets.tape.names[code]).join(' / ')],
      ['스킬 조합', m => m.menu ? m.menu.name + ' · ' + m.menu.effect : '환승 · 무기가 마지막이면 전투당 한 번'],
      ['장비 조합', m => m.set ? `${m.set.suit} ${m.count}세트 · ${m.set.two} ${m.count === 3 ? m.set.three : ''}` : `${m.mix.name} × ${m.mix.sole} · ${m.mix.target} · ${m.mix.bias} · ${m.mix.power}`],
      ['합작기', m => `${m.contract.name} ${m.contract.level}단계 · ${m.contract.info}`],
      ...slots.map((type, i) => [type, m => m.parts[i].name])
    ];
    $('diff').innerHTML = `<div class="pair">${builds.map(b => `<p>${b.story}</p>`).join('')}</div>
      <table><thead><tr><th>비교</th>${builds.map(b => `<th>${b.title}</th>`).join('')}</tr></thead>
      <tbody>${rows.map(([name, value]) => {
        const [a, b] = both.map(value);
        return `<tr class="${a === b ? 'same' : ''}"><th>${name}</th><td>${a}</td><td>${b}</td></tr>`;
      }).join('')}</tbody></table>`;
  }
  $('compare-a').onchange = $('compare-b').onchange = update;
  update();
}

function showContract() {
  const { work } = turnTickets;
  const model = describe(current), own = model.contract;
  const teams = work.dept.map((_, i) => familyNames.filter((_, n) => work.group[n] === i));
  openInfo('보스전 합작기', `
    <p class="main-effect">${own.main} · ${work.dept[own.lead]} × ${own.support} · ${work.dept[own.assist]}<br>
      <strong>${own.name} ${own.level}단계</strong>　${own.info}</p>
    <p>기본 1단계에서 변형기, 2세트, 3세트를 하나씩 갖출 때마다 1단계씩 올라. 보조 부서가 먼저 위력을 정하고 주력 부서가 표적이나 피해·회복을 바꿔.</p>
    <div id="departments">${teams.map((list, i) => `<div><b>${work.dept[i]}</b> ${list.join(' · ')}</div>`).join('')}</div>
    <h3>주력과 보조를 바꿔 보면</h3>
    <p>같은 단계에서 부서 조합을 비교해 봐. 게임에서는 둘 다 추첨이야.</p>
    <div class="pair-grid" role="group" aria-label="주력 부서 행과 보조 부서 열">
      <b>주력　/　보조</b>${work.dept.map(label => `<b>${label}</b>`).join('')}
      ${work.dept.map((label, i) => `<b>${label}</b>${work.dept.map((_, j) => `
        <button data-combo="${i*4+j}" aria-label="주력 ${label} 보조 ${work.dept[j]} ${work.skills[i*4+j]}">${work.skills[i*4+j]}</button>`).join('')}`).join('')}
    </div>
    <p class="badge-note" id="effect-text" role="status"></p>
    <p class="hint">일반전 부업에 성공하면 구역마다 최대 세 번. 보스전에서 보통 표가 나오면 다음 우리 카드가 도장 한 개를 자동으로 써. 사용 순서도 추첨이야. 남은 도장은 다음 구역으로 넘어가지 않아.</p>`, 'large');
  const keys = [...$('detail').querySelectorAll('[data-combo]')];
  function activate(index) {
    const row = Math.floor(index / 4), col = index % 4;
    const demo = contract(teams[row][0], teams[col][1], own.level);
    keys.forEach((k, i) => k.setAttribute('aria-pressed', i === index));
    $('effect-text').innerHTML = `<b>${demo.name} ${demo.level}단계</b>　${demo.info}`;
  }
  keys.forEach((k, i) => k.onclick = () => activate(i));
  activate(own.lead * 4 + own.assist);
}

function showRules() {
  openInfo('추첨 규칙', `
    <h3>한 턴에 한 장</h3>
    <p>정규 원정에서는 매 턴 200장 중 하나를 뽑아. 대박·쪽박·기묘가 각각 2%, 구역 장치가 20%, 손님 난입 3%, 탈 대타 3%, 검은 표 0.5%, 금박 0.00004%, 방송 사고 0.000006%, 약관 0.0000006%, 보통 67.4999534%야. 지도에서 구역을 고르고 <b>턴 추첨표 보기</b>를 누르면 200장을 확인할 수 있어.</p><p class="main-effect">같은 직원을 골라도 매번 장비와 기술이 달라져. 이 도감에서 보는 건 완성된 한 판의 직원증이야.</p>
    <h3>맞는 스킬이 없다면</h3>
    <p>한 구간에 한 번, 보통 표로 처음 쓴 개인 스킬에 테이프를 감아. 무기 부서는 방향, 스킬 부서는 위력과 사고 확률을 정해. 변형이 생기면 개조는 끝나. <b>부품 도감 → 개조 16</b>에서 피해와 회복을 바꿔 봐.</p>
    <h3>F4로 고르는 난이도</h3>
    <p>적이 우리에게 주는 피해를 방어 전에 조정해. 최소 1, 끝장 추첨과 되갚기는 예외야. 온라인은 방장이 바꾸면 다시 준비해.</p>
    <div id="levels">${turnTickets.shifts.order.map(i=>`<div><b>${turnTickets.shifts.names[i]}</b> ${turnTickets.shifts.rules[i]}</div>`).join('')}</div>
    <h3>원정 둘째 길의 반장</h3>
    <p>둘째 길에서만 완장을 찬 적 하나가 등장해. 소풍은 회복, 산책은 합동기 충전, 보통은 휴무야. 야근은 호위, 철야는 한 번 버티기, 지옥은 폭탄 상자야. 지도에서 둘째 길을 고르고 <b>완장 체험</b>을 누르면 여섯 난이도를 비교할 수 있어.</p>
    <h3>몇 명이 같이 해?</h3>
    <p><b>승률과 평균 시간</b>을 비교해 봐. 혼자 할 땐 동료 셋과 4인이야. 게임에선 <b>F4</b>로 볼 수 있어.</p>
    <div id="party-size" role="group" aria-label="시뮬레이션 인원">
      <button data-party="2">2인</button><button data-party="3">3인</button><button data-party="4">4인</button>
    </div>
    <div id="shift-rate" role="status" aria-live="polite"></div>
    <p class="hint">조건별로 1만 판씩 자동 진행했어. 원정은 공용 장치가 모두 열린 상태야. 위는 빠른 판 최종 승률 또는 원정 막차 탈출률, 아래는 기본 속도로 입력 대기를 뺀 평균 시간(분·초)이야. 약관 체험에선 첫 턴에 승부가 자주 갈려서 난이도별 차이가 작아. 비슷한 수치는 추첨에 따라 순서가 바뀔 수도 있어.</p>
    <h3>보스가 내민 근로계약서</h3>
    <p>정규 원정에서는 약관마다 <b>10억 분의 1</b>이야. 여섯 장을 전부 겪어 보려면 <b>N → Y</b>로 체험을 켜. 보스마다 첫 턴에 하나씩 서명하고, 같은 조항은 다음 서명 후보에서 빠져. 다른 턴은 평소처럼 추첨해. 특집 방송과 동시에 켤 수 없고 수첩 기록도 쉬어.</p>
    <div class="am-card waiver-card">
      <div class="am-actions"><button id="wa-draw">다음 보스 서명</button><button id="wa-reset">처음부터</button></div>
      <p id="wa-next" role="status" aria-live="polite"></p>
      <ol id="wa-stubs" aria-label="보스전 서명 순서"></ol>
      <div id="wa-rule"></div>
      <p id="wa-spare"></p>
    </div>
    <h3>F9로 여는 특집 방송</h3>
    <p>정규 원정에서 <b>한 종류에 1억 분의 1</b>인 사고를 보고 싶다면 출발 전에 F9를 눌러 봐. 각 구간의 첫 길과 보스전 첫 턴에 하나씩, 완주하면 열두 번이야. 특집에서는 수첩에 기록을 남기지 않아.</p>
    <div class="am-card">
      <div class="am-actions"><button id="am-draw">다음 방송 추첨</button><button id="am-reset">처음부터</button></div>
      <p id="am-next" role="status" aria-live="polite"></p>
      <table id="am-schedule"><thead><tr><th>구간</th><th>첫 길</th><th>보스전</th></tr></thead><tbody></tbody></table>
      <p id="am-spare"></p>
    </div>
    <p class="hint">각 열에서 한 번 나온 방송은 그 열에서만 빠져. 길에서 맞은 경품 대포가 바로 다음 보스전에서 또 터질 수도 있어. 다른 턴은 정규 원정과 같은 확률이야.</p>
    <h3>마지막으로 일한 사람이 짐 싸기</h3>
    <p>처음 다섯 구역의 보스전에서 마지막으로 행동한 직원이 다음 구역에 짐을 보내. 보낸 직원의 기질로 주소를 정하고 다른 직원의 보조 계열로 내용물을 정해. 남은 세 길에서 처음으로 조건에 맞는 동료가 보통 표로 행동하면 그때 열려. 전투가 끝났거나 기구에 탄 차례, 금박이 붙은 카드라면 다음 기회를 기다려.</p>
    <p>원정에서 <b>F10</b>을 누르면 누가 보냈는지, 원래 누가 맞을 뻔했는지 나와. 여기서는 원정 지도의 <b>인계품 열기</b>로 실험할 수 있어.</p>
    <h3>보리를 향해 달려온 수레가 해나를 친다면</h3>
    <p>보통 턴의 첫 적 기본기에는 구역마다 다른 탈것이 따라와. 방향은 해나가 있는 쪽을 기준으로 정해. 1길은 방어막, 2길부터는 바닥 효과야. <b>H</b>로 세 길을 비교하거나 첫 화면 <b>F2 → H</b>에서 실제 90개 장면을 볼 수 있어.</p>
    <h3>일반전에서만 터지는 돌발 탑승</h3>
    <p>첫 적이 퇴장하면 그 길에서 보통 표로 움직이는 첫 직원이 기구에 타. 이미 금박이 붙었으면 그 효과가 우선이야. 원정 지도에서 길을 누르면 이 직원증으로 탔을 때의 위력을 볼 수 있어. 게임에서는 <b>F7</b>, 첫 화면에서는 <b>F2 → F7</b>로 시연을 열어.</p>
    <h3>한마디 했다가 사고를 치면</h3>
    <p>J로 “적만 칠게!”를 골랐다가 동료를 때렸다면 다음 카드 선택 때 F5를 눌러 봐. R로 마지막 대사를 바꾸고 P로 세 컷을 저장해. 대사와 동작이 달라도 승률은 같아.</p>
    <h3>직원증 12칸</h3>
    <p>기질은 16개 중 하나, 무기는 32개 중 하나. 기질과 무기 계열이 같으면 다른 계열을 하나 더 뽑아.</p>
    <p>스킬 둘, 특성 셋, 장비 세 부위, 궁극기 하나는 각각 기질 계열 <b>50%</b>, 보조 계열 <b>30%</b>, 나머지 14계열은 <b>각각 약 1.43%</b>야. 동일한 이름은 중복되지 않아.</p>
    <h3>내 스킬이 언제 나와?</h3>
    <p>무기와 가진 스킬을 한 장씩 섞어 한 장씩 꺼내. 이번 전투에 못 쓴 패는 다음 경기로 넘어가. 더블에도 한 장을 뽑고 합동기엔 두 사람의 기술이 대신 나와. 궁극기는 보스전 첫 일반 행동에 써.</p>
    <h3>장비와 기술이 만나면</h3>
    <p>머리·작업복·신발 중 같은 계열이 둘이면 세트 효과와 2+1 사은품, 셋이면 3세트 효과와 수습반이 열려. 같은 계열이 둘 이상일 확률은 <b>72.45%</b>, 세 벌 다 같을 확률은 <b>15.20%</b>야.</p>
    <p>무기와 맞는 스킬은 매 전투 처음 한 번 변형돼. 둘 다 맞으면 먼저 받은 스킬만 변해. 두 스킬을 모았을 때 변형기가 생길 확률은 <b>57.21%</b>야.</p>
    <h3>마지막은 친구 손에</h3>
    <p>최종전에서는 궁극기와 유물이 선물 리본을 만들어. 직원증에서 둘 중 하나를 열면 리본이 첫 타에 미치는 영향을 계산해 볼 수 있어.</p>
    <p>내 기질과 친구 기질에서 유물이 하나씩 나와. 기질이 같으면 내 보조 계열이 두 번째 후보야. 남은 계열에서 한 개를 더 뽑아 세 가지 중 하나를 친구가 <b>1/3씩</b> 추첨해.</p>
    <h3>어떤 게 남아?</h3>
    <p>원정에서 기질에 적힌 사건을 직접 겪으면 기념 명찰이 남아. 기질 16개에 하나씩이야. 다음 판의 추첨에는 영향을 주지 않아.</p>
    <h3>이 도감에서</h3>
    <p>인물 사진은 자유롭게 바꿔 봐. 뽑힌 부품은 그대로야. 성장 과정에서 구역별 보상과 다음 추첨 확률을 볼 수 있어. 제목을 누르면 예시 16개와 최근 추첨 12개를 다시 볼 수 있어. 창을 닫거나 새로고침하면 새로 시작해.</p>
    <p class="hint">직원증을 미리 뽑아 보는 도감이야. 게임 저장 데이터와 연결되지 않아. 예시 장면은 일어날 수 있는 사고를 글로 쓴 거야.</p>`);
  function showParty(count) {
    const shifts = turnTickets.shifts;
    const cell = (row, column) => `<td><b>${(measuredWins[row][column] / 100).toFixed(2)}%</b>
      <span class="survey-time">${surveyTime(measuredTenths[row][column])}</span></td>`;
    for (const b of $('party-size').children) b.setAttribute('aria-pressed', Number(b.dataset.party) === count);
    $('shift-rate').innerHTML = `<table><thead><tr><th>${count}인</th><th>빠른 판</th><th>정규 원정</th><th>특집 방송</th><th>약관 체험</th></tr></thead>
      <tbody>${shifts.order.map((code, i) => `<tr><th scope="row">${shifts.names[code]}</th>
        ${[0,3,6,9].map(offset => cell(count - 2 + offset, i)).join('')}</tr>`).join('')}</tbody></table>`;
  }
  for (const b of $('party-size').children) b.onclick = () => showParty(Number(b.dataset.party));
  showParty(4);
  let waiver = waiverSchedule();
  function renderWaiver(last) {
    const left = waiver.spare[0], signed = waiver.rows.length;
    const name = i => turnTickets.clause.names[i];
    $('wa-draw').disabled = !left.length;
    $('wa-next').textContent = (last ? last.title + ' 서명 완료　' : '') +
      (!left.length ? '여섯 장 끝!' : (signed + 1) + '번째 보스 · ' + (left.length === 1 ? name(left[0]) + ' 확정' : '각각 1/' + left.length));
    $('wa-stubs').innerHTML = Array.from({length:6}, (_, i) =>
      '<li' + (i === signed - 1 ? ' class="signed"' : '') + '>' + (i + 1) + '　' +
      (i < signed ? name(waiver.rows[i]) : i === signed ? '다음 서명' : '미정') + '</li>').join('');
    $('wa-rule').innerHTML = last ? '<b>197-' + last.suffix + '　' + last.title + '</b>　' + last.rule +
      '<span>“' + last.quip + '”</span>' : '도장을 찍으면 이번 보스가 내민 약관이 열려.';
    $('wa-spare').textContent = left.length ? '남은 약관　' + left.map(name).join(' · ') : '게임 첫 화면에서 F2 → Y를 누르면 약관마다 서로 다른 두 장면을 볼 수 있어.';
  }
  $('wa-draw').onclick = () => renderWaiver(waiver.next());
  $('wa-reset').onclick = () => { waiver = waiverSchedule(); renderWaiver(); };
  renderWaiver();
  let schedule = showSchedule();
  function renderShow(last) {
    const n = schedule.rows.length, slot = n % 2, left = schedule.spare[slot];
    const name = i => turnTickets.signal.names[i];
    $('am-draw').disabled = n === 12;
    $('am-next').textContent = (last ? last.title + '  ·  ' : '') +
      (n === 12 ? '편성 끝! 12회 모두 출연' : '다음은 ' + (1 + (n >> 1)) + '구간 ' + (slot ? '보스전' : '첫 길') + (left.length === 1 ? ' 확정' : ' · 각각 1/' + left.length));
    const cell = i => i < n ? '<td' + (i === n - 1 ? ' class="on-air"' : '') + '>' + name(schedule.rows[i]) + '</td>'
      : i === n ? '<td class="up-next">다음</td>' : '<td>·</td>';
    $('am-schedule').tBodies[0].innerHTML = Array.from({length:6}, (_,i) =>
      '<tr><th scope="row">' + (i + 1) + '</th>' + cell(2*i) + cell(2*i + 1) + '</tr>').join('');
    $('am-spare').textContent = left.length ? '후보　' + left.map(name).join(' · ') : '첫 길 여섯 번, 보스전 여섯 번. 각 사건이 정확히 두 번 나왔어.';
  }
  $('am-draw').onclick = () => renderShow(schedule.next());
  $('am-reset').onclick = () => { schedule = showSchedule(); renderShow(); };
  renderShow();
}

let mode = 'parts';
function filterList() {
  const family = $('family').value;
  const type = $('type').value;
  const term = $('search').value.replace(/\s/g, '').toLowerCase();
  const matches = (...texts) => texts.join(' ').replace(/\s/g, '').toLowerCase().includes(term);
  let count = 0;
  if (mode === 'dish') return dishIndex(matches, family);
  if (mode === 'habit') return habitIndex(matches, family);
  if (mode === 'tape') return tapeIndex(matches, family);
  if (mode === 'mix') return gearIndex(matches, family);
  if (mode === 'bonus') return billIndex(matches, family);
  if (mode === 'dodge') return courtIndex(matches, family);
  if (mode === 'boot') return bootIndex(matches, family);
  if (mode === 'repair') return repairIndex(matches, family);
  if (mode === 'keyring') return charmIndex(matches, family);
  if (mode === 'drink') return drinkIndex(matches, family);
  if (mode === 'rescue') return rescueIndex(matches, family);
  const groups = families.map(f => {
    const items = [];
    if (mode === 'parts' && (!family || family === f.name)) {
      for (const [i, [name, effect]] of f.parts.entries()) {
        const slot = partTypes[i];
        const badge = slot === '기질' ? f.badge.join(' ') + ' 기념 명찰' : '';
        if ((!type || type === slot) && matches(f.name, slot, name, effect, badge))
          items.push([slot, slot, name, effect + (badge ? badgeText(f) : '')]);
      }
    } else if (mode === 'forms') {
      for (const [w, s, name, effect] of combinations) {
        const recipe = w + ' 무기 × ' + s + ' 스킬';
        if (w === f.name && (!family || w === family || s === family) && matches(recipe, name, effect))
          items.push(['변형기', s + ' 스킬', name, effect]);
      }
    } else if (mode === 'sets' && (!family || family === f.name)) {
      const clothes = f.parts.slice(9, 12).map(p => p[0]).join(' · ');
      if (matches(f.name, f.suit, f.two, f.three, clothes))
        items.push(['세트', '장비 세트', f.suit, `${clothes}<br><b>2세트</b> ${f.two}<br><b>3세트</b> ${f.three}`]);
    }
    if (!items.length) return '';
    count += items.length;
    return `<section class="family"><h2>${f.name}${mode === 'forms' ? ' 무기' : ''}<small>${f.about}</small></h2>
      ${items.map(([symbol, label, name, effect]) =>
        `<div class="entry">${tag(symbol, label)}<b>${name}</b><span>${effect}</span></div>`).join('')}</section>`;
  });
  $('results').innerHTML = groups.join('') || '<p class="empty">일치하는 항목이 없어. 검색어나 계열을 바꿔 봐.</p>';
  $('found').textContent = `${count}개`;
  $('index-hint').textContent = {
    parts: '기질부터 유물까지, 한 계열에 14개씩.',
    forms: '무기와 스킬이 만나면 매 전투 첫 발동이 바뀌어.',
    sets: '세 부위를 모으면 두 효과가 모두 열려.'
  }[mode];
}

function selectMode(next) {
  mode = next;
  $('type').hidden = mode !== 'parts';
  $('mode').querySelectorAll('button').forEach(btn => btn.setAttribute('aria-pressed', btn.dataset.mode === mode));
  filterList();
}

// 처음은 다섯 노선 예시, 다시 뽑기부터는 다섯 판을 같은 규칙으로 섞는다.
let nights = Array.from({ length: 5 }, (_, n) => sections.map(s => s.zones[n]));
let night = 0;
let stop = 0;

let mapRound = 0;
const mapZones = sections.flatMap(s => s.zones);
const stagePictures = JSON.parse($('stage-pictures').textContent);
const depotPictures = JSON.parse($('depot-pictures').textContent);
const stripPictures = JSON.parse($('strip-pictures').textContent);
const missionLabel = (station, i) => i === 3
  ? stop === 5 ? '최종 보스' : '보스'
  : streetGoals.find(([id]) => id === station.goals[i])[1];

function paradePrint(index) {
  const mark = [
    '<path fill="#ff3865" d="M14 8q9-3 18 0t20-1l-5 12 5 13q-10 4-19 0t-19 0z"/><path fill="none" d="M14 8 9 56"/><circle cx="14" cy="7" r="4" fill="#ffdd19"/><path fill="#ffed44" d="m31 12 3 6 7 1-5 4 1 7-6-4-6 3 1-6-5-5 7 1z"/>',
    '<g transform="rotate(39 32 32)"><rect x="22" y="4" width="20" height="56" rx="9" fill="#16ddf6"/><path fill="#ff4d60" d="M22 15h20v8H22zm0 26h20v8H22z"/><path d="M22 28h20v8H22z" fill="#fbdf33"/><path d="M29 10v4" stroke="white"/></g><path fill="#ffdd22" d="m12 12 3 6 7 1-5 5 1 6-6-3-6 3 1-6-5-5 7-1z"/>',
    '<path d="M32 57Q9 56 9 43q18-1 23 14 4-16 23-14Q54 56 32 57" fill="#5ce69e"/><path d="M22 14C24 1 39 2 42 14c14-4 20 10 11 19 8 13-5 22-14 15-7 11-21 4-19-6C4 45 2 30 12 25 7 15 16 10 22 14" fill="#ff5fa5"/><circle fill="#ffe460" cx="32" cy="29" r="13"/><path d="M26 26v2m12-2v2m-9 6q3 3 6 0" fill="none"/>',
    '<path d="M40 20 48 6"/><circle fill="#fcdb20" cx="49" cy="7" r="5"/><path fill="#53dfff" d="M8 41C8 0 56 0 56 41z"/><rect x="5" y="31" width="54" height="19" rx="8" fill="#ff3c57"/><rect x="3" y="46" width="58" height="10" rx="5" fill="#4b5778"/><path fill="#ffdb1b" d="m32 30 3 6 7 1-5 4 1 7-6-4-6 3 1-6-5-5 7 1z"/><path d="M13 40h4m30 0h4" stroke="white"/>',
    '<path d="M4 50C10 15 32-1 52 16q10 11-6 18-4-13-13-2c-3 8 8 16 25 13v10H5z" fill="#24c5ff"/><path d="M12 28C24 8 42 5 53 16q9 11-4 18c-8 6-3-8-11-5-18 7 4-19-16 0q-7 5-10-1" fill="#fff"/><path d="M10 46q3-10 10-12" stroke="#fff" fill="none"/><path d="M5 55h54" stroke-width="6"/>',
    '<path fill="#ef4263" d="m10 27 44-5 3 29-44 5z"/><path fill="none" stroke="#ffdf35" d="m15 34 7 15 10-17 10 15 9-17"/><path fill="#61faff" d="m10 48 47-5 1 8-47 5z"/><rect x="6" y="21" width="52" height="11" rx="5" fill="#fff9de" transform="rotate(-6 32 26)"/><path d="m7 6 16 10M54 4 40 15"/><circle cx="23" cy="16" r="6" fill="#57ffff"/><circle cx="40" cy="15" r="6" fill="#ff5563"/>',
    '<circle fill="white" cx="29" cy="35" r="26"/><circle cx="29" cy="35" r="19" fill="none" stroke="#fe3350" stroke-width="6"/><circle cx="29" cy="35" r="8" fill="#ffcb2a"/><path fill="#47e5f4" d="M29 35 44 10l10-1 6-5-1 10-1 8z"/><path d="m13 16 34 37" stroke-width="10"/><path d="m13 16 34 37" stroke="#ff4861" stroke-width="5"/>'
  ];
  return '<svg class="sign-print" viewBox="0 0 64 64" stroke="#15162f" stroke-width="3" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">'+mark[index]+'</svg>';
}

function detourCard(zone) {
  const el = $('detour-card');
  el.hidden = mapRound === 3;
  el.replaceChildren();
  if (el.hidden) return;
  const booth = mapRound===1;
  const base = streetAt(mapZones[zone], 1, mapRound).goal[1];
  if(mapRound===0) {
    el.innerHTML = `<div><b>첫길 퍼레이드</b><small>도착할 때 추첨</small></div>
      <p><b>기본 50%</b>위 사진은 ${base} 장면이야. 나머지 50%는 여섯 가지 행진 중 하나야.</p>
      <p><b>오발 대행진 1%</b>적을 회복시켰는데 이겼다고?</p>
      <button id="try-parade">${icon('die')}퍼레이드 뽑기</button>`;
    $('try-parade').onclick = () => detourTrial(zone,0);
    return;
  }
  if(booth) {
    el.innerHTML = `<div><b>둘째 길 놀이 부스</b><small>도착할 때 추첨</small></div>
      <p><b>기본 50%</b>위 사진은 ${base}일 때야. 나머지 50%는 놀이 부스!</p>
      <p><b>부스 5종 · 각 10%</b>딱 7점이면 통과. 6점에서 4를 더하면 몇 점일까?</p>
      <button id="try-booth">${icon('die')}부스 뽑기</button>`;
    $('try-booth').onclick = () => detourTrial(zone,1);
    return;
  }
  el.innerHTML = `<div><b>셋째 길 샛길</b><small>도착할 때 추첨</small></div>
    <p><b>기본 50%</b>위 사진은 ${base}일 때야. 나머지 50%는 다섯 가지 샛길이야.</p>
    <p><b>황금 종 1%</b>세 마리 중 한 마리만 쓰러뜨리면 통과!</p>
    <button id="try-detour">${icon('die')}표지판 뽑기</button>`;
  $('try-detour').onclick = () => detourTrial(zone,2);
}

function detourTrial(zone, street) {
  const station = mapZones[zone];
  const parade=street===0, booth=street===1;
  const { percent } = [turnTickets.parades,turnTickets.booths,turnTickets.detours][street];
  const draw = face => streetAt(station,face,street);
  const totals = percent.map(() => 0);
  const tips = parade ? [
    '기본 길이야. 행진을 누르면 누가 무슨 일로 통과했는지 한 장면씩 볼 수 있어.',
    '같은 직원이 연달아 때리면 바통은 그대로야. 다른 직원이 적을 때려야 넘어가.',
    '한 번에 여러 적이 다쳐도 한 칸. 적을 회복시켜도 세 칸! 체력이 그대로면 꽃이 안 펴.',
    '화살표를 따라 바로 옆 차까지 부딪혀. 이미 모두 맞았다면 한 번 더 부딪히지 않아.',
    '세 번째 타격이 아군을 맞혀도 돼. 팀 체력이 0이 되면 실패야.',
    '실제로 변한 체력을 비교해. 피해 3 뒤에 회복 3도 짝이야. 0은 건너뛰어.',
    '아군을 치거나 적을 회복시켜야 해. 자기 발을 찍어도 성공! 단, 우리 팀은 살아 있어야 해.'
  ] : booth ? [
    '원래 길이야. 위에서 놀이 부스를 누르면 타격 예시를 한 장씩 볼 수 있어.',
    '집게 밑에 있는 적이 맞으면 체력이 남아 있어도 끝! 쓰러진 자리는 건너뛰어.',
    '쓰러진 적의 판은 마지막 모습으로 남아. 한 번에 여러 판이 뒤집힐 수도 있어.',
    '7점을 넘긴 만큼 되돌아와. 0보다 더 내려가면 다시 올라가.',
    '앞핀이 쓰러지면 다른 적이 앞핀이 돼. 따로 한 마리씩 잡으면 동시 점수는 1이야.',
    '누가 쳤든 적 피해와 아군 회복은 +1, 아군 피해와 적 회복은 −1. 밀려도 −2에서 멈춰.'
  ] : [
    '원래 길이야. 다른 구역에서 열면 그곳의 셋째 길이 나와.',
    '주변 피해도 한 번에 여러 풍선을 터뜨려. 적을 끝까지 회복시키면 그 풍선이 돌아와.',
    '한쪽 회로가 끊기면 같은 모양을 또 쓰러뜨려도 점수가 안 올라.',
    '세 자리를 놓고 여섯 마리가 달려와. 앞에서 세 마리가 퇴장하면 꼬리표가 나타나.',
    '적에게 실제로 준 피해가 쌓여. 회복해도 점수는 그대로야. 체력 맞바꾸기는 점수에 안 들어가.',
    '전원 체력 1. 아군 공격과 적 회복만 피하면 한 방이면 돼.'
  ];
  const first = i => percent.slice(0,i).reduce((a,b) => a+b,1);
  const cards = percent.map((count,i) => {
    const c = draw(first(i));
    return `<button data-path="${i}" aria-pressed="false">
      ${parade ? paradePrint(i) : `<i class="sign-print" aria-hidden="true" style="--dx:${(i%3)*50}%;--dy:${i<3?0:100}%"></i>`}
      <b>${i ? c.goal[1] : '기본 길'}</b><span>${count}%</span>
      <small>${count === 1 ? 100 : c.range.join('–')}번</small>
      <strong>0회</strong></button>`;
  });
  const road=['첫','둘째','셋째'][street];
  const note=parade ? '적을 전부 잡아도 통과해. 100번 뽑아도 1% 행진이 한 번도 안 나올 수 있어.' :
    booth ? '타격 순서는 설명용 예시야. 실제 대상은 운이 정해. 다 쓰러뜨려도 통과해.' :
      '뽑을 때마다 확률은 같아. 100번 안에 황금 종이 한 번도 안 나올 수도 있어.';
  openInfo(station.name + ' · '+road+' 길 추첨', `
    <p class="hint">표지판이나 번호를 눌러 조건을 찾아봐. 실제 원정은 ${road} 길에 도착해야 추첨해.</p>
    <div class="detour-grid" role="group" aria-label="표지판별 확률">${cards.join('')}</div>
    <div class="detour-stub" aria-live="polite"></div>
    <div id="sign-example" hidden></div>
    <div class="detour-roll"><button id="sign-roll">${icon('die')}한 번 뽑기</button>
      <button id="sign-batch">100번 뽑기</button><b id="sign-draws">총 0회</b></div>
    <label class="detour-range"><span>번호 확인</span><input id="sign-face" type="range" min="1" max="100" value="1">
      <output id="sign-number" for="sign-face">1번</output></label>
    <p class="hint">${note} 게임 내 연습은 막차 원정 → 일반전 연습 → ${['A','B','D'][street]}.</p>`, parade ? 'large detour parade' : booth ? 'large detour booth' : 'large detour');
  const buttons = [...$('dialog-content').querySelectorAll('[data-path]')];
  function show(face,drawn) {
    const c = draw(face);
    $('sign-face').value = face;
    $('sign-number').textContent = face + '번';
    $('sign-draws').textContent = '총 ' + totals.reduce((a,b) => a+b,0).toLocaleString('ko-KR') + '회';
    buttons.forEach((b,i) => {
      b.setAttribute('aria-pressed',c.sign===i);
      b.querySelector('strong').textContent=totals[i].toLocaleString('ko-KR')+'회';
    });
    $('dialog-content').querySelector('.detour-stub').innerHTML =
      `<div><small>${drawn?'추첨 결과':'미리 보기'} · ${face}번</small><b>${c.goal[1]}</b>
       <strong>${c.goal[2]}</strong></div><p>${tips[c.sign]}</p>`;
    const sample = $('sign-example');
    sample.hidden = street===2 || !c.sign;
    sample.replaceChildren();
    if(sample.hidden) return;
    const plays = parade ? paradeScene(c.sign) : boothScene(c.sign);
    let step = 0;
    sample.innerHTML = `<div aria-live="polite"><small></small><strong></strong><p></p></div>
      <button id="sign-step" type="button"></button>`;
    function showStep() {
      const last = step===plays.length-1;
      sample.querySelector('small').textContent = last ? c.banner : '예시 '+ (step+1)+' / '+plays.length;
      sample.querySelector('strong').textContent = plays[step][0];
      sample.querySelector('p').textContent = plays[step][1];
      $('sign-step').textContent = last ? '처음부터' : '다음 장면';
    }
    $('sign-step').onclick = () => { step=(step+1)%plays.length; showStep(); };
    showStep();
  }
  function roll(n) {
    let face;
    for(let i=0; i<n; i++) {
      face=1+Math.floor(Math.random()*100);
      totals[draw(face).sign]++;
    }
    show(face,true);
  }
  buttons.forEach((b,i) => b.onclick=()=>show(first(i),false));
  $('sign-roll').onclick = () => roll(1);
  $('sign-batch').onclick = () => roll(100);
  $('sign-face').oninput = e => show(Number(e.target.value),false);
  show(1,false);
}

function roadCard(zone, boss) {
  const el = $('road-card');
  el.hidden = boss;
  el.replaceChildren();
  if (boss) return;
  const p = laneAt(zone, mapRound, 1);
  el.innerHTML = `<div><b>긴급 출동 · ${p.vehicle}</b><small>${mapRound + 1}길</small></div>
    <p><b>${p.effect}</b>${p.rule}</p>
    <p>${p.chance}</p>
    <button id="try-road">${icon('die')}출동해 보기</button>`;
  $('try-road').onclick = () => laneTrial(zone, mapRound);
}

function laneTrial(zone, start) {
  const stop = laneAt(zone, start, 1);
  let step = start;
  let draws = 0;
  openInfo('긴급 출동 · ' + stop.vehicle, `
    <div class="lane-feature">
      <div class="lane-art"><img id="lane-picture" alt="${stop.vehicle} · 게임 시연 화면"></div>
      <div><strong>${stop.title}</strong>
        <p>“${stop.talk[0]}”<br>“${stop.talk[1]}”</p></div>
    </div>
    <p>길마다 보통 턴의 첫 적 기본기에 한 번 출동해. 장비가 표적을 바꾸면 <b>실제로 맞은 쪽</b>을 기준으로 정해. 이 타격으로 전투가 끝나면 추첨도 끝이야.</p>
    <div id="road-ways" role="group" aria-label="길 바꾸기">${[0, 1, 2].map(i =>
      `<button data-leg="${i}">${i + 1}길<span>${laneAt(zone, i, 1).effect}</span></button>`).join('')}</div>
    <p id="lane-facts"></p>
    <div id="road-deck" role="group" aria-label="원하는 번호의 방향 보기"></div>
    <div class="lane-draw"><button id="road-draw">${icon('die')}한 칸 추첨</button>
       <output id="road-print" aria-live="polite" aria-atomic="true"></output></div>
    <p class="hint">1칸당 12.5%야. 번호를 누르면 그 칸의 결과를 미리 볼 수 있어. 게임에서는 H로 기록을 열어. 첫 화면 F2 → H에 실제 한 턴 시연이 있어.</p>`, 'lane-trial');
  const image = $('lane-picture');
  const depot = Math.floor(zone / 5);
  image.src = depotPictures[depot] || `fortune-guide/depots/${depot}.png`;
  image.style.left = -(67 + (zone % 5) * 299) / 264 * 100 + '%';
  function showNumber(draw, random) {
    const result = laneAt(zone, step, draw);
    const who = ['맞은 쪽', '반대쪽', '양쪽'][result.dir];
    const how = random ? '추첨 ' + (++draws) + '회' : '미리 보기';
    for (const btn of $('road-deck').children) btn.setAttribute('aria-pressed', Number(btn.dataset.roll) === draw);
    $('road-print').textContent = how + '　' + draw + '번 · ' + result.direction + ' ' +
      result.percent + '%　' + who + '에 ' + result.effect + '! “' + result.quip + '”';
  }
  function setWay(i) {
    step = i;
    draws = 0;
    const view = laneAt(zone, i, 1);
    for (const btn of $('road-ways').children) btn.setAttribute('aria-pressed', Number(btn.dataset.leg) === i);
    $('lane-facts').innerHTML = `<b>${view.rule}</b><br>${view.chance}`;
    $('road-deck').innerHTML = Array.from({length: 8}, (_, i) => {
      const slot = laneAt(zone, step, i + 1);
      return `<button data-roll="${i + 1}" class="lane-${slot.dir}">
        <span>${i + 1}</span>${['정주행', '반대', '양쪽'][slot.dir]}</button>`;
    }).join('');
    for (const btn of $('road-deck').children) btn.onclick = () => showNumber(Number(btn.dataset.roll), false);
    $('road-print').textContent = '도착한 뒤 추가 효과를 누가 받을지 뽑아 봐.';
  }
  for (const btn of $('road-ways').children) btn.onclick = () => setWay(Number(btn.dataset.leg));
  $('road-draw').onclick = () => showNumber(1 + Math.floor(Math.random() * 8), true);
  setWay(step);
}

function rideCard(zone, boss) {
  const root = $('boarding');
  root.hidden = boss;
  root.innerHTML = '';
  if (boss) return;
  const ride = boarding(zone, current);
  root.innerHTML = `<div><b>돌발 탑승 · ${ride.name}</b><small>길마다 한 번</small></div>
    <p>${ride.prop}　${ride.local}　·　내 주력 ${ride.dept}</p>
    <p>기본 2 + 장비 단계 ${ride.level} + 구역 ${ride.bonus} = <strong>위력 ${ride.power}</strong>${ride.cap ? ' + 추가 효과' : ''}</p>
    <button id="try-ride">${icon('die')}탑승해 보기</button>`;
  $('try-ride').onclick = () => boardingTrial(zone, ride);
}

function boardingTrial(zone, ride) {
  const limit = ride.cap;
  openInfo(ride.name + ' · ' + ride.prop, `
    <p>일반전에서 첫 적이 퇴장한 뒤 보통 표로 움직이는 첫 직원이 타. 금박이 붙은 동안은 쉬어. 아래 네 확률은 <b>탑승했을 때</b>의 확률이야.</p>
    <div class="main-effect"><b>${current.title}</b>　${ride.dept}　/　${ride.local}
      <p>기본 2 + 장비 단계 ${ride.level} + 구역 ${ride.bonus} = ${ride.power}</p>
      <b>${ride.effect}</b>
      ${limit ? `<label class="ride-extra">${limit === 5 ? '모은 승차권' : '직전 체력 변화량'}
      <input type="range" id="ride-extra" min="0" max="${limit}" value="0"><output id="ride-add" for="ride-extra">+0</output></label>` : ''}
    </div>
    <div class="strip-layout"><section>
    <div id="outcomes" aria-label="보고 싶은 사고를 고르세요" role="group"></div>
    <div class="ride-roll"><button id="ride-roll">${icon('die')}한 번 타기</button>
      <output id="ride-quote" aria-live="polite" aria-atomic="true"></output></div>
    <p class="hint">위력은 직원증과 구역으로 계산해. 장비·방어막이 적용되기 전의 값이야. 도감에서 한 추첨은 게임에 반영되지 않아.</p></section>
    <figure><img id="strip-picture" width="1600" height="900" alt="">
      <figcaption>게임에서 찍은 시연 만화야. 여기서 고른 직원증과 장비, 피해량이 다를 수 있어.</figcaption>
    </figure></div>`, 'large ride-workshop');
  let picked = 0, draws = 0, random = false;
  function refresh() {
    const extra = limit ? Number($('ride-extra').value) : 0;
    const { power, acts } = boarding(zone, current, extra);
    if (limit) $('ride-add').value = '+' + extra;
    const root = $('outcomes');
    if (!root.children.length) {
      root.innerHTML = acts.map((a, i) =>
        `<button type="button" data-act="${i}" class="${a.good ? 'good' : 'bad'}"><b>${a.rate}%</b><strong>${a.name}</strong><span></span></button>`).join('');
      for (const btn of root.children) btn.onclick = () => {
        random = false;
        picked = Number(btn.dataset.act);
        refresh();
      };
    }
    acts.forEach((a,i) => {
      const btn = root.children[i];
      btn.setAttribute('aria-pressed', i === picked);
      btn.lastElementChild.textContent = a.text;
    });
    const act = acts[picked], scene = Math.floor(zone / 5) * 4 + picked;
    $('ride-quote').textContent = (random ? '추첨 ' + draws + '회' : '시연') + '　위력 ' + power +
      '　' + act.name + '　“' + act.quote + '”';
    const image = $('strip-picture');
    if (image.dataset.scene !== String(scene)) {
      image.dataset.scene = scene;
      image.alt = act.name + ' 시연 만화. ' + act.quote;
      image.src = stripPictures[scene] || `fortune-guide/strips/${twoDigits(scene)}.jpg`;
    }
  }
  if (limit) $('ride-extra').oninput = refresh;
  $('ride-roll').onclick = () => {
    random = true;
    picked = rideDraw(ride.acts, Math.floor(Math.random() * 8));
    draws++;
    refresh();
  };
  refresh();
}

function bandCard(zone) {
  const el = $('band-card');
  el.hidden = mapRound !== 1;
  if (el.hidden) { el.replaceChildren(); return; }
  const rules = { Sweep: '처음 세 마리', Rush: '선발 세 마리', Keys: '열쇠를 든 두 마리',
    Waves: '첫 무리 두 마리', Burst: '처음 네 마리' };
  const pool = rules[mapZones[zone].goals[1]];
  el.innerHTML = `<div><b>기본 길 완장</b><small>F4</small></div>
    <p><b>추첨</b>${pool} 중 하나. 지원군에게는 넘어가지 않아.</p>
    <p><b>지옥</b>선물 상자 256개 중 딱 하나만 생일 케이크야.</p>
    <button id="try-band">${icon('die')}완장 체험</button>`;
  $('try-band').onclick = () => bandTrial(zone);
}

function bandTrial(zone) {
  const { bands, shifts } = turnTickets;
  openInfo(mapZones[zone].name + ' · 둘째 길 기본 무리 완장', `
    <p class="hint">온라인 원정에선 방장이 출발 전에 난이도를 정해. 여기서는 같은 무리에 난이도를 바꿔 가며 비교해 봐.</p>
    <div id="band-options" role="group" aria-label="완장 난이도">${shifts.order.map(i =>
      `<button data-band="${i}">${shifts.names[i]}</button>`).join('')}</div>
    <div class="am-card" id="band-squad">
      <div id="band-roster" aria-live="polite"></div>
      <div class="am-actions"><button id="band-assign">다시 배정</button></div>
    </div>
    <h3 id="band-title"></h3>
    <p id="band-note"></p>
    <div id="band-crate">
      <label for="band-hp">팀 체력 <output id="band-before" for="band-hp">13 / 80</output></label>
      <input type="range" id="band-hp" min="1" max="80" value="13" aria-label="상자를 열기 전 체력">
      <div id="band-grid" aria-hidden="true">${'<i></i>'.repeat(256)}</div>
      <div class="box-keys" role="group" aria-label="결과별 예시">
        <button data-case="192"><b>폭탄</b>192 / 256</button>
        <button data-case="193"><b>꽃가루</b>63 / 256</button>
        <button data-case="256"><b>케이크</b>1 / 256</button>
      </div>
      <button id="band-roll">${icon('die')}상자 뽑기</button>
      <div id="band-effect" role="status" aria-live="polite"></div>
    </div>
    <p class="hint">원정에서 둘째 길을 건너뛰면 완장도 쉬어. 직접 보고 싶다면 게임 첫 화면에서 F2를 누르고 F4를 눌러.</p>`);
  let level = 5, setup = Math.floor(Math.random()*1000000000), face = 256, draws = 0;
  function openBox(example) {
    const c = bandCase(face, Number($('band-hp').value));
    $('band-before').textContent = c.before + ' / 80';
    $('band-effect').textContent = (example ? '예시' : '추첨 ' + draws + '회') +
      '  ·  ' + face + '번 ' + c.title + '  ·  팀 체력 ' + c.before + ' → ' + c.after;
    const grid = $('band-grid');
    grid.querySelector('.found')?.classList.remove('found');
    grid.children[face - 1].classList.add('found');
    document.querySelectorAll('[data-case]').forEach(b => b.setAttribute('aria-pressed',
      Number(b.dataset.case) === (face <= 192 ? 192 : face === 256 ? 256 : 193)));
  }
  function assign() {
    const squad = bandRoster(zone, setup);
    const guard = squad.find(m => m.selected);
    $('band-roster').innerHTML = squad.map(m => `<span${level && m.selected ? ' class="wears"' : ''}>
      ${m.name}<small>${m.key ? (level && m.selected ? '열쇠 · ' : '열쇠') : ''}${level && m.selected ? bands.jobs[level] : ''}</small></span>`).join('');
    $('band-title').textContent = shifts.names[level] + '  ·  ' + shifts.rules[level] + '  ·  ' +
      (level ? guard.name + ' ' : '') + bands.jobs[level];
  }
  function changeLevel(value) {
    level = value;
    document.querySelectorAll('[data-band]').forEach(b => b.setAttribute('aria-pressed', Number(b.dataset.band) === level));
    $('band-note').textContent = bands.orders[level] + ' ' + [
      '보통에서는 평소대로 싸워.', '예를 들어 체력 13 / 80이면 16을 더 받아 29가 돼.',
      '네 명일 때 합동기가 이미 4 / 5라면 한 칸만 더 받아.',
      '다른 적이 피해 7을 받아야 한다면 3을 막고 4만 받아. 본인에게는 발동하지 않아.',
      '체력 4인 적이 직격으로 피해 7을 받으면 3만 받아. 옆으로 번진 피해에는 발동하지 않아.',
      '폭탄은 최대 체력의 25%만큼 빼고 최소 1을 남겨. 케이크는 완전히 회복해.'][level];
    $('band-crate').hidden = level !== 5;
    $('band-assign').disabled = level === 0;
    assign();
  }
  $('band-options').querySelectorAll('button').forEach(b => b.onclick = () => changeLevel(Number(b.dataset.band)));
  $('band-assign').onclick = () => { setup = Math.floor(Math.random()*1000000000); assign(); };
  $('band-roll').onclick = () => { draws++; face = Math.floor(Math.random()*256)+1; openBox(false); };
  document.querySelectorAll('[data-case]').forEach(b => b.onclick = () => { face = Number(b.dataset.case); openBox(true); });
  $('band-hp').oninput = () => openBox(true);
  changeLevel(5);
  openBox(true);
}

function skillLabel(zone, kind) {
  const [name,, move] = mapZones[zone].fights[kind];
  return rivalSigns.svg(4 * zone + kind) +
    `<span><small>${name}</small><b>${move}</b></span>`;
}

function findMove() {
  openInfo('고유기 찾기', `<div class="move-tools">
    <input type="search" id="move-search" aria-label="적, 기술, 효과, 구역 검색" placeholder="예) 보복 쿠션, 방어막, 핀볼">
    <select id="move-kind" aria-label="상대"><option value="">전체</option><option value="regular">일반</option><option value="boss">보스</option></select>
    <output id="move-count" aria-live="polite"></output>
  </div><div id="moves"></div>`, 'large move-book');
  const compact = s => s.normalize('NFC').replace(/\s/g, '');
  const items = mapZones.flatMap((z, area) => z.fights.map(([name,rule,move], kind) => ({
    id: 4 * area + kind, area, kind, boss: kind===3, place:z.name, name, rule, move,
    words: [name, rule, move, z.name].map(compact)
  })));
  function list() {
    const words = $('move-search').value.trim().split(/\s+/).map(compact);
    const role = $('move-kind').value;
    const found = items.filter(item => (!role || item.boss === (role==='boss')) &&
      words.every(s => item.words.some(part=>part.includes(s))));
    $('move-count').textContent = found.length + ' / 120';
    $('moves').innerHTML = found.map(({id, name, move, rule, place, boss}) =>
      `<button data-move="${id}">${rivalSigns.svg(id,52)}
        <span><small>${place} · ${boss?'보스 ':''}${name}</small><b>${move}</b>
          <span>${rule}</span></span></button>`).join('') ||
      '<p>맞는 기술이 없어. 이름의 일부나 효과로 찾아봐.</p>';
    $('dialog-content').scrollTop = 0;
  }
  $('moves').onclick = e => {
    const b = e.target.closest('[data-move]');
    if (!b) return;
    const {area, kind, name, move, place} = items[Number(b.dataset.move)];
    stop = Math.floor(area / 5);
    night = nights.findIndex(route => route[stop] === mapZones[area]);
    mapRound = kind;
    $('detail').close();
    renderMap();
    const hit = $('station').querySelector('[data-fight="'+kind+'"]');
    hit.focus({preventScroll:true});
    hit.scrollIntoView({block:'center'});
    $('announce').textContent = place + ' · ' + name + ' · ' + move;
  };
  $('move-search').oninput = $('move-kind').onchange = list;
  list();
  $('move-search').focus();
}

function showFight(announce = false) {
  const station = nights[night][stop];
  const [name, rule] = station.fights[mapRound];
  const boss = mapRound === 3;
  const label = missionLabel(station, mapRound);
  const index = 4 * mapZones.indexOf(station) + mapRound;
  const src = stagePictures[index] || `fortune-guide/screens/${String(index).padStart(3, '0')}.jpg`;
  const title = `${station.name} · ${label} · ${name}`;
  const goal = boss
    ? '일반전에서 한 번 이길 때마다 보스전 시작 체력이 팀원 한 명당 2씩 늘어.'
    : streetGoals.find(([id]) => id === station.goals[mapRound])[2];
  const work = turnTickets.work;
  bandCard(mapZones.indexOf(station));
  detourCard(mapZones.indexOf(station));
  roadCard(mapZones.indexOf(station), boss);
  rideCard(mapZones.indexOf(station), boss);
  const job = work.schedule[mapZones.indexOf(station) * 3 + mapRound];
  const combo = describe(current).contract;
  const errand = boss ? '합작기 · ' + combo.name + ' ' + combo.level + '단계' : '부업 · ' + work.names[job];
  const errandNote = boss ? combo.info : work.jobs[job] + '   ·   도장 한 개';
  const floor = boss ? '단독 대결' : streetFloors.find(([id]) => id === station.floor)[1];
  const mob = { Sweep: '3마리', Waves: '2 + 2마리', Keys: '4마리 중 2마리', Rush: '3자리 · 총 6마리', Burst: '4마리' };
  $('station').querySelectorAll('[data-fight]').forEach(b =>
    b.setAttribute('aria-pressed', Number(b.dataset.fight) === mapRound));
  $('preview').innerHTML = `<button class="still" aria-label="${title} 화면 확대">
      <img width="800" height="450" alt="${title} 게임 화면"><span>확대</span></button>
    <div class="mission"><strong>${boss ? label : mob[station.goals[mapRound]]}</strong>
      <small>${floor}</small><p>${goal}</p>
      <div class="skill-bar"><div id="skill-name">${skillLabel(index >> 2, mapRound)}</div>
        ${boss ? '' : `<button id="skill-next" aria-label="다음 몬스터 고유기 보기">
          <span>1 / 3</span>${icon('next')}</button>`}</div>
      <p id="skill-rule">${rule}</p>
      <div class="errand"><b>${errand}</b><p>${errandNote}</p></div>
      ${boss ? '<button class="outline" id="station-charm"></button>':
        stop===2 || stop===3?'<button class="outline" id="station-court">야간 피구 · 받아칠 확률 보기　›</button>':
        stop>=4?'<button class="outline" id="station-boot">퇴근 슛 · 내 신발 착지 확률 보기　›</button>':''}
      ${boss && stop>=3?'<button class="outline" id="station-repair">야매 수리 · 합동기 확률 보기　›</button>':''}</div>`;
  if ($('station-repair')) $('station-repair').onclick=()=>showRepair(repairExample(7),7);
  if ($('station-boot')) $('station-boot').onclick=()=>showBoot(myBoot());
  if ($('station-court')) $('station-court').onclick=()=>showCourt(myCourt());
  if (boss) {
    const k=charmAt(16*routeKeyring()+describe(current).clasp);
    $('station-charm').textContent=(stop?'착용 키링':'다음 구간 키링')+' · '+k.name+' × '+k.family+'  ›';
    $('station-charm').onclick=()=>showKeyring(k);
  }
  if (!boss) {
    let kind = 0;
    $('skill-next').onclick = () => {
      kind = (kind + 1) % 3;
      const next = (mapRound + kind) % 3;
      const [who, what, move] = station.fights[next];
      $('skill-next').querySelector('span').textContent = (kind + 1) + ' / 3';
      $('skill-name').innerHTML = skillLabel(index >> 2, next);
      $('skill-rule').textContent = what;
      $('announce').textContent = who + ' · ' + move + '. ' + what;
    };
  }
  const shot = $('preview').querySelector('img');
  shot.src = src;
  $('preview').querySelector('button').onclick = () => {
    openInfo(title, '<div class="full-still"></div>', 'large');
    $('dialog-content').firstChild.appendChild(shot.cloneNode());
  };
  if (announce) $('announce').textContent = `${title}. ${goal} ${errand} ${errandNote} ${rule}`;
}

// A paper copy of the game's 200-stub table. Select any number to
// inspect it, or draw with replacement. No session state leaves the page.
function ticketChart(zone) {
  const percent = rate => (rate < 0.000001 ? rate.toFixed(7) : String(rate)) + '%';
  const tickets = Array.from({ length: 200 }, (_, i) => ticketAt(zone, i + 1));
  const digits = n => String(n).padStart(3, '0');
  let index = 0, draws = 0;
  openInfo(mapZones[zone].name + ' · 턴 추첨표',
    `<div class="wheel-guide">
      <p>모두 카드를 내면 팀이 함께 <strong>딱 한 장</strong>을 뽑아. 정규 원정에서 번호마다 0.5%야. 185~190번은 탈 대타, 191~196번은 손님 난입이야. 197번 중 500만 장에 6장이 약관, 198번 중 50만 장에 6장이 방송 사고, 199번 중 5만 장에 4장이 금박, 200번은 모두 검은 표야.</p>
      <div class="stub-reader">
        <div id="ticket-text" role="status" aria-live="polite" aria-atomic="true"></div>
        <button id="turn-draw">${icon('die')}한 장 뽑기</button>
      </div>
      <div id="chance-lab"><label for="turn-count">한 번 이상 나올 확률</label>
        <input id="turn-count" type="range" min="1" max="250" value="100">
        <output id="turn-rate" for="turn-count"></output></div>
      <div class="ticket-key" aria-label="종류별 첫 장 보기">${['대박 2%','쪽박 2%','기묘 2%','우리 장치 10%','상대 장치 10%','보통 67.4999534%','검은 표 0.5%','금박 0.00004%','방송 0.000006%','약관 0.0000006%','손님 3%','탈 대타 3%'].map((title, i) =>
        `<button data-first="${[0,4,8,12,32,52,199,198,197,196,190,184][i]}" class="tone${i}">${title}</button>`).join('')}</div>
      <div id="mask-faces" hidden>
        <div class="mask-groups" aria-label="탈 대타 구간">${turnTickets.masks.groups.map((name,i) =>
          `<button data-shelf="${i}">${i+1} · ${name}</button>`).join('')}</div>
        <div id="mask-suits" aria-label="탈 선택">${[0,1,2,3,4].map(i =>
          `<button data-suit="${i}"></button>`).join('')}</div>
        <p id="mask-rule"></p>
        <div id="mask-five">${turnTickets.masks.modes.map((name,i) => `<button data-fit="${i}"></button>`).join('')}</div>
        <p id="mask-line" aria-live="polite"></p>
      </div>
      <div id="guest-faces" hidden>
        <div id="guest-tabs">${turnTickets.visitors.people.map((name,i) =>
          `<button data-guest="${i}"><i class="guest-art g${i}" aria-hidden="true"></i>${name}</button>`).join('')}</div>
        <div class="guest-odds">손님마다 0.5% · 결말별로 만났을 때와 매 턴의 확률을 함께 표시해.</div>
        <div id="guest-four">${[0,1,2,3].map(i => `<button data-visit="${i}"></button>`).join('')}</div>
        <p id="guest-quote" aria-live="polite"></p>
      </div>
      <div id="clause-faces" hidden>
        ${turnTickets.clause.names.map((name, i) => `<button data-clause="${i}"><span>${clauseStub(i).suffix}　${name}</span><b>${percent(clauseStub(i).rate)}</b></button>`).join('')}
        <span id="clause-quip"></span>
        <small>한 장마다 10억 분의 1. 약관은 한 턴만 적용돼. 장비나 구역 효과로 진료받는 쪽이 달라질 수도 있어.</small>
      </div>
      <div id="signal-faces" hidden>
        ${turnTickets.signal.names.map((name, i) => `<button data-signal="${i}"><span>${signalStub(i).suffix}　${name}</span><b>${signalStub(i).rate}%</b></button>`).join('')}
        <span id="signal-quip"></span>
        <small>정규 원정에서는 종류마다 1억 분의 1. 출발 전에 F9로 특집을 켜면 구간마다 첫 길과 보스전의 첫 턴에 한 번씩 나와.</small>
      </div>
      <div id="gold-faces" hidden>
        ${turnTickets.gold.names.map((name, i) => `<button data-gold="${i}"><span>${goldStub(i).suffix}　${name}</span><b>${goldStub(i).rate}%</b></button>`).join('')}
        <span id="gold-quip"></span>
        <small>이번 경기의 보통 턴에도 기본 행동과 합동기에 적용돼. 다른 사건이 끼어든 턴은 쉬어. 다른 금박이 뜨면 새 효과로 바뀌어.</small>
      </div>
      <div id="black-faces" hidden>
        ${turnTickets.black.names.map((name, i) => `<button data-black="${i}"><span>${blackStub(i).suffix}　${name}</span><b>${blackStub(i).rate}%</b></button>`).join('')}
      </div>
      <div id="ticket-matrix" aria-label="번호 선택" role="group">${tickets.map((t, i) =>
        `<button class="tone${t.color}" data-stub="${i}" tabindex="-1" aria-label="${digits(t.number)}번 ${t.kind} ${t.title}">${t.number}</button>`).join('')}</div>
      <p class="hint">뽑은 표는 다시 넣어. 직전에 무엇이 나왔든 다음 턴의 확률은 같아. 게임 첫 화면에서 F2로 시연을 열어. O는 탈 대타, U는 손님, Y는 약관, F9는 방송 사고, G는 금박 표, B는 검은 표야. 구버전과 함께하는 방에서는 지원하는 표만 나와.</p>
    </div>`, 'large');
  const grid = $('ticket-matrix');
  const inserts = [
    ['clause', clauseStub, '이번 197번은 서명할 일 없어.', '어떤 약관에 걸렸는지 골라 봐.'],
    ['signal', signalStub, '이번 198번은 평소대로.', '어떤 사고가 났는지 골라 봐.'],
    ['gold', goldStub, '이번 199번은 금박이 없어.', '금박 네 종류 중 하나를 골라 봐.'],
    ['black', blackStub]
  ].map(([id, stub, plain, prompt], i) => ({
    key: i + 196, id, stub, plain, prompt, faces: $(id + '-faces'), say: $(id + '-quip')
  }));
  const selectedRate = t => {
    const n = Number($('turn-count').value);
    const p = -Math.expm1(n * Math.log1p(-t.rate / 100)) * 100;
    const printable = n === 1 ? percent(t.rate) : p > 99.999 ? '99.999% 초과' : percent(Number(p.toFixed(t.rate < 0.000001 ? 7 : t.rate < 0.00001 ? 6 : t.rate < 0.01 ? 5 : 3)));
    $('turn-rate').textContent = `${t.color === 11 && t.suffix ? t.kind+' '+t.title : t.number >= 197 && !t.suffix && t.color !== 5 ? t.kind : t.color===3 || t.color===4 ? t.kind+' 장치' : t.title}   ·   ${n}턴에 ${printable}`;
  };
  const head = suit => {
    const m = turnTickets.masks;
    return { number: 185 + Math.floor(suit / 5), color: 11, rate: 0.1, suit,
      kind: '탈 대타', title: m.names[suit], rule: m.rules[suit] };
  };
  function showMasks(t) {
    const panel = $('mask-faces');
    panel.hidden = t.color !== 11;
    if (panel.hidden) return;
    const group = t.number - 185, suit = t.suit ?? group * 5;
    const m = turnTickets.masks;
    for (const b of panel.querySelectorAll('[data-shelf]'))
      b.setAttribute('aria-pressed', Number(b.dataset.shelf) === group);
    for (const b of $('mask-suits').children) {
      const id = group * 5 + Number(b.dataset.suit);
      b.textContent = m.names[id];
      b.setAttribute('aria-pressed', id === suit);
    }
    $('mask-rule').textContent = `${m.names[suit]} 0.1% · ${m.skills[suit]} · ${m.rules[suit]}. 기질이나 무기가 ${familyNames[m.family[suit]]}이면 +2. 첫 타 뒤 전투가 이어지면 대상에게 ${m.tags[m.props[suit]]}.`;
    for (const b of $('mask-five').children) {
      const item = maskStub(5 * suit + Number(b.dataset.fit));
      b.setAttribute('aria-pressed', item.fit === t.fit);
      b.innerHTML = `<b>${item.title}</b><span>이 탈에서 ${item.given}%</span><strong>매 턴 ${percent(item.rate)}</strong>`;
    }
    $('mask-line').textContent = t.suffix ? `“${t.quip}”    ${m.effects[t.fit]}` :
      '첫 직원의 첫 타에 적용해. 결과를 누르면 위에서 해당 조합이 나올 확률을 볼 수 있어.';
  }
  $('mask-faces').onclick = e => {
    const button = e.target.closest('button');
    if (!button) return;
    const {shelf,suit,fit} = button.dataset;
    if (shelf !== undefined) show(184 + Number(shelf));
    else if (suit !== undefined) show(index,false,false,head(5 * (index - 184) + Number(suit)));
    else if (fit !== undefined) {
      const pick = $('mask-suits').querySelector('[aria-pressed=true]');
      const id = 5 * (index - 184) + Number(pick.dataset.suit);
      show(index,false,false,maskStub(id * 5 + Number(fit)));
    }
  };
  function showGuest(t) {
    const panel = $('guest-faces');
    panel.hidden = t.color !== 10;
    if (panel.hidden) return;
    const guest = t.number - 191;
    for (const b of $('guest-tabs').children) b.setAttribute('aria-pressed', Number(b.dataset.guest) === guest);
    for (const b of $('guest-four').children) {
      const item = visitorStub(4 * guest + Number(b.dataset.visit));
      b.setAttribute('aria-pressed', item.suffix === t.suffix);
      b.innerHTML = `<b>${item.suffix}　${item.title}</b><span>만났을 때 ${item.given}%</span><span>매 턴 ${percent(item.rate)}</span>`;
    }
    $('guest-quote').textContent = t.suffix ? `“${t.quip}”　“${t.reply}”` : '결말을 누르면 효과와 손님의 한마디가 나와.';
  }
  $('guest-faces').onclick = e => {
    const who = e.target.closest('[data-guest]'), act = e.target.closest('[data-visit]');
    if (who) show(190 + Number(who.dataset.guest));
    if (act) show(index, false, false, visitorStub((index - 190) * 4 + Number(act.dataset.visit)));
  };
  function show(i, focus = false, drawn = false, t = tickets[i]) {
    showGuest(t);
    showMasks(t);
    for (const { key, id, stub, plain, prompt, faces, say } of inserts) {
      faces.hidden = i !== key;
      if (faces.hidden) continue;
      if (say) say.textContent = t.quip ? '“' + t.quip + '”' : t.color === 5 ? plain : prompt;
      for (const face of faces.querySelectorAll('button'))
        face.setAttribute('aria-pressed', t.suffix === stub(Number(face.dataset[id])).suffix);
    }
    $('turn-count').oninput = () => selectedRate(t);
    selectedRate(t);
    grid.children[index].tabIndex = -1;
    grid.children[index].removeAttribute('aria-pressed');
    index = i;
    grid.children[i].tabIndex = 0;
    grid.children[i].setAttribute('aria-pressed', 'true');
    $('ticket-text').innerHTML = `<small>${drawn ? draws + '회 추첨' : '번호 보기'} · ${digits(t.number)}${t.suffix ? '-' + t.suffix : ''} / 200</small>
      <strong>${t.kind} · ${t.title} &nbsp; ${percent(t.rate)}</strong><span>${t.rule}</span>`;
    if (focus) grid.children[i].focus({preventScroll:true});
  }
  $('turn-draw').onclick = () => {
    draws++;
    const result = drawTicket(zone, Math.floor(Math.random() * 1000000000));
    show(result.number - 1, false, true, result);
  };
  for (const { key, id, stub, faces } of inserts) faces.onclick = e => {
    const face = e.target.closest('[data-' + id + ']');
    if (face) show(key, false, false, stub(Number(face.dataset[id])));
  };
  for (const b of $('detail').querySelectorAll('[data-first]'))
    b.onclick = () => show(Number(b.dataset.first));
  grid.onclick = e => {
    const b = e.target.closest('[data-stub]');
    if (b) {
      show(Number(b.dataset.stub), true);
      if (index >= 184) (index < 190 ? $('mask-faces') : index < 196 ? $('guest-faces') : inserts[index - 196].faces).scrollIntoView({ block: 'nearest' });
    }
  };
  grid.onkeydown = e => {
    const cols = getComputedStyle(grid).gridTemplateColumns.split(' ').length;
    const step = { ArrowLeft:-1, ArrowRight:1, ArrowUp:-cols, ArrowDown:cols, Home:-index, End:199-index };
    if (!Object.hasOwn(step, e.key)) return;
    e.preventDefault();
    show(Math.min(199,Math.max(0,index + step[e.key])), true);
    if (index >= 184) (index < 190 ? $('mask-faces') : index < 196 ? $('guest-faces') : inserts[index - 196].faces).scrollIntoView({ block: 'nearest' });
    else grid.children[index].scrollIntoView({block:'nearest'});
  };
  show(0);
}

function renderMap(focus = false) {
  const line = nights[night];
  const station = line[stop];
  const zone = mapZones.indexOf(station);
  $('nights').querySelectorAll('button').forEach(b => b.setAttribute('aria-pressed', Number(b.dataset.night) === night));
  $('stops').innerHTML = line.map((zone, i) =>
    `<button data-stop="${i}" aria-pressed="${stop === i}"><i>${twoDigits(i + 1)}</i><span>
      <small>${sections[i].section}</small><b>${zone.name}</b></span>${icon('next')}</button>`).join('');
  $('station').innerHTML = `<div class="station-title"><span>${twoDigits(stop + 1)}</span><h2>${station.name}</h2>
      <button id="find-move" class="outline" aria-haspopup="dialog">고유기 찾기</button></div>
    <p class="intro">${station.intro}</p>
    <ol class="fights" aria-label="전투 화면 고르기">${station.fights.map(([name], i) =>
      `<li><button data-fight="${i}" aria-controls="preview"><span>${i < 3 ? (i + 1) + '전 · ' : ''}${missionLabel(station, i)}</span><b>${name}</b></button></li>`).join('')}</ol>
    <div id="preview"></div>
    <section id="detour-card" class="ride-card" hidden></section>
    <section id="band-card" class="ride-card" hidden></section>
    <section id="road-card" class="ride-card"></section>
    <section id="boarding" class="ride-card"></section>
    <section id="device-card" class="ride-card">
      <div><b>${turnTickets.devices[zone]}</b><small>매 턴 20%</small></div>
      <p><b>우리 편 10%</b>${ticketAt(zone, 13).rule}</p>
      <p><b>상대 편 10%</b>${ticketAt(zone, 33).rule}</p>
      <button id="see-tickets">${icon('die')}턴 추첨표 보기</button>
    </section>
    <section id="case-stop" class="ride-card"></section>
    <p class="landmark"><b>무대</b>${station.landmark}</p>`;
  parcelCard(line, stop);
  $('find-move').onclick = findMove;
  $('see-tickets').onclick = () => ticketChart(zone);
  showFight();
  if (focus) $('stops').children[stop].focus({ preventScroll: true });
}

function init() {
  $('prev').innerHTML = icon('prev');
  $('next').innerHTML = icon('next');
  $('close').innerHTML = icon('close');
  $('draw').innerHTML = icon('die') + '랜덤 빌드 뽑기';
  $('compare').innerHTML = icon('compare') + '빌드 비교';
  $('family').innerHTML = '<option value="">전체 계열</option>' + familyNames.map(name => `<option>${name}</option>`).join('');
  $('type').innerHTML = '<option value="">전체 종류</option>' + [...new Set(partTypes)].map(name => `<option>${name}</option>`).join('');
  document.querySelectorAll('[data-tab]').forEach(btn => {
    btn.onclick = () => {
      document.querySelectorAll('[data-tab]').forEach(b => {
        $(b.dataset.tab).hidden = b !== btn;
        if (b === btn) b.setAttribute('aria-current', 'page');
        else b.removeAttribute('aria-current');
      });
      if (btn.dataset.tab === 'index') selectMode(mode);
      if (btn.dataset.tab === 'route') renderMap();
    };
  });
  $('prev').onclick = () => slide(-1);
  $('next').onclick = () => slide(1);
  $('pick-build').onchange = e => switchBuild(choices()[+e.target.value]);
  $('draw').onclick = generate;
  $('compare').onclick = compare;
  $('growth').onclick = showGrowth;
  $('rules').onclick = showRules;
  $('close').onclick = () => $('detail').close();
  $('detail').onclick = e => {
    const box = $('detail').getBoundingClientRect();
    if (e.target === $('detail') && (e.clientX < box.left || e.clientX > box.right || e.clientY < box.top || e.clientY > box.bottom))
      $('detail').close();
  };
  $('gear').onclick = e => {
    const part = e.target.closest('[data-slot]');
    if (part) showPart(Number(part.dataset.slot));
  };
  $('outcome').onclick = e => {
    if (e.target.closest('#dish')) describe(current).menu ? showDish() : showTransfer();
    if (e.target.closest('#habits')) showHabit(habitParts(describe(current))[0], true);
    if (e.target.closest('#contract')) showContract();
    if (e.target.closest('#fusion')) showForm();
    if (e.target.closest('#suit')) {
      const model = describe(current);
      if (model.mix) showGear(model.mix, model.parts);
      else openInfo('장비 세트', setNote(model));
    }
  };
  $('crew').onclick = e => {
    const p = e.target.closest('[data-player]');
    if (p) {
      worker = Number(p.dataset.player);
      renderPlayer();
      $('crew').children[worker].focus({ preventScroll: true });
    }
  };
  for (const area of [$('results'), $('dialog-content')]) area.addEventListener('click', e => {
    const duo = e.target.closest('[data-duet-open]');
    if (duo) { showTandems(Number(duo.dataset.duetOpen)); return; }
    if (e.target.closest('[data-tram-open]')) { showTransfer(); return; }
    if (e.target.closest('[data-tram-menu]')) { showDish(); return; }
    if (e.target.closest('[data-ribbon-open]')) { showRibbons(); return; }
    const dish = e.target.closest('[data-dish]');
    if (dish) showDish(Number(dish.dataset.dish), Number(dish.dataset.lead));
    const pin = e.target.closest('[data-pin]');
    if (pin) showHabit(Number(pin.dataset.pin), pin.dataset.mine === 'true');
    const tape = e.target.closest('[data-tape]');
    if (tape) showTape(Number(tape.dataset.tape), tape.dataset.skill);
    const fix=e.target.closest('[data-repair]');
    if (fix) { showRepair(repairAt(+fix.dataset.repair),Number(fix.dataset.role)); return; }
    const device=e.target.closest('[data-device]');
    if (device) {
      repairDevice=Number(device.dataset.device);
      filterList();
      $('results').querySelector('[data-device="'+repairDevice+'"]').focus({preventScroll:true});
      return;
    }
    const boot=e.target.closest('[data-boot]');
    if (boot) { showBoot(kickAt(Number(boot.dataset.boot))); return; }
    const court=e.target.closest('[data-court]');
    if (court) { showCourt(dodgeAt(Number(court.dataset.court))); return; }
    const keyring=e.target.closest('[data-keyring]');
    if (keyring) { showKeyring(charmAt(Number(keyring.dataset.keyring))); return; }
    const cup = e.target.closest('[data-drink]');
    if (cup) { showDrink(drinkAt(Number(cup.dataset.drink))); return; }
    const rescue = e.target.closest('[data-rescue]');
    if (rescue) {
      const worn = rescue.hasAttribute('data-worn') ? describe(current).parts : null;
      showRescue(rescueAt(Number(rescue.dataset.rescue)), worn);
      return;
    }
    const bill = e.target.closest('[data-bill]');
    if (bill) {
      const borrowed = bill.hasAttribute('data-worn') ? describe(current).parts : null;
      showBill(bonusAt(Number(bill.dataset.bill)), borrowed);
      return;
    }
    const tile = e.target.closest('[data-recipe]');
    if (tile) showGear(mixAt(Number(tile.dataset.recipe)));
  });
  $('search').oninput = $('type').onchange = $('family').onchange = filterList;
  $('reset').onclick = () => {
    $('search').value = $('family').value = $('type').value = '';
    filterList();
  };
  $('mode').onclick = e => {
    const b = e.target.closest('[data-mode]');
    if (b) selectMode(b.dataset.mode);
  };
  $('nights').onclick = e => {
    const b = e.target.closest('[data-night]');
    if (b) {
      night = Number(b.dataset.night);
      renderMap();
      $('announce').textContent = `${b.textContent} · ${nights[night][stop].name}`;
    }
  };
  $('stops').onclick = e => {
    const b = e.target.closest('[data-stop]');
    if (b) {
      stop = Number(b.dataset.stop);
      renderMap(true);
      $('announce').textContent = `${nights[night][stop].name} · ${nights[night][stop].fights[mapRound][0]}`;
    }
  };
  $('station').onclick = e => {
    const b = e.target.closest('[data-fight]');
    if (!b) return;
    mapRound = Number(b.dataset.fight);
    showFight(true);
  };
  $('shuffle').onclick = () => {
    nights = drawNights(Math.random, nights[4]);
    night = stop = mapRound = 0;
    renderMap();
    $('announce').textContent = `새 노선을 뽑았어. 첫째 밤은 ${nights[0][0].name}에서 출발해.`;
  };
  renderPlayer();
  renderBuild();
}
init();
