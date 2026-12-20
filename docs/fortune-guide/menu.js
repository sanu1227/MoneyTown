'use strict';

const dishPercent = value => Number(value.toFixed(3)) + '%';

function dishButton(model) {
  const currentDish = model.menu;
  if (!currentDish) return `<button id="dish" class="activated"><span class="tag">${icon('스킬')}환승</span>
    <b>무기가 마지막이면</b>${icon('next')}</button>`;
  const text = currentDish.name;
  return `<button id="dish" class="${currentDish ? 'activated' : ''}">
    <span class="tag">${icon('스킬')}비밀 메뉴</span>
    <b>${text}</b>${icon('next')}</button>`;
}

function skillNote(model) {
  const item = model.menu;
  const part = model.skills[0];
  const options = secretChances(current, part);
  const badge = item ? item.name : part.family + ' 스킬이 또 나왔다면';
  return `<h3>${icon('스킬')} 비밀 메뉴 · ${badge}</h3>
    ${item ? `<p>${item.effect}</p><p class="hint">이 경기에 스킬 2가 처음 나올 때만. 두 번째부터는 ${model.skills[1].name}.</p>` :
    `<p class="hint">${part.name}과 ${model.skills[1].name}은 계열이 달라. 무기가 마지막에 나오면 환승이 열려.</p>`}
    <div class="dish-shortcuts">${options.map(o => `<button data-dish="${o.dish.id}" data-lead="${catalog.indexOf(part)}">
      <span>+ ${o.second.name}</span><b>${o.dish.name}   ${dishPercent(o.rate)} ›</b></button>`).join('')}</div>`;
}

function dishIndex(matches, family) {
  let count = 0;
  const owned = describe(current).menu;
  const groups = familyNames.map((name, i) => {
    if (family && name !== family) return '';
    const choices = [0, 1, 2].map(j => {
      const item = dishAt(i * 3 + j);
      const names = item.pair.map(p => p.name);
      if (!matches('비밀 메뉴', name, item.name, ...names, item.effect)) return '';
      count++;
      return `<button class="dish-choice" data-dish="${item.id}">
        <span>${names.join(' + ')}</span><b>${item.name}  ›</b>
        <small>${item.effect}</small>
        ${owned && owned.id === item.id ? '<strong>이번 직원증</strong>' : ''}</button>`;
    }).join('');
    return choices ? `<section class="family"><h2>${name}<small>스킬 1 + 스킬 2</small></h2>
      <div class="dish-list">${choices}</div></section>` : '';
  });
  $('results').innerHTML = groups.join('') || '<p class="empty">스킬 이름 하나나 메뉴 이름을 넣어 봐.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '게임에서 F2 → L. 같은 계열의 스킬 두 장을 모으면 둘째 스킬의 첫 발동이 바뀌어.';
}

function showDish(id, lead) {
  const model = describe(current);
  const selected = Number.isInteger(id) ? dishAt(id) : model.menu;
  let first = selected ? selected.pair[0] : model.skills[0];
  if (selected && selected.pair.includes(catalog[lead])) first = catalog[lead];
  else if (selected && selected.pair.includes(model.skills[0])) first = model.skills[0];
  const second = selected ? selected.pair.find(x => x !== first) : secretChances(current, first)[0].second;
  const choices = catalog.map((p, i) => p.type !== '스킬' ? '' :
    `<option value="${i}"${p === first ? ' selected' : ''}>${p.family} · ${p.name}</option>`).join('');
  openInfo('비밀 메뉴', `<p class="hint">직원증 기준   ·   기질 ${model.innate.family} 50%   ·   보조 ${current.support} 30%</p>
    <p class="dish-live"><b>${model.skills.map(s => s.name).join(' + ')}</b>
      <span>${model.menu ? '발동  ·  ' + model.menu.name : '서로 다른 계열'}</span></p>
    <div class="dish-controls"><label>스킬 1을 뽑았다면<select id="dish-first">${choices}</select></label>
      <button id="dish-flip" class="outline">${icon('compare')} 순서 바꾸기</button></div>
    <p id="dish-chance" class="hint"></p>
    <div id="dish-pair" aria-label="같은 계열의 스킬 2 후보"></div>
    <div id="dish-preview" aria-live="polite"></div>
    <p class="hint">스킬 두 장을 모두 뽑기 전에는 12/35 (약 34.29%). 처음부터 자동 추첨해. 여기서 바꿔도 직원증은 그대로야.</p>
    ${transferButton(model)}`);
  let chosen = second;
  function render() {
    const opts = secretChances(current, first);
    const pick = opts.find(o => o.second === chosen) || opts[0];
    chosen = pick.second;
    $('dish-chance').textContent = `둘째 스킬이 ${first.family}일 확률 ${dishPercent(2 * pick.rate)} · 남은 두 장은 반반`;
    $('dish-pair').innerHTML = opts.map(o =>
      `<button aria-pressed="${o === pick}" data-ingredient="${catalog.indexOf(o.second)}"><span>${o.second.name}</span><b>${dishPercent(o.rate)}</b></button>`).join('');
    const matched = combinations.find(([weapon, family]) => model.weapon.family === weapon && family === first.family);
    $('dish-preview').innerHTML = `<div><span>첫 발동  ·  ${first.family}</span><b>${pick.dish.name}</b></div>
      <p>${pick.dish.effect}</p>
      <p class="hint">두 번째부터   ·   <b>${chosen.name}</b>   ${chosen.effect}</p>
      ${matched ? `<p class="hint">스킬 1은 별도로 <b>${matched[2]}</b> 변형이 가능해.</p>` : ''}`;
  }
  $('dish-first').onchange = e => { first = catalog[Number(e.target.value)]; render(); };
  $('dish-pair').onclick = e => {
    const btn = e.target.closest('[data-ingredient]');
    if (!btn) return;
    chosen = catalog[Number(btn.dataset.ingredient)];
    render();
    $('dish-pair').querySelector('[aria-pressed="true"]').focus({ preventScroll: true });
  };
  $('dish-flip').onclick = () => {
    [first, chosen] = [chosen, first];
    $('dish-first').value = catalog.indexOf(first);
    render();
  };
  render();
}
