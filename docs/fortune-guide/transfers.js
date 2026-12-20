'use strict';

function transferButton(model) {
  const head = model.menu ? '다른 계열이면?  환승 예시' : '막차 환승  ·  내 손패로 연습';
  return `<button type="button" data-tram-open class="tram-open">${icon('스킬')}${head}${icon('next')}</button>`;
}

// Match the original 1536 × 1024 sheet and split along the transparent
// channel between the checkered flag and the green engine.
function tramPicture(id) {
  const x = [264, 765, 1274, 241, 752, 1279][id];
  const y = id < 3 ? 256 : 768;
  const width = [512, 512, 524, 520, 554, 512][id];
  const shape = [
    '8,0 518,0 518,512 8,512',
    '518,0 1012,0 1012,512 518,512',
    '1012,0 1536,0 1536,512 1012,512',
    '0,512 524,512 524,726 474,726 474,1024 0,1024',
    '524,512 1028,512 1028,1024 474,1024 474,726 524,726',
    '1028,512 1536,512 1536,1024 1028,1024'
  ][id].split(' ').map(pair => {
    const [u, v] = pair.split(',').map(Number);
    return `${50 + 100 * (u - x) / width}% ${50 + 100 * (v - y) / width}%`;
  }).join(',');
  const size = `${153600 / width}% ${102400 / width}%`;
  const position = `${100 * (x - width / 2) / (1536 - width)}% ${100 * (y - width / 2) / (1024 - width)}%`;
  return `<i class="tram-picture" aria-hidden="true"
    style="background-size:${size};background-position:${position};clip-path:polygon(${shape})"></i>`;
}

function showTransfer() {
  const model = describe(current);
  const [first, last] = model.skills;
  const chance = dishPercent(100 - tagWeight(current, first.family));
  const second = model.menu ? catalog.find(p => p.type === '스킬' && p.family !== first.family) : last;
  const parts = [null, model.weapon, first, second];
  const { names, rates } = turnTickets.transfers;
  const hints = ['첫 스킬 한 번 더', '둘째 스킬 한 번 더', '첫째와 둘째 순서대로',
    '동료 한 명이 자기 스킬을 사용', '적에게 기본 피해 40', '나에게 기본 피해 40'];
  function preview(id) {
    if (id === 0 || id === 1) {
      const skill = parts[id + 2];
      return `<b>${skill.name}</b> · ${skill.effect}`;
    }
    if (id === 2) return `<b>${first.name} → ${second.name}</b> 순서로 발동해. 최대 네 번까지 맞을 수 있어.`;
    if (id === 3) return '나를 뺀 동료 중 한 명이 첫째나 둘째 스킬을 반반으로 뽑아. 동료의 손패는 줄지 않아.';
    return hints[id] + '. 장비와 방어, 남은 체력에 따라 최종 피해는 달라져.';
  }
  const row = names.map((name, i) => `<button class="tram-stop" type="button" data-ride="${i}" aria-pressed="false">
    ${tramPicture(i)}<span>${name}<b>${rates[i]}</b></span></button>`).join('');
  let cards = [], result = -1;
  openInfo('막차 환승', `<section id="tram-lab">
    <p>${model.menu ? `이번 조합은 비밀 메뉴야. 연습에서는 둘째 스킬을 <b>${second.name}</b>으로 바꿨어.` :
      `<b>${first.family}와 ${second.family}</b> 스킬이 모였어.`} 무기가 마지막에 나오고 첫 타로 전투가 끝나지 않으면 한 번 환승해.</p>
    <div class="tram-bag" id="tram-bag" aria-label="뽑은 순서"></div>
    <div class="tram-actions"><b id="tram-status" role="status"></b><button id="tram-next" type="button"></button></div>
    <p class="hint">새 손패 세 장을 모두 쓰는 연습이야. 실제로는 남은 패로 다음 전투를 시작해. 한 전투에 한 사람 한 번이야.</p>
    <h3>환승이 떴다면?</h3>
    <div class="tram-list">${row}</div>
    <div id="tram-view" aria-live="polite"></div>
    <p class="hint">다시 쓰는 건 원래 스킬이야. 변형과 비밀 메뉴는 그대로 남아. 이곳의 연습은 직원증에 기록되지 않아.</p>
    <button data-tram-menu class="tram-open" type="button">${icon('compare')}같은 계열이면? 비밀 메뉴${icon('next')}</button>
    <p class="hint">둘째 스킬을 받기 전 · 환승 조합 ${chance} / 비밀 메뉴 ${dishPercent(tagWeight(current, first.family))}</p>
  </section>`, 'large');
  function inspect(id) {
    for (const b of $('tram-lab').querySelectorAll('[data-ride]'))
      b.setAttribute('aria-pressed', String(Number(b.dataset.ride) === id));
    $('tram-view').innerHTML = `<strong>${names[id]} · ${rates[id]}</strong>${preview(id)}`;
  }
  function paint() {
    const order = cards.concat([1, 2, 3].filter(i => !cards.includes(i)));
    $('tram-bag').innerHTML = order.map((slot, i) => `<div class="${i < cards.length ? 'tram-played' : ''}">
      <small>${i < cards.length ? (i + 1) + '번째' : '남은 패'} · ${slot === 1 ? '무기' : '스킬 ' + (slot - 1)}</small>
      <b>${parts[slot].name}</b></div>`).join('');
    const remaining = 3 - cards.length;
    $('tram-next').innerHTML = icon('die') + (remaining ? '한 장 뽑기' : '다시 섞기');
    const odds = lastWeaponChance(cards);
    $('tram-status').textContent = result >= 0 ? '환승! ' + names[result] :
      odds ? '무기가 마지막일 확률   ' + (remaining === 3 ? '1/3' : dishPercent(odds * 100)) :
      '무기가 먼저 나왔어. 이번 손패는 통과!';
    for (const b of $('tram-lab').querySelectorAll('[data-ride]'))
      b.classList.toggle('arrived', Number(b.dataset.ride) === result);
    if (result >= 0) inspect(result);
  }
  $('tram-next').onclick = () => {
    if (cards.length === 3) {
      cards = [];
      result = -1;
    } else ({ cards, result } = transferDraw(cards));
    paint();
  };
  for (const b of $('tram-lab').querySelectorAll('[data-ride]')) b.onclick = () => {
    inspect(Number(b.dataset.ride));
    $('tram-view').scrollIntoView({ block: 'nearest' });
  };
  paint();
  inspect(0);
}
