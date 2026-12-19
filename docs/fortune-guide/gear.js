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
