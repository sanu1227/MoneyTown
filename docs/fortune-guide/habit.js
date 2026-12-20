'use strict';

function habitPin(i) {
  return `<i aria-hidden="true" class="habit-pin" style="background-position:${i % 3 * 50}% ${i < 3 ? 0 : 100}%"></i>`;
}

function habitTraits(model, axis) {
  const { habit: h, work } = turnTickets;
  const [first, second, third] = habitParts(model);
  const label = [h.replies[first], h.power[second], '폭주 ×' + h.factor[third] + '  ·  ' + (100 * h.burst[third] / 256) + '%'][axis];
  return `<h3>특성 ${axis + 1}  ·  ${work.dept[[first, second, third][axis]]}</h3>
    <p>직업병 ${['반응', '위력', '변수'][axis]}  /  ${label}</p>
    <button class="tape-choice" data-pin="${first}" data-mine="true">내 특성 세 개로 직업병 보기  ›</button>
    ${duetLink(axis, "이 특성으로 친구와 즉석 콤비")}`;
}

function habitIndex(matches, family) {
  const { habit: h, work } = turnTickets;
  let count = 0;
  const groups = h.ranks.map((name, imprint) => {
    const choices = h.replies.map((style, i) => {
      const families = familyNames.filter((_, j) => work.group[j] === i);
      const id = imprint * 4 + i;
      const main = habitForecast(id, 0, 0, 3, 1, false, 0)[0];
      const reaction = main.target + (main.amount > 0 ? ' 회복' : ' 피해');
      if (family && !families.includes(family) ||
          !matches(h.names[id], name, h.first[imprint], reaction, work.dept[i], h.say[id], ...families, style, '직업병')) return '';
      count++;
      return `<button data-pin="${id}" class="outfit habit-choice">
        <span><i>${twoDigits(id + 1)}</i> ${work.dept[i]} 특성</span>
        <b>${h.names[id]}</b><small>${style}</small>
        <strong class="${main.good ? 'gain' : 'cost'}">${reaction}  ›</strong></button>`;
    }).join('');
    return choices ? `<section class="family"><h2 class="pin-head">${habitPin(imprint)}${name}
      <small>첫인상  ·  ${h.first[imprint]}</small></h2><div class="outfits">${choices}</div></section>` : '';
  });
  $('results').innerHTML = groups.join('') || '<p class="empty">일치하는 직업병이 없어. 첫 특성의 계열을 확인해 봐.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '처음 바꾼 체력과 첫 특성의 조합이야. 카드를 누르면 뒤의 두 특성과 발동 조건을 바꿀 수 있어.';
}

function showHabit(id, mine = false) {
  const { work, habit: h } = turnTickets;
  const model = describe(current);
  const prefs = mine ? habitParts(model) : [id % 4, 0, 3];
  const select = (key, label, names, selected) => `<label>${label}
    <select id="hp-${key}">${names.map((text, i) =>
      `<option value="${i}"${i === selected ? ' selected' : ''}>${text}</option>`).join('')}</select></label>`;
  const name = i => mine ? model.parts[i + 4].name : ['반응', '위력', '변수'][i];
  const keys = Array.from({ length: 24 - h.steps[0] }, (_, i) => i + h.steps[0]);
  const walk = k => (Math.floor(k / 4) + 1) + '구간 ' + (k % 4 < 3 ? k % 4 + 1 + '길' : '보스');
  openInfo('직업병  ·  ' + (mine ? '내 빌드' : '특성 조합'), `
    <div id="hp-tabs" aria-label="첫인상 여섯 가지">${h.first.map((title, i) =>
      `<button data-first-hp="${i}" aria-pressed="${i === Math.floor(id / 4)}">${habitPin(i)}${title}</button>`).join('')}
    </div>
    <div id="hp-lead" aria-live="polite"></div>
    <div class="tape-form hp-axes">${prefs.map((dept, i) => mine ?
      `<div><small>특성 ${i + 1} · ${work.dept[dept]}</small><b>${name(i)}</b></div>` :
      select(i, '특성 ' + (i + 1) + ' · ' + name(i), work.dept, dept)).join('')}</div>
    <div class="tape-form hp-live">
      ${select('leg', '현재 경기', keys.map(walk), keys.indexOf(16))}
      ${select('change', '첫 체력 변화량', Array.from({length: 80}, (_, i) => String(i + 1)), 3)}
      ${select('health', '현재 팀 체력', ['절반 초과', '절반 이하'], 0)}
      ${select('charge', '직전 합동기 잔량', ['0','1','2','3','4','5'], 1)}
    </div>
    <div id="hp-summary" aria-live="polite"></div>
    <div id="hp-chart" class="tape-chart" aria-live="polite"></div>
    <p class="hint">직업병이 발동했을 때의 확률이야. 방어막, 표적 변경, 남은 체력에 따라 실제 수치는 달라져. 합동기 잔량은 참여 인원 + 1까지야.</p>
    <p>처음 혼자 한 기본 행동으로 실제 체력을 바꾸면 첫인상이 남아. 이후 보통 표로 같은 상대에게 무기나 스킬을 쓰면 직업병이 따라와. 합작기·탑승·개조·인계품·짝짝이 등과 겹치면 다음 기회를 기다려. 한 명당 한 구간에 한 번, 한 턴에 한 명까지.</p>
    <p class="tape-tip" id="hp-hint"></p>`, 'tape-shop');
  const get = key => Number($('hp-' + key).value);
  let imprint = Math.floor(id / 4);
  const render = () => {
    const [style, power, luck] = mine ? prefs : [get(0), get(1), get(2)];
    const key = keys[get('leg')], code = 4 * imprint + style;
    const hasPower = key >= h.steps[1], hasLuck = key >= h.steps[2];
    const rows = habitForecast(code, power, luck, key, get('change') + 1, get('health') === 1, get('charge'));
    $('hp-lead').innerHTML = `<div><small>${h.ranks[imprint]}  ›  ${h.replies[style]}</small><b>${h.names[code]}</b></div>
      <span>“${h.say[code]}”<br>“${h.retort[code]}”</span>`;
    $('hp-summary').textContent = (hasPower ? h.power[power] : '3구간 보스부터 위력 변경 · 지금은 3') +
      '  /  ' + (hasLuck ? '발동 1회에 256칸 중 추첨' : '5구간부터 반전과 폭주');
    for (const [name, enabled] of [['change', power === 2], ['health', power === 1], ['charge', power === 3]]) {
      $('hp-' + name).disabled = !hasPower || !enabled;
    }
    $('hp-chart').innerHTML = rows.map((row, i) => `<div class="hp-roll type-${i}">
      <div><b>${row.heading}${i === 2 ? ' ×' + row.factor : ''}</b><small>${row.faces} / 256</small></div>
      <div>${row.chance}%<div class="tape-meter"><i style="width:${row.chance}%"></i></div></div>
      <b class="${row.good ? 'gain' : 'cost'}">${row.target} ${row.amount > 0 ? '회복' : '피해'} ${Math.abs(row.amount)}</b>
      </div>`).join('');
    $('hp-hint').textContent = '실제 시연은 F2 → K → ' + h.ranks[imprint] + ' → ' + h.names[code] + '.';
  };
  $('hp-tabs').onclick = e => {
    const button = e.target.closest('button');
    if (!button) return;
    imprint = Number(button.dataset.firstHp);
    for (const item of $('hp-tabs').children) item.setAttribute('aria-pressed', String(item === button));
    render();
  };
  for (const item of $('dialog-content').querySelectorAll('select')) item.onchange = render;
  render();
}
