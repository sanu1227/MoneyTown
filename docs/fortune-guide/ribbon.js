'use strict';

function ribbonInBag(ultimate, relic) {
  return tieRibbon(familyNames.indexOf(ultimate.family), familyNames.indexOf(relic.family));
}

function ribbonLabel(ultimate, relic) {
  const { rule, base, color, name } = ribbonInBag(ultimate, relic);
  return `<span class="ribbon-mini bow-${color}">${name} · ${rule} ${base}~${base + 2}</span>`;
}

function ribbonLauncher(parts) {
  const t = ribbonInBag(parts[10], parts[11]);
  return `<button type="button" class="ribbon-launch bow-${t.color}" data-ribbon-open>
    <span>${icon('유물')} <b>선물 리본 · ${t.name}</b></span>
    <span>최종전 첫 타 계산하기 ${icon('next')}</span></button>`;
}

function showRibbons() {
  const info = turnTickets.ribbon;
  const { parts } = describe(current);
  const mine = ribbonInBag(parts[10], parts[11]);
  const options = (part, index) => familyNames.map((name, i) => {
    const text = catalog[14 * i + part].name;
    return `<option value="${i}"${i === index ? ' selected' : ''}>${name} · ${text}</option>`;
  }).join('');
  const bag = giftOptions(current).map(name => familyNames.indexOf(findPart.get(name).family));
  openInfo('선물 리본 · 첫 타 계산', `<section id="ribbon-lab">
    <div class="ribbon-intro"><p>최종 보스전에서 궁극기 차례에 <b>보통이나 장치 표</b>가 나오면 한 번 발동해. 아래 계산은 연습용이야.</p>
      <button type="button" id="ribbon-reset">내 조합으로</button></div>
    <div class="ribbon-pair">
      <label>내 궁극기<select id="ribbon-art">${options(12, mine.art)}</select></label>
      <label>친구가 보낸 유물<select id="ribbon-box">${options(13, mine.gift)}</select></label>
    </div>
    <p class="hint">내 선물 후보 · 각각 1/3</p>
    <div class="ribbon-bag">${bag.map(i => `<button type="button" data-ribbon-gift="${i}">${catalog[14 * i + 13].name}</button>`).join('')}</div>
    <div class="ribbon-summary" id="ribbon-summary"></div>
    <div class="ribbon-controls">
      <label>첫 표적<select id="ribbon-target"><option value="-1">적</option><option value="0">우리 팀</option></select></label>
      <label>첫 타<select id="ribbon-sign"><option value="-1">피해</option><option value="1">회복</option></select></label>
      <label>원래 위력 <output id="ribbon-value" for="ribbon-power">3</output>
        <input type="range" id="ribbon-power" min="1" max="20" value="3"></label>
    </div>
    <label class="ribbon-check"><input type="checkbox" id="ribbon-bonus"><span id="ribbon-condition"></span></label>
    <div id="ribbon-results" aria-live="polite" aria-atomic="true"></div>
    <p class="hint">리본이 발동한 순간의 확률이야. 유급 휴가는 적에게 피해 32 또는 팀 회복 32, 주말 출근은 그 반대야. 이후 장비, 방어막, 남은 체력과 표적 변경에 따라 실제 결과가 달라져.</p>
    <p class="hint">게임 첫 화면에서 F2 → P를 눌러 봐. 마지막 칸에서 같은 팔찌로 네 가지 결말을 재생할 수 있어.</p>
    </section>`, 'large');
  const lab = $('ribbon-lab');
  const art = $('ribbon-art'), box = $('ribbon-box'), sign = $('ribbon-sign');
  const target = $('ribbon-target'), power = $('ribbon-power'), bonus = $('ribbon-bonus');
  function update() {
    const raw = Number(sign.value) * Number(power.value);
    const t = tieRibbon(+art.value, +box.value, bonus.checked, raw, +target.value);
    for (const button of lab.querySelectorAll('[data-ribbon-gift]'))
      button.setAttribute('aria-pressed', String(+button.dataset.ribbonGift === t.gift));
    $('ribbon-value').value = power.value;
    $('ribbon-summary').className = 'ribbon-summary bow-' + t.color;
    $('ribbon-summary').innerHTML = `<b>${icon('유물')} ${t.name}</b>
      <span>${t.wrap} 리본 · ${t.rule} <b>${t.power}</b>${t.base === 3 ? ' (같은 계열 +1 포함)' : ''}</span>`;
    $('ribbon-condition').textContent = t.condition + ' 위력 +2';
    const aim = +target.value === -1 ? '적' : '팀';
    $('ribbon-results').innerHTML = t.hits.map((n, r) => {
      const style = !n ? '' : (n < 0) === (aim === '적') ? 'good' : 'oops';
      const word = !n ? '상쇄 0' : aim + (n > 0 ? ' 회복 ' : ' 피해 ') + Math.abs(n);
      return `<div data-outcome="${r}" data-hit="${n}" class="${style}">
        <span>${info.events[r]}</span><b>${word}</b><span>${info.rates[r]}</span></div>`;
    }).join('');
  }
  lab.oninput = update;
  lab.onclick = e => {
    const choice = e.target.closest('[data-ribbon-gift]');
    if (choice) { box.value = choice.dataset.ribbonGift; update(); }
  };
  $('ribbon-reset').onclick = () => {
    art.value = String(mine.art);
    box.value = String(mine.gift);
    target.value = sign.value = '-1';
    bonus.checked = false;
    power.value = '3';
    update();
  };
  update();
}
