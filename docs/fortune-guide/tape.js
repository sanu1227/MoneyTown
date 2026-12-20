'use strict';

function tapeChoices(model, only = -1) {
  const { tape, work } = turnTickets;
  const buttons = model.tape.map((code, i) => {
    if (only >= 0 && only !== i) return '';
    return `<button class="tape-choice" data-tape="${code}" data-skill="${i}">
      <small>스킬 ${i + 1} · ${model.skills[i].name}</small>
      <b>${tape.names[code]}</b><span>${tape.actions[Math.floor(code / 4)]}   ›</span>
    </button>`;
  });
  return `<h3>${icon('변형기')} ${work.dept[Math.floor(model.tape[0] / 4)]} 무기 개조</h3>
    <p>${model.weapon.name}에 테이프를 감아. 한 구간에 한 번, 보통 표로 처음 쓰는 개인 스킬에 붙어.</p>
    <div class="tape-options">${buttons.join('')}</div>
    <p class="hint">스킬을 누르면 어떤 효과가 얼마나 자주 붙는지 볼 수 있어.</p>`;
}

function tapeIndex(matches, family) {
  const { tape, work } = turnTickets;
  let count = 0;
  const pages = work.dept.map((department, w) => {
    const cells = [];
    for (let part = 0; part < 4; part++) {
      const code = w * 4 + part;
      const familiesInUse = familyNames.filter((_, i) => [part, w].includes(work.group[i]));
      if (family && !familiesInUse.includes(family)) continue;
      const choices = tapeForecast(code, -4, true, false);
      const odds = choices.map(item => item.title + ' ' + item.chance + '%').join(' ');
      if (!matches(tape.names[code], work.dept[part], department, tape.actions[w], tape.parts[part],
        odds, ...familiesInUse, '테이프 개조')) continue;
      count++;
      cells.push(`<button class="outfit tape-item" data-tape="${code}">
        <span><i>${twoDigits(code + 1)}</i> ${work.dept[part]} 스킬</span>
        <b>${tape.names[code]}</b><small>${tape.parts[part]} · 거꾸로 ${choices[1].chance}%</small>
        <span>${choices[2] ? '한 롤 다! ' + choices[2].chance + '%' : '두 가지 결과'}  ›</span></button>`);
    }
    return cells.length ? `<section class="family">
      <h2>${department} 무기 <small>${tape.actions[w]}</small></h2>
      <div class="outfits">${cells.join('')}</div></section>` : '';
  });
  $('results').innerHTML = pages.join('') || '<p class="empty">이 이름이나 계열에 맞는 개조가 없어.</p>';
  $('found').textContent = count + '개';
  $('index-hint').textContent = '변형이 없을 때 구간마다 한 번. 개조를 눌러 수치를 바꿔 봐.';
}

function showTape(code, skill) {
  const { work, tape } = turnTickets;
  const w = Math.floor(code / 4), part = code % 4;
  const model = describe(current);
  const mine = skill !== undefined && model.tape[Number(skill)] === code;
  const sign = n => n > 0 ? '+' + n : String(n).replace('-', '−');
  const pair = mine ? model.weapon.name + ' + ' + model.skills[Number(skill)].name :
    work.dept[w] + ' 무기 + ' + work.dept[part] + ' 스킬';
  const options = Array.from({length: 32}, (_, i) => i < 16 ? i - 16 : i - 15).map(n =>
    `<option value="${n}"${n === -4 ? ' selected' : ''}>${n < 0 ? '피해' : '회복'} ${Math.abs(n)}</option>`);
  openInfo(tape.names[code], `
    <div class="tape-banner"><span>${pair}</span>
      <strong>${tape.actions[w]} · ${tape.parts[part]}</strong></div>
    <p>변형기가 없을 때 구간마다 한 번, 보통 표로 처음 쓰는 개인 스킬에 붙어. 거꾸로 붙으면 더하려던 효과가 반대로 바뀌어.</p>
    <div class="tape-form">
      <label>원래 행동<select id="tape-raw">${options.join('')}</select></label>
      <label>맞는 쪽<select id="tape-target"><option value="ally">우리 팀</option><option value="enemy">적</option></select></label>
      ${part === 1 ? '<label>팀 체력<select id="tape-low"><option value="no">절반 초과</option><option value="yes">절반 이하</option></select></label>' : ''}
    </div>
    <div class="tape-chart" id="tape-chart" aria-live="polite"></div>
    <p class="hint">위의 확률은 개조가 발동했을 때 기준이야. 방어나 표적 변경은 나중에 적용돼. 두 수의 합이 0이면 상쇄야.</p>
    <p class="tape-tip">게임 첫 화면에서 F2 → T → ${work.dept[w]} 무기 → ${tape.names[code]}로 실제 장면을 봐.</p>
    ${mine ? '<button id="to-form" class="outline">내 무기 조합으로 돌아가기</button>' : ''}`, 'tape-shop');

  function updateTape() {
    const raw = Number($('tape-raw').value);
    const ally = $('tape-target').value === 'ally';
    const rolls = tapeForecast(code, raw, ally, $('tape-low')?.value === 'yes');
    $('tape-chart').innerHTML = rolls.map(({ title, change, net, chance }, i) => {
      const teamGood = ally ? net > 0 : net < 0;
      const kind = net === 0 ? 'blank' : teamGood ? 'good' : 'bad';
      const effect = net === 0 ? '상쇄!' : (ally ? '팀 ' : '적 ') + (net < 0 ? '피해 ' : '회복 ') + Math.abs(net);
      return `<div class="tape-outcome type-${i}" data-net="${net}">
        <div class="tape-odds"><b>${title}</b><strong>${chance}%</strong></div>
        <div class="tape-meter" aria-hidden="true"><i style="width:${chance}%"></i></div>
        <span class="tape-sum">${sign(raw)}　${sign(change)}　=　${sign(net)}</span>
        <b class="${kind}">${effect}</b></div>`;
    }).join('');
  }
  for (const key of ['tape-raw', 'tape-target', 'tape-low']) if ($(key)) $(key).onchange = updateTape;
  if (mine) $('to-form').onclick = showForm;
  updateTape();
}
