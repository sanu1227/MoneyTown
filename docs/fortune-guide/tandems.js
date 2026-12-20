'use strict';

function duetLink(axis=0, text='두 빌드를 한 팀으로  ·  즉석 콤비') {
  return `<button class="tram-open" type="button" data-duet-open="${axis}">${icon('특성')}${text}${icon('next')}</button>`;
}

function showTandems(axis) {
  const pick = id => $(id) && choices()[Number($(id).value)];
  const lead = pick('compare-a') || current, partner = pick('compare-b') || previous;
  const {tandem: d, work} = turnTickets;
  const targets = ['적', '짝꿍', '주연 본인', '다른 직원'];
  openInfo('즉석 콤비', `<section class="act-lab">
    <p>2구간부터 일반전에서 구간당 한 번. 기계가 돈 뒤 금박과 돌발 탑승이 없는 첫 보통 표 합동기에서 만나.</p>
    <div class="act-field">
      <label>주연<select id="act-front">${options(lead)}</select></label>
      <button id="act-flip" type="button" class="outline">자리 교환</button>
      <label>짝꿍<select id="act-back">${options(partner)}</select></label>
    </div>
    <div class="act-steps" role="group" aria-label="쓰는 특성">
      ${['2·3구간','4구간','5·6구간'].map((name,i)=>
        `<button data-act-step="${i}">${name}<small>특성 ${i+1}</small></button>`).join('')}
    </div>
    <div id="act-bill"></div>
    <div class="act-field act-base">
      <label>원래 표적<select id="act-target">${targets.map((label,i)=>`<option value="${i}">${label}</option>`).join('')}</select></label>
      <label>기본 합동기<select id="act-power">${[-4,-6,4,6].map(n=>`<option value="${n}">${n<0?'피해':'회복'} ${Math.abs(n)}</option>`).join('')}</select></label>
      <label><input type="checkbox" id="act-clinic"> 사탕 두 배</label>
    </div>
    <div class="act-table" role="group" aria-label="대본 결과 미리 보기">
      ${d.outcomes.map((tag,i)=>`<button type="button" data-act-face="${i}">${tag}<b>${d.weights[i]/100}%</b></button>`).join('')}
    </div>
    <div id="act-out" aria-live="polite" aria-atomic="true"></div>
    <button class="tram-open" id="act-roll" type="button">${icon('die')}이대로 한 번 추첨</button>
    <p class="hint">위 확률은 콤비 발동 후에 적용돼. 방어, 가로채기, 초과 회복과 다른 적에게 튄 피해는 이 예시에서 뺐어. 실전에서는 짝꿍과 대본이 자동으로 뽑혀. F6을 누르고 J로 확인해.</p>
  </section>`, 'large');
  const lab = $('act-bill').parentElement;
  let outcome = 0;
  function render(rolled=false) {
    const pair = ['act-front','act-back'].map(id=>describe(pick(id)));
    const roles = pair.map(model=>habitParts(model)[axis]);
    const id = roles[0]*4+roles[1];
    $('act-bill').innerHTML = `<strong>${d.names[id]}</strong>
      <div>${pair.map((model,i)=>`<div><small>${i?'짝꿍':'주연'} · ${work.dept[roles[i]]}</small><b>${model.parts[axis+4].name}</b>
        ${i?d.effects[roles[1]]:d.targets[roles[0]]}</div>`).join('')}</div>`;
    const ways = tandemPreview(id,outcome,+$('act-target').value,+$('act-power').value,$('act-clinic').checked);
    const shots = rolled ? [ways[Math.floor(Math.random()*ways.length)]] : ways;
    const show = shot => `<b>${targets[shot.to]} ${shot.value>0?'회복':'피해'} ${Math.abs(shot.value)}</b>`+
      (shot.raw!==shot.value?' (사탕 ×2)':'')+(ways.length===2?` <small>표적까지 포함 ${shot.chance}%</small>`:'');
    $('act-out').innerHTML = `<strong>${rolled?'추첨':'예시'}　${d.outcomes[outcome]} · ${d.weights[outcome]/100}%</strong>
      <p>${d.rules[outcome]}${outcome===3?' → '+d.names[ways[0].roles]:''}</p>
      <div>${shots.map(show).join('<br>')}</div>`;
    for (const b of lab.querySelectorAll('[data-act-face]')) b.setAttribute('aria-pressed',+b.dataset.actFace===outcome);
    for (const b of lab.querySelectorAll('[data-act-step]')) b.setAttribute('aria-pressed',+b.dataset.actStep===axis);
  }
  // When the panel is shorter than the controls, keep the new result
  // visible. Preserve keyboard focus on the selected outcome.
  const showResult = () => $('act-out').scrollIntoView({block:'nearest'});
  lab.onchange = e => {
    render();
    if (e.target.closest('.act-base')) showResult();
  };
  lab.onclick = e => {
    const b = e.target.closest('button');
    if (!b) return;
    if (b.id === 'act-flip') {
      const a=$('act-front'), z=$('act-back');
      [a.value, z.value]=[z.value,a.value];
    } else if (b.id === 'act-roll') {
      outcome = tandemFace(Math.floor(Math.random()*10000));
      render(true);
      showResult();
      return;
    } else if (b.dataset.actStep !== undefined) axis = +b.dataset.actStep;
    else if (b.dataset.actFace !== undefined) outcome = +b.dataset.actFace;
    else return;
    render();
    if (b.dataset.actFace !== undefined) showResult();
  };
  render();
}
